using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Morris.Roslynk.Mcp.Hosting;

namespace Morris.Roslynk.McpTests.Hosting;

public class DaemonRunnerTests
{
	private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

	[Fact]
	public async Task WhenAnotherDaemonAlreadyServesThePort_ThenTheSecondExitsSuccessfullyAndTheFirstKeepsServing()
	{
		int port = FreePort();
		await using WebApplication winner = CreateDaemon(port, "2.1.0");
		await winner.StartAsync();
		await using WebApplication loser = CreateDaemon(port, "2.1.0");
		var output = new StringWriter();

		int exitCode = await DaemonRunner.RunAsync(loser, port, Control(), output).WaitAsync(Timeout);

		Assert.Equal(DaemonRunner.SuccessExitCode, exitCode);
		Assert.Contains($"2.1.0 is already running on port {port}", output.ToString());
		Assert.Equal("2.1.0", await Control().TryGetVersionAsync(port, CancellationToken.None));
	}

	[Fact]
	public async Task WhenSomethingElseHoldsThePort_ThenTheDaemonExitsWithAFailureNamingThePort()
	{
		using var other = new TcpListener(IPAddress.Loopback, 0);
		other.Start();
		int port = ((IPEndPoint)other.LocalEndpoint).Port;
		await using WebApplication daemon = CreateDaemon(port, "2.1.0");
		var output = new StringWriter();

		int exitCode = await DaemonRunner.RunAsync(daemon, port, Control(), output).WaitAsync(Timeout);

		Assert.Equal(DaemonRunner.PortUnavailableExitCode, exitCode);
		Assert.Contains($"Port {port} is in use", output.ToString());
	}

	[Fact]
	public async Task WhenTheDaemonRunsAndIsStopped_ThenItExitsSuccessfullyWithoutOutput()
	{
		int port = FreePort();
		await using WebApplication daemon = CreateDaemon(port, "2.1.0");
		daemon.Lifetime.ApplicationStarted.Register(daemon.Lifetime.StopApplication);
		var output = new StringWriter();

		int exitCode = await DaemonRunner.RunAsync(daemon, port, Control(), output).WaitAsync(Timeout);

		Assert.Equal(DaemonRunner.SuccessExitCode, exitCode);
		Assert.Empty(output.ToString());
	}

	[Fact]
	public async Task WhenStartupFailsForAnotherReason_ThenTheExceptionIsNotSwallowed()
	{
		int port = FreePort();
		await using WebApplication daemon = CreateDaemon(port, "2.1.0");
		using var cancelled = new CancellationTokenSource();
		cancelled.Cancel();

		await Assert.ThrowsAnyAsync<OperationCanceledException>(
			() => DaemonRunner.RunAsync(daemon, port, Control(), TextWriter.Null, cancelled.Token).WaitAsync(Timeout));
	}

	private static HttpDaemonControl Control() =>
		new(() => throw new InvalidOperationException("A daemon that lost the port must not start another."));

	private static WebApplication CreateDaemon(int port, string version)
	{
		WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
		{
			ContentRootPath = AppContext.BaseDirectory,
			EnvironmentName = Environments.Production,
		});

		builder.Logging.ClearProviders();
		builder.AddLoopbackOnlyKestrel(port);

		WebApplication app = builder.Build();
		app.MapDaemonEndpoints(version);
		return app;
	}

	private static int FreePort()
	{
		using var probe = new TcpListener(IPAddress.Loopback, 0);
		probe.Start();
		return ((IPEndPoint)probe.LocalEndpoint).Port;
	}
}
