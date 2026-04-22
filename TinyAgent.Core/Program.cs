using Microsoft.Extensions.Logging;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;

namespace TinyAgent.Core;

class Program
{
    static void Main()
    {
        using ILoggerFactory loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());

        ILogger<Agent> agentLogger = loggerFactory.CreateLogger<Agent>();
        ILogger<Handler> handlerLogger = loggerFactory.CreateLogger<Handler>();
        ILogger<AgentOrchestrator> orchestratorLogger = loggerFactory.CreateLogger<AgentOrchestrator>();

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

        MessagePublisher messagePublisher = new();
        messagePublisher.Subscribe(new ConsoleMessageSubscriber());

        HistorySubscriber historySubscriber = new();
        messagePublisher.Subscribe(historySubscriber);

        Handler handler = new(inputProvider, openAIProvider, messagePublisher, historySubscriber, handlerLogger);
        Agent agent = new(agentLogger);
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