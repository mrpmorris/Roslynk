using ModelContextProtocol;

namespace Morris.Roslynk.Mcp.Hosting;

/// <summary>
/// Sends a bridge's requests to the daemon, starting the daemon again when it has gone away since the
/// bridge connected. Only a refused connection is retried: the request never reached a daemon, so
/// repeating it cannot apply a write twice. A request whose connection drops part-way still fails, and
/// the next one recovers.
/// </summary>
public sealed class DaemonRecovery
{
	private readonly Func<CancellationToken, Task> EnsureRunningAsync;

	// One bridge's concurrent requests all fail together, and only the first should start a daemon.
	private readonly SemaphoreSlim Gate = new(1, 1);

	public DaemonRecovery(Func<CancellationToken, Task> ensureRunningAsync)
	{
		EnsureRunningAsync = ensureRunningAsync ?? throw new ArgumentNullException(nameof(ensureRunningAsync));
	}

	public async Task<T> SendAsync<T>(
		Func<CancellationToken, ValueTask<T>> send,
		CancellationToken cancellationToken)
	{
		try
		{
			return await send(cancellationToken).ConfigureAwait(false);
		}
		catch (HttpRequestException exception) when (exception.HttpRequestError == HttpRequestError.ConnectionError)
		{
			await RecoverAsync(cancellationToken).ConfigureAwait(false);
		}

		return await send(cancellationToken).ConfigureAwait(false);
	}

	private async Task RecoverAsync(CancellationToken cancellationToken)
	{
		await Gate.WaitAsync(cancellationToken).ConfigureAwait(false);
		try
		{
			await EnsureRunningAsync(cancellationToken).ConfigureAwait(false);
		}
		catch (Exception exception) when (exception is not OperationCanceledException)
		{
			// The MCP server reports only an McpException's message to the client; any other exception
			// becomes "An error occurred invoking '<tool>'".
			throw new McpException(
				$"The Roslynk daemon stopped and could not be started again: {exception.Message}",
				exception);
		}
		finally
		{
			Gate.Release();
		}
	}
}
