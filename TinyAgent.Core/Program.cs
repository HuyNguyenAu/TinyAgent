using Microsoft.Extensions.Logging;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("TinyAgent.Tests")]
namespace TinyAgent.Core;

class Program
{
    static void Main()
    {
        using ILoggerFactory loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.AddConsole();
        });

        Logger<IAgent> agentLogger = new(loggerFactory);
        Logger<Handler> handlerLogger = new(loggerFactory);
        Logger<IAgentOrchestrator> orchestratorLogger = new(loggerFactory);

        ChatClient client = new(
            "MODEL_NAME",
            new ApiKeyCredential("local-no-key-needed"),
            new OpenAIClientOptions()
            {
                Endpoint = new Uri("http://127.0.0.1:8080/")
            }
        );

        InputProvider inputProvider = new();
        OpenAIProvider openAIProvider = new(client);
        StreamEventPublisher streamEventPublisher = new();
        streamEventPublisher.Subscribe(new ConsoleStreamEventSubscriber());

        Agent agent = new(agentLogger);
        Handler handler = new(inputProvider, openAIProvider, streamEventPublisher, handlerLogger);
        AgentOrchestrator orchestrator = new(agent, handler, orchestratorLogger);

        using CancellationTokenSource cancellationTokenSource = new();

        try
        {
            orchestrator.RunAsync(cancellationTokenSource.Token).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"An error occurred: {ex.Message}");
        }
        finally
        {
            cancellationTokenSource.Cancel();
        }
    }
}