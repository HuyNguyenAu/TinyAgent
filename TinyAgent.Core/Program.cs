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
        ChatClient client = new("MODEL_NAME", new ApiKeyCredential("local-no-key-needed"), new OpenAIClientOptions { Endpoint = new Uri("http://127.0.0.1:8080/") });
        HistoryConsumer historyConsumer = new();
        MessagePublisher messagePublisher = new();
        messagePublisher.Register(new ConsoleConsumer());
        messagePublisher.Register(historyConsumer);

        string rootFolder = AppDomain.CurrentDomain.BaseDirectory;
        string skillsFolder = Path.Combine(rootFolder, "tiny_agent", "skills");

        ProcessRunner processRunner = new();
        SkillValidator skillValidator = new();
        SkillParser skillParser = new();
        SkillCatalog skillCatalog = new(skillsFolder, skillValidator, skillParser);
        SkillExecutor skillExecutor = new(processRunner);
        ISystemPromptService systemPromptService = new SystemPromptService(skillCatalog);

        StateHandler handler = new(
            new InputService(),
            new OpenAIProvider(client, historyConsumer, systemPromptService),
            skillCatalog,
            skillExecutor,
            messagePublisher,
            loggerFactory.CreateLogger<StateHandler>()
        );

        AgentRunner orchestrator = new(
            new Agent(loggerFactory.CreateLogger<Agent>()),
            handler,
            loggerFactory.CreateLogger<AgentRunner>()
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
    }
}
