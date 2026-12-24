using System.ComponentModel;
using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Morris.Roslynk.Mcp.Hosting;

namespace Morris.Roslynk.McpTests.Hosting;

public class DaemonRecoveryTests
{
	[Fact]
	public async Task WhenTheDaemonHasStopped_ThenItIsStartedAgainAndTheSameClientsCallSucceeds()
	{
		int port = FreePort();
		WebApplication daemon = await StartDaemonAsync(port);
		try
		{
			await using McpClient client = await McpClient.CreateAsync(new HttpClientTransport(new HttpClientTransportOptions
			{
				Endpoint = new Uri($"http://localhost:{port}"),
				TransportMode = HttpTransportMode.StreamableHttp,
			}));

			int startCount = 0;
			var recovery = new DaemonRecovery(async _ =>
			{
				startCount++;
				daemon = await StartDaemonAsync(port);
			});

			Assert.Equal("pong", await PingAsync(recovery, client));
			Assert.Equal(0, startCount);

			await daemon.DisposeAsync();

			Assert.Equal("pong", await PingAsync(recovery, client));
			Assert.Equal(1, startCount);
		}
		finally
		{
			await daemon.DisposeAsync();
		}
	}

	[Fact]
	public async Task WhenConcurrentRequestsAreRefused_ThenTheDaemonIsNotStartedConcurrently()
	{
		int running = 0;
		int mostRunning = 0;
		bool started = false;
		var recovery = new DaemonRecovery(async _ =>
		{
			mostRunning = Math.Max(mostRunning, Interlocked.Increment(ref running));
			await Task.Yield();
			started = true;
			Interlocked.Decrement(ref running);
		});

		int[] results = await Task.WhenAll(Enumerable.Range(0, 8).Select(index => recovery.SendAsync(
			_ => started ? ValueTask.FromResult(index) : throw Refused(),
			CancellationToken.None)));

		Assert.Equal(Enumerable.Range(0, 8), results);
		Assert.Equal(1, mostRunning);
	}

	[Fact]
	public async Task WhenTheConnectionDropsPartWay_ThenTheRequestIsNotRepeated()
	{
		int sendCount = 0;
		int startCount = 0;
		var recovery = new DaemonRecovery(_ =>
		{
			startCount++;
			return Task.CompletedTask;
		});

		await Assert.ThrowsAsync<HttpRequestException>(() => recovery.SendAsync<int>(
			_ =>
			{
				sendCount++;
				throw new HttpRequestException(HttpRequestError.ResponseEnded);
			},
			CancellationToken.None));

		Assert.Equal(1, sendCount);
		Assert.Equal(0, startCount);
	}

	[Fact]
	public async Task WhenTheDaemonCannotBeStartedAgain_ThenTheClientIsToldWhy()
	{
		var recovery = new DaemonRecovery(_ => throw new TimeoutException("no daemon within 30s"));

		McpException exception = await Assert.ThrowsAsync<McpException>(() => recovery.SendAsync<int>(
			_ => throw Refused(),
			CancellationToken.None));

		Assert.Contains("no daemon within 30s", exception.Message);
	}

	private static HttpRequestException Refused() => new(HttpRequestError.ConnectionError);

	private static async Task<string> PingAsync(DaemonRecovery recovery, McpClient client)
	{
		CallToolResult result = await recovery.SendAsync(
			token => client.CallToolAsync(new CallToolRequestParams { Name = "ping_daemon" }, token),
			CancellationToken.None);

		return Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;
	}

	private static async Task<WebApplication> StartDaemonAsync(int port)
	{
		WebApplicationBuilder builder = WebApplication.CreateBuilder();
		builder.Logging.ClearProviders();
		builder.AddLoopbackOnlyKestrel(port);
		builder.Services.AddMcpServer().WithHttpTransport().WithTools<PingTool>();

		WebApplication app = builder.Build();
		app.MapMcp();
		await app.StartAsync();
		return app;
	}

	private static int FreePort()
	{
		using var listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		return ((IPEndPoint)listener.LocalEndpoint).Port;
	}

	[McpServerToolType]
	private sealed class PingTool
	{
		[McpServerTool(Name = "ping_daemon"), Description("Answers pong.")]
		public static string Ping() => "pong";
	}
}
