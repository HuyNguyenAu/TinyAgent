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
        ChatClient client = new(
            "MODEL_NAME",
            new ApiKeyCredential("local-no-key-needed"),
            new OpenAIClientOptions { Endpoint = new Uri("http://127.0.0.1:8080/") }
        );

        HistoryConsumer historyConsumer = new();
        MessagePublisher messagePublisher = new();
        messagePublisher.Register(new ConsoleConsumer());
        messagePublisher.Register(historyConsumer);

        ProcessRunner processRunner = new();

        string rootFolder = AppDomain.CurrentDomain.BaseDirectory;
        string skillsFolder = Path.Combine(rootFolder, "tiny_agent", "skills");

        Handler handler = new(
            new InputService(),
            new OpenAIProvider(client, historyConsumer),
            new SkillService(skillsFolder, processRunner),
            messagePublisher,
            loggerFactory.CreateLogger<Handler>()
        );

        AgentOrchestrator orchestrator = new(
            new Agent(loggerFactory.CreateLogger<Agent>()),
            handler,
            loggerFactory.CreateLogger<AgentOrchestrator>()
        );

        using CancellationTokenSource cancellationTokenSource = new();

        try
        {
            orchestrator.RunAsync(cancellationTokenSource.Token).GetAwaiter().GetResult();
        }
        catch (Exception e)
        {
            Console.WriteLine($"An error occurred: {e.Message}");
        }
        finally
        {
            cancellationTokenSource.Cancel();
        }
    }
}