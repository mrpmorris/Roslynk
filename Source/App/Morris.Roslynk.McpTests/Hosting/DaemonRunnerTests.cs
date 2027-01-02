using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Morris.Roslynk.Mcp.Hosting;

namespace Morris.Roslynk.McpTests.Hosting;

public class DaemonRunnerTests
{
	private const string Version = "2.1.0";
	private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

	[Fact]
	public async Task WhenAnotherDaemonAlreadyServesThePort_ThenTheSecondExitsSuccessfullyAndTheFirstKeepsServing()
	{
		int port = FreePort();
		await using WebApplication winner = CreateDaemon(port);
		await winner.StartAsync();
		var control = new HttpDaemonControl(() => throw new InvalidOperationException("The loser must not start a daemon."));
		var output = new StringWriter();

		int exitCode = await DaemonRunner.RunAsync(CreateDaemon(port), port, control, output).WaitAsync(Timeout);

		Assert.Equal(DaemonRunner.SuccessExitCode, exitCode);
		Assert.Contains($"{Version} is already running on port {port}", output.ToString());
		Assert.Equal(Version, await control.TryGetVersionAsync(port, CancellationToken.None));
	}

	[Fact]
	public async Task WhenTheHolderIsStillStarting_ThenItIsGivenTimeToAnswer()
	{
		using TcpListener holder = HoldPort(out int port);
		var control = new FakeControl { Version = Version, CallsBeforeAnswer = 2 };
		var output = new StringWriter();

		int exitCode = await DaemonRunner.RunAsync(CreateDaemon(port), port, control, output).WaitAsync(Timeout);

		Assert.Equal(DaemonRunner.SuccessExitCode, exitCode);
		Assert.Equal(3, control.VersionCalls);
		Assert.Contains("is already running", output.ToString());
	}

	[Fact]
	public async Task WhenTheHolderNeverAnswersAsADaemon_ThenTheDaemonExitsWithAFailureNamingThePort()
	{
		using TcpListener holder = HoldPort(out int port);
		var output = new StringWriter();

		int exitCode = await DaemonRunner
			.RunAsync(CreateDaemon(port), port, new FakeControl(), output, probeWindow: TimeSpan.Zero)
			.WaitAsync(Timeout);

		Assert.Equal(DaemonRunner.PortUnavailableExitCode, exitCode);
		Assert.Contains($"Port {port} is in use by a process that did not answer", output.ToString());
	}

	[Fact]
	public async Task WhenTheHolderAnswersWithAnUnsupportedCharset_ThenTheDaemonExitsWithAFailureInsteadOfThrowing()
	{
		int port = FreePort();
		WebApplicationBuilder builder = WebApplication.CreateBuilder();
		builder.Logging.ClearProviders();
		builder.AddLoopbackOnlyKestrel(port);
		await using WebApplication holder = builder.Build();
		holder.MapGet(DaemonEndpoints.VersionPath, async context =>
		{
			context.Response.ContentType = "text/plain; charset=not-a-charset";
			await context.Response.Body.WriteAsync("1.0"u8.ToArray());
		});
		await holder.StartAsync();
		var control = new HttpDaemonControl(() => throw new InvalidOperationException("The loser must not start a daemon."));
		var output = new StringWriter();

		int exitCode = await DaemonRunner
			.RunAsync(CreateDaemon(port), port, control, output, probeWindow: TimeSpan.Zero)
			.WaitAsync(Timeout);

		Assert.Equal(DaemonRunner.PortUnavailableExitCode, exitCode);
		Assert.Contains("did not answer as a Roslynk daemon", output.ToString());
	}

	[Fact]
	public async Task WhenTheHolderHasGoneByTheTimeItIsProbed_ThenNoOtherProcessIsBlamed()
	{
		using TcpListener holder = HoldPort(out int port);
		var output = new StringWriter();

		int exitCode = await DaemonRunner
			.RunAsync(CreateDaemon(port), port, new FakeControl { Listening = false }, output)
			.WaitAsync(Timeout);

		Assert.Equal(DaemonRunner.PortUnavailableExitCode, exitCode);
		Assert.Contains("nothing is listening", output.ToString());
		Assert.DoesNotContain("did not answer", output.ToString());
	}

	[Fact]
	public async Task WhenThePortIsTaken_ThenRunningBackgroundServicesAreNotReportedAsFailed()
	{
		using TcpListener holder = HoldPort(out int port);
		var logs = new CapturingLoggerProvider();
		WebApplication daemon = CreateDaemon(port, builder =>
		{
			builder.Logging.AddProvider(logs);
			builder.Services.AddHostedService<TimerService>();
		});

		await DaemonRunner
			.RunAsync(daemon, port, new FakeControl { Version = Version }, TextWriter.Null)
			.WaitAsync(Timeout);

		// The host's own bind failure proves that its errors are captured.
		Assert.Contains(logs.Entries, entry => entry.Message.Contains("Hosting failed to start"));
		Assert.DoesNotContain(logs.Entries, entry => entry.Level == LogLevel.Critical);
		Assert.DoesNotContain(logs.Entries, entry => entry.Message.Contains("BackgroundService"));
	}

	[Fact]
	public async Task WhenTheDaemonRunsAndIsStopped_ThenItExitsSuccessfullyWithoutOutput()
	{
		int port = FreePort();
		WebApplication daemon = CreateDaemon(port);
		daemon.Lifetime.ApplicationStarted.Register(daemon.Lifetime.StopApplication);
		var output = new StringWriter();

		int exitCode = await DaemonRunner.RunAsync(daemon, port, new FakeControl(), output).WaitAsync(Timeout);

		Assert.Equal(DaemonRunner.SuccessExitCode, exitCode);
		Assert.Empty(output.ToString());
	}

	[Fact]
	public async Task WhenStartupFailsWithAnotherIOException_ThenItIsNotSwallowed()
	{
		int port = FreePort();
		WebApplication daemon = CreateDaemon(port, builder => builder.Services.AddHostedService<FailingService>());

		IOException exception = await Assert.ThrowsAsync<IOException>(
			() => DaemonRunner.RunAsync(daemon, port, new FakeControl { Version = Version }, TextWriter.Null).WaitAsync(Timeout));

		Assert.Equal(FailingService.Message, exception.Message);
	}

	private static WebApplication CreateDaemon(int port, Action<WebApplicationBuilder>? configure = null)
	{
		WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
		{
			ContentRootPath = AppContext.BaseDirectory,
			EnvironmentName = Environments.Production,
		});

		builder.Logging.ClearProviders();
		builder.AddLoopbackOnlyKestrel(port);
		configure?.Invoke(builder);

		WebApplication app = builder.Build();
		app.MapDaemonEndpoints(Version);
		return app;
	}

	private static TcpListener HoldPort(out int port)
	{
		var holder = new TcpListener(IPAddress.Loopback, 0);
		holder.Start();
		port = ((IPEndPoint)holder.LocalEndpoint).Port;
		return holder;
	}

	private static int FreePort()
	{
		using TcpListener probe = HoldPort(out int port);
		return port;
	}

	private sealed class FakeControl : IDaemonControl
	{
		public bool Listening { get; init; } = true;

		public string? Version { get; init; }

		public int CallsBeforeAnswer { get; init; }

		public int VersionCalls { get; private set; }

		public bool IsListening(int port) => Listening;

		public Task<string?> TryGetVersionAsync(int port, CancellationToken cancellationToken) =>
			Task.FromResult(++VersionCalls > CallsBeforeAnswer ? Version : null);

		public Task<DaemonShutdownRequest> TryRequestShutdownAsync(int port, string clientVersion, CancellationToken cancellationToken) =>
			throw new NotSupportedException();

		public Task<DaemonRestartRequest> TryRequestRestartAsync(int port, CancellationToken cancellationToken) =>
			throw new NotSupportedException();

		public void StartDaemon() => throw new NotSupportedException();
	}

	/// <summary>Waits on a timer like <see cref="IdleEvictionService"/>, so stopping it cancels a pending wait.</summary>
	private sealed class TimerService : BackgroundService
	{
		protected override async Task ExecuteAsync(CancellationToken stoppingToken)
		{
			using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
			await timer.WaitForNextTickAsync(stoppingToken);
		}
	}

	private sealed class FailingService : IHostedService
	{
		public const string Message = "Not about the port.";

		public Task StartAsync(CancellationToken cancellationToken) => throw new IOException(Message);

		public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
	}

	private sealed class CapturingLoggerProvider : ILoggerProvider, ILogger
	{
		public ConcurrentQueue<(LogLevel Level, string Message)> Entries { get; } = new();

		public ILogger CreateLogger(string categoryName) => this;

		public IDisposable? BeginScope<TState>(TState state)
			where TState : notnull => null;

		public bool IsEnabled(LogLevel logLevel) => true;

		public void Log<TState>(
			LogLevel logLevel,
			EventId eventId,
			TState state,
			Exception? exception,
			Func<TState, Exception?, string> formatter) =>
			Entries.Enqueue((logLevel, formatter(state, exception)));

		public void Dispose()
		{
		}
	}
}
