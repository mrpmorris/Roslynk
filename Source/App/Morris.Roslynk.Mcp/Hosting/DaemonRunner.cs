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
	/// Returns the process exit code: success when the daemon ran, or when another Roslynk daemon already
	/// serves the port; failure when the port was taken and no daemon answers on it. Any other startup
	/// failure still throws. The app is disposed on return.
	/// </summary>
	/// <param name="probeWindow">How long a holder that is listening may take to answer as a daemon.</param>
	public static async Task<int> RunAsync(
		WebApplication app,
		int port,
		IDaemonControl control,
		TextWriter output,
		TimeSpan? probeWindow = null,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(app);
		ArgumentNullException.ThrowIfNull(control);
		ArgumentNullException.ThrowIfNull(output);

		try
		{
			try
			{
				await app.StartAsync(cancellationToken).ConfigureAwait(false);
			}
			catch (IOException exception) when (exception.InnerException is AddressInUseException)
			{
				// Services registered before Kestrel are already running. Disposing them without stopping the
				// host makes it report their cancellation as a critical background-service failure.
				await app.StopAsync(CancellationToken.None).ConfigureAwait(false);

				return await ReportHolderAsync(port, control, output, probeWindow ?? DefaultProbeWindow, cancellationToken)
					.ConfigureAwait(false);
			}

			await app.WaitForShutdownAsync(cancellationToken).ConfigureAwait(false);
			return SuccessExitCode;
		}
		finally
		{
			await app.DisposeAsync().ConfigureAwait(false);
		}
	}

	private static async Task<int> ReportHolderAsync(
		int port,
		IDaemonControl control,
		TextWriter output,
		TimeSpan probeWindow,
		CancellationToken cancellationToken)
	{
		long started = TimeProvider.System.GetTimestamp();

		while (true)
		{
			string? version = await control.TryGetVersionAsync(port, cancellationToken).ConfigureAwait(false);
			if (version is not null)
			{
				await output.WriteLineAsync(
					$"Roslynk daemon {version} is already running on port {port}; this one is not needed and is exiting.").ConfigureAwait(false);
				return SuccessExitCode;
			}

			if (!control.IsListening(port))
			{
				await output.WriteLineAsync(
					$"Port {port} was in use when this daemon started, but nothing is listening on 127.0.0.1:{port} now. " +
					$"Its holder may have just stopped, or may hold only [::1]:{port}. Start the daemon again.").ConfigureAwait(false);
				return PortUnavailableExitCode;
			}

			// A listener that has not answered yet may be a daemon that is still starting.
			if (TimeProvider.System.GetElapsedTime(started) >= probeWindow)
			{
				await output.WriteLineAsync(
					$"Port {port} is in use by a process that did not answer as a Roslynk daemon, so this daemon cannot start. " +
					$"Stop that process or configure another port.").ConfigureAwait(false);
				return PortUnavailableExitCode;
			}

			await Task.Delay(PollInterval, cancellationToken).ConfigureAwait(false);
		}
	}
}
