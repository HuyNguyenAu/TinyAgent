using Microsoft.Extensions.Logging;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;
using TinyAgent.Core.Tools;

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

        string skillsFolder = "C:\\Users\\Kaze\\source\\repos\\TinyAgent\\TinyAgent.Skills";

        SkillValidator skillValidator = new();
        SkillParser skillParser = new();
        SkillCatalog skillCatalog = new(skillsFolder, skillValidator, skillParser);

        ToolCatalog toolCatalog = new([new ReadFileTool(), new WriteFileTool()]);
        ISystemPromptService systemPromptService = new SystemPromptService(skillCatalog, toolCatalog);

        StateHandler handler = new(
            new InputService(),
            new OpenAIProvider(client, historyConsumer, toolCatalog, systemPromptService),
            skillCatalog,
            toolCatalog,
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
        catch (Exception ex)
        {
            Console.WriteLine($"An error occurred: {ex.Message}");
        }
    }
}
