using Microsoft.AspNetCore.Connections;

namespace Morris.Roslynk.Mcp.Hosting;

/// <summary>
/// Runs the daemon until it is stopped, treating a port that is already taken as an outcome rather than
/// a crash. Bridges that start together each launch a daemon and only one can bind the port; an
/// unhandled exception in the others costs a core dump on Linux and an error dialog on Windows.
/// </summary>
public static class DaemonRunner
{
	public const int SuccessExitCode = 0;
	public const int PortUnavailableExitCode = 1;

	/// <summary>
	/// Returns the process exit code: success when the daemon ran, or when another Roslynk daemon already
	/// serves the port; failure when something else holds it. Any other startup failure still throws.
	/// </summary>
	public static async Task<int> RunAsync(
		WebApplication app,
		int port,
		IDaemonControl control,
		TextWriter output,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(app);
		ArgumentNullException.ThrowIfNull(control);
		ArgumentNullException.ThrowIfNull(output);

		try
		{
			await ((IHost)app).RunAsync(cancellationToken).ConfigureAwait(false);
			return SuccessExitCode;
		}
		catch (IOException exception) when (exception.InnerException is AddressInUseException)
		{
			// The host and its loggers are disposed by now, so the outcome goes straight to the output.
			string? version = await control.TryGetVersionAsync(port, cancellationToken).ConfigureAwait(false);

			if (version is null)
			{
				await output.WriteLineAsync(
					$"Port {port} is in use by a process that did not answer as a Roslynk daemon, so this daemon cannot start. " +
					$"Stop that process or configure another port.").ConfigureAwait(false);
				return PortUnavailableExitCode;
			}

			await output.WriteLineAsync(
				$"Roslynk daemon {version} is already running on port {port}; this one is not needed and is exiting.").ConfigureAwait(false);
			return SuccessExitCode;
		}
	}
}
