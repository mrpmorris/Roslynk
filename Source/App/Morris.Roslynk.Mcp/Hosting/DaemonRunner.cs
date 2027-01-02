using System.ServiceProcess;
using Microsoft.AspNetCore.Connections;

namespace Morris.Roslynk.Mcp.Hosting;

/// <summary>
/// Runs the daemon until it is stopped, treating a port that is already taken as an outcome rather than
/// a crash. Bridges that start together each launch a daemon and only one can bind the port; an
/// unhandled exception in the others costs a core dump on Linux and can show an error dialog on Windows.
/// </summary>
public static class DaemonRunner
{
	public const int SuccessExitCode = 0;
	public const int PortUnavailableExitCode = 1;

	private static readonly TimeSpan DefaultProbeWindow = TimeSpan.FromSeconds(10);
	private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(200);

	/// <summary>
	/// Returns the process exit code: success when the daemon ran, when another Roslynk daemon already
	/// serves the port, or when a stop was requested while finding that out; failure when the port was
	/// taken and no daemon answers on it. Any other startup failure still throws. The app is disposed on
	/// return.
	/// </summary>
	/// <param name="probeWindow">How long a holder that is listening may take to answer as a daemon.</param>
	public static async Task<int> RunAsync(
		WebApplication app,
		int port,
		IDaemonControl control,
		TimeSpan? probeWindow = null,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(app);
		ArgumentNullException.ThrowIfNull(control);

		try
		{
			try
			{
				await app.StartAsync(cancellationToken).ConfigureAwait(false);
			}
			catch (IOException exception) when (exception.InnerException is AddressInUseException)
			{
				int exitCode = PortUnavailableExitCode;
				try
				{
					// Before the host stops: until then it still turns Ctrl+C, SIGTERM and a service stop into
					// ApplicationStopping, and a Windows service can still report a failure.
					exitCode = await IdentifyHolderAsync(app, port, control, probeWindow ?? DefaultProbeWindow, cancellationToken)
						.ConfigureAwait(false);
				}
				finally
				{
					SetServiceExitCode(app, exitCode);

					// Services registered before Kestrel are already running. Disposing them without stopping the
					// host makes it report their cancellation as a critical background-service failure.
					await app.StopAsync(CancellationToken.None).ConfigureAwait(false);
				}

				return exitCode;
			}

			await app.WaitForShutdownAsync(cancellationToken).ConfigureAwait(false);
			return SuccessExitCode;
		}
		finally
		{
			await app.DisposeAsync().ConfigureAwait(false);
		}
	}

	private static async Task<int> IdentifyHolderAsync(
		WebApplication app,
		int port,
		IDaemonControl control,
		TimeSpan probeWindow,
		CancellationToken cancellationToken)
	{
		ILogger logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DaemonRunner).FullName!);
		CancellationToken stopping = app.Lifetime.ApplicationStopping;

		using var expiry = new CancellationTokenSource(probeWindow);
		using var linked = CancellationTokenSource.CreateLinkedTokenSource(expiry.Token, stopping, cancellationToken);

		try
		{
			while (true)
			{
				string? version = await control.TryGetVersionAsync(port, linked.Token).ConfigureAwait(false);
				if (version is not null)
				{
					logger.LogInformation(
						"Roslynk daemon {DaemonVersion} is already running on port {Port}; this one is not needed and is exiting.",
						version,
						port);
					return SuccessExitCode;
				}

				if (!control.IsListening(port))
				{
					logger.LogError(
						"Port {Port} was in use when this daemon started, but nothing is listening on 127.0.0.1 now. " +
						"Its holder may have just stopped, or may hold only [::1]. Start the daemon again.",
						port);
					return PortUnavailableExitCode;
				}

				// A listener that has not answered yet may be a daemon that is still starting.
				await Task.Delay(PollInterval, linked.Token).ConfigureAwait(false);
			}
		}
		catch (OperationCanceledException) when (linked.IsCancellationRequested)
		{
			cancellationToken.ThrowIfCancellationRequested();

			if (stopping.IsCancellationRequested)
				return SuccessExitCode;

			logger.LogError(
				"Port {Port} is in use by a process that did not answer as a Roslynk daemon, so this daemon cannot start. " +
				"Stop that process or configure another port.",
				port);
			return PortUnavailableExitCode;
		}
	}

	/// <summary>
	/// The process exit code does not reach the Windows Service Control Manager; the service reports its
	/// own when it stops, so it must be set before the host is stopped.
	/// </summary>
	private static void SetServiceExitCode(WebApplication app, int exitCode)
	{
		if (OperatingSystem.IsWindows() && app.Services.GetService<IHostLifetime>() is ServiceBase service)
			service.ExitCode = exitCode;
	}
}
