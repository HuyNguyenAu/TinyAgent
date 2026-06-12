using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;

namespace TinyAgent.Core;

class Program
{
    static async Task Main(string[] args)
    {
        using CancellationTokenSource cancellationTokenSource = new();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancellationTokenSource.Cancel(); };

        HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

        // Configure Serilog.
        builder.AddSerilogLogging();

        // Register TinyAgent services.
        builder.Services.AddTinyAgent(builder.Configuration);

        using IHost host = builder.Build();
        await host.StartAsync(cancellationTokenSource.Token);

        IAgentRunner agentRunner = host.Services.GetRequiredService<IAgentRunner>();
        ILogger<Program> logger = host.Services.GetRequiredService<ILogger<Program>>();

        try
        {
            logger.LogInformation("Discovering tools...");
            IToolCatalog toolCatalog = host.Services.GetRequiredService<IToolCatalog>();
            await toolCatalog.DiscoverToolsAsync(cancellationTokenSource.Token);

            IPublisher publisher = host.Services.GetRequiredService<IPublisher>();
            publisher.Publish(new ToolsDiscovered([.. toolCatalog.GetTools().Select(t => t.Name)]));

            logger.LogInformation("Starting agent execution...");
            await agentRunner.RunAsync(cancellationTokenSource.Token);
            logger.LogInformation("Agent execution completed.");
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("Agent execution cancelled.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred during agent execution.");
        }
        finally
        {
            await host.StopAsync(TimeSpan.FromSeconds(5));
            await Log.CloseAndFlushAsync();
        }
    }
}
