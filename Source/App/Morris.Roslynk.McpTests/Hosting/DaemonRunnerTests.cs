using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Versioning;
using System.ServiceProcess;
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

	// Longer than Timeout, so a test that passes cannot have waited for the window to expire.
	private static readonly TimeSpan EndlessWindow = TimeSpan.FromMinutes(5);

	private readonly CapturingLoggerProvider Logs = new();

	[Fact]
	public async Task WhenAnotherDaemonAlreadyServesThePort_ThenTheSecondExitsSuccessfullyAndTheFirstKeepsServing()
	{
		int port = FreePort();
		await using WebApplication winner = CreateHost(port);
		winner.MapDaemonEndpoints(Version);
		await winner.StartAsync();
		HttpDaemonControl control = RealControl();

		int exitCode = await DaemonRunner.RunAsync(CreateDaemon(port), port, control).WaitAsync(Timeout);

		Assert.Equal(DaemonRunner.SuccessExitCode, exitCode);
		AssertLogged(LogLevel.Information, $"{Version} is already running on port {port}");
		Assert.Equal(Version, await control.TryGetVersionAsync(port, CancellationToken.None));
	}

	[Fact]
	public async Task WhenTheHolderIsStillStarting_ThenItIsGivenTimeToAnswer()
	{
		using TcpListener holder = HoldPort(out int port);
		var control = new FakeControl { Version = Version, CallsBeforeAnswer = 2 };

		int exitCode = await DaemonRunner.RunAsync(CreateDaemon(port), port, control, EndlessWindow).WaitAsync(Timeout);

		Assert.Equal(DaemonRunner.SuccessExitCode, exitCode);
		Assert.Equal(3, control.VersionCalls);
		AssertLogged(LogLevel.Information, "is already running");
	}

	[Fact]
	public async Task WhenTheHolderNeverAnswersAsADaemon_ThenTheDaemonExitsWithAFailureNamingThePort()
	{
		using TcpListener holder = HoldPort(out int port);

		int exitCode = await DaemonRunner
			.RunAsync(CreateDaemon(port), port, new FakeControl(), probeWindow: TimeSpan.Zero)
			.WaitAsync(Timeout);

		Assert.Equal(DaemonRunner.PortUnavailableExitCode, exitCode);
		AssertLogged(LogLevel.Error, $"Port {port} is in use by a process that did not answer");
	}

	[Fact]
	public async Task WhenTheHolderAnswersWithAnUnsupportedCharset_ThenTheDaemonExitsWithAFailureInsteadOfThrowing()
	{
		int port = FreePort();
		var answered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		await using WebApplication holder = CreateHost(port);
		holder.MapGet(DaemonEndpoints.VersionPath, async context =>
		{
			context.Response.ContentType = "text/plain; charset=not-a-charset";
			await context.Response.Body.WriteAsync("1.0"u8.ToArray());
			answered.TrySetResult();
		});
		await holder.StartAsync();

		int exitCode = await DaemonRunner
			.RunAsync(CreateDaemon(port), port, RealControl(), probeWindow: TimeSpan.FromSeconds(2))
			.WaitAsync(Timeout);

		Assert.True(answered.Task.IsCompleted);
		Assert.Equal(DaemonRunner.PortUnavailableExitCode, exitCode);
		AssertLogged(LogLevel.Error, "did not answer as a Roslynk daemon");
	}

	[Fact]
	public async Task WhenTheHolderHasGoneByTheTimeItIsProbed_ThenNoOtherProcessIsBlamed()
	{
		using TcpListener holder = HoldPort(out int port);

		int exitCode = await DaemonRunner
			.RunAsync(CreateDaemon(port), port, new FakeControl { Listening = false })
			.WaitAsync(Timeout);

		Assert.Equal(DaemonRunner.PortUnavailableExitCode, exitCode);
		AssertLogged(LogLevel.Error, "nothing is listening");
		Assert.DoesNotContain(Logs.Entries, entry => entry.Message.Contains("did not answer"));
	}

	[Fact]
	public async Task WhenAStopIsRequestedWhileTheHolderIsProbed_ThenTheDaemonStopsWithoutWaitingForTheWindow()
	{
		using TcpListener holder = HoldPort(out int port);
		WebApplication daemon = CreateDaemon(port);

		// What the host does on Ctrl+C, SIGTERM and a service stop.
		var control = new FakeControl { OnVersionCall = daemon.Lifetime.StopApplication };

		int exitCode = await DaemonRunner.RunAsync(daemon, port, control, EndlessWindow).WaitAsync(Timeout);

		Assert.Equal(DaemonRunner.SuccessExitCode, exitCode);
		Assert.Equal(1, control.VersionCalls);
		Assert.DoesNotContain(Logs.Entries, entry => entry.Message.Contains("did not answer"));
	}

	[Theory]
	[InlineData(null, DaemonRunner.PortUnavailableExitCode)]
	[InlineData(Version, DaemonRunner.SuccessExitCode)]
	public async Task WhenAWindowsServiceFindsThePortTaken_ThenItKnowsItsExitCodeBeforeItStops(string? holderVersion, int expected)
	{
		if (!OperatingSystem.IsWindows())
			return; // There are no Windows services to report to.

		using TcpListener holder = HoldPort(out int port);
		using var service = new FakeServiceLifetime();
		WebApplication daemon = CreateDaemon(port, builder => builder.Services.AddSingleton<IHostLifetime>(service));

		int exitCode = await DaemonRunner
			.RunAsync(daemon, port, new FakeControl { Version = holderVersion }, probeWindow: TimeSpan.Zero)
			.WaitAsync(Timeout);

		Assert.Equal(expected, exitCode);
		Assert.Equal(expected, service.ExitCodeWhenStopped);
	}

	[Fact]
	public async Task WhenThePortIsTaken_ThenRunningBackgroundServicesAreNotReportedAsFailed()
	{
		using TcpListener holder = HoldPort(out int port);
		WebApplication daemon = CreateDaemon(port, builder => builder.Services.AddHostedService<TimerService>());

		await DaemonRunner.RunAsync(daemon, port, new FakeControl { Version = Version }).WaitAsync(Timeout);

		// The host's own bind failure proves that its errors are captured.
		AssertLogged(LogLevel.Error, "Hosting failed to start");
		Assert.DoesNotContain(Logs.Entries, entry => entry.Level == LogLevel.Critical);
		Assert.DoesNotContain(Logs.Entries, entry => entry.Message.Contains("BackgroundService"));
	}

	[Fact]
	public async Task WhenTheDaemonRunsAndIsStopped_ThenItExitsSuccessfullyWithoutProbing()
	{
		int port = FreePort();
		WebApplication daemon = CreateDaemon(port);
		daemon.Lifetime.ApplicationStarted.Register(daemon.Lifetime.StopApplication);
		var control = new FakeControl();

		int exitCode = await DaemonRunner.RunAsync(daemon, port, control).WaitAsync(Timeout);

		Assert.Equal(DaemonRunner.SuccessExitCode, exitCode);
		Assert.Equal(0, control.VersionCalls);
	}

	[Fact]
	public async Task WhenStartupFailsWithAnotherIOException_ThenItIsNotSwallowed()
	{
		int port = FreePort();
		WebApplication daemon = CreateDaemon(port, builder => builder.Services.AddHostedService<FailingService>());

		IOException exception = await Assert.ThrowsAsync<IOException>(
			() => DaemonRunner.RunAsync(daemon, port, new FakeControl { Version = Version }).WaitAsync(Timeout));

		Assert.Equal(FailingService.Message, exception.Message);
	}

	private void AssertLogged(LogLevel level, string text) =>
		Assert.Contains(Logs.Entries, entry => entry.Level == level && entry.Message.Contains(text));

	/// <summary>The daemon under test, whose log is captured in <see cref="Logs"/>.</summary>
	private WebApplication CreateDaemon(int port, Action<WebApplicationBuilder>? configure = null) =>
		CreateHost(port, builder =>
		{
			builder.Logging.AddProvider(Logs);
			configure?.Invoke(builder);
		});

	private static WebApplication CreateHost(int port, Action<WebApplicationBuilder>? configure = null)
	{
		WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
		{
			ContentRootPath = AppContext.BaseDirectory,
			EnvironmentName = Environments.Production,
		});

		builder.Logging.ClearProviders();
		builder.AddLoopbackOnlyKestrel(port);
		configure?.Invoke(builder);
		return builder.Build();
	}

	private static HttpDaemonControl RealControl() =>
		new(() => throw new InvalidOperationException("The loser must not start a daemon."));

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

		public Action? OnVersionCall { get; init; }

		public int VersionCalls { get; private set; }

		public bool IsListening(int port) => Listening;

		public Task<string?> TryGetVersionAsync(int port, CancellationToken cancellationToken)
		{
			OnVersionCall?.Invoke();
			return Task.FromResult(++VersionCalls > CallsBeforeAnswer ? Version : null);
		}

		public Task<DaemonShutdownRequest> TryRequestShutdownAsync(int port, string clientVersion, CancellationToken cancellationToken) =>
			throw new NotSupportedException();

		public Task<DaemonRestartRequest> TryRequestRestartAsync(int port, CancellationToken cancellationToken) =>
			throw new NotSupportedException();

		public void StartDaemon() => throw new NotSupportedException();
	}

	/// <summary>
	/// Stands in for the host's Windows service lifetime, which reports <see cref="ServiceBase.ExitCode"/>
	/// to the Service Control Manager when the host stops it.
	/// </summary>
	[SupportedOSPlatform("windows")]
	private sealed class FakeServiceLifetime : ServiceBase, IHostLifetime
	{
		public int? ExitCodeWhenStopped { get; private set; }

		public Task WaitForStartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

		public Task StopAsync(CancellationToken cancellationToken)
		{
			ExitCodeWhenStopped = ExitCode;
			return Task.CompletedTask;
		}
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
