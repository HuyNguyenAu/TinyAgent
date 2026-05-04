using Microsoft.Extensions.Logging;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;

namespace TinyAgent.Core;

class Program
{
    static void Main()
    {
        using ILoggerFactory loggerFactory = CreateLoggerFactory();
        ChatClient client = CreateChatClient();
        HistoryConsumer historyConsumer = new();
        MessagePublisher messagePublisher = CreateMessagePublisher(historyConsumer);

        string skillsFolder = "C:\\Users\\Kaze\\source\\repos\\TinyAgent\\TinyAgent.Skills";
        SkillCatalog skillCatalog = CreateSkillCatalog(skillsFolder);

        ToolCatalog toolCatalog = CreateToolCatalog(skillCatalog);
        ISystemPromptService systemPromptService = new SystemPromptService(skillCatalog, toolCatalog);

        StateHandler handler = CreateStateHandler(loggerFactory, client, historyConsumer, toolCatalog, systemPromptService, skillCatalog, messagePublisher);
        AgentRunner orchestrator = CreateAgentRunner(loggerFactory, handler);

        RunOrchestrator(orchestrator);
    }

    private static ILoggerFactory CreateLoggerFactory()
    {
        return LoggerFactory.Create(builder => builder.AddConsole());
    }

    private static ChatClient CreateChatClient()
    {
        return new("MODEL_NAME", new ApiKeyCredential("local-no-key-needed"), new OpenAIClientOptions
        {
            Endpoint = new Uri("http://127.0.0.1:8080/")
        });
    }

    private static MessagePublisher CreateMessagePublisher(HistoryConsumer historyConsumer)
    {
        MessagePublisher messagePublisher = new();
        messagePublisher.Register(new ConsoleConsumer());
        messagePublisher.Register(historyConsumer);
        return messagePublisher;
    }

    private static SkillCatalog CreateSkillCatalog(string skillsFolder)
    {
        return new(skillsFolder, new SkillValidator(), new SkillParser());
    }

    private static ToolCatalog CreateToolCatalog(ISkillCatalog skillCatalog)
    {
        return new([new ReadFileTool(), new WriteFileTool(), new LoadSkillTool(skillCatalog)]);
    }

    private static StateHandler CreateStateHandler(
        ILoggerFactory loggerFactory,
        ChatClient client,
        HistoryConsumer historyConsumer,
        ToolCatalog toolCatalog,
        ISystemPromptService systemPromptService,
        SkillCatalog skillCatalog,
        MessagePublisher messagePublisher)
    {
        return new(
            new InputService(),
            new OpenAIProvider(client, historyConsumer, toolCatalog, systemPromptService),
            skillCatalog,
            toolCatalog,
            messagePublisher,
            loggerFactory.CreateLogger<StateHandler>()
        );
    }

    private static AgentRunner CreateAgentRunner(ILoggerFactory loggerFactory, StateHandler handler)
    {
        return new(
            new Agent(loggerFactory.CreateLogger<Agent>()),
            handler,
            loggerFactory.CreateLogger<AgentRunner>()
        );
    }

    private static void RunOrchestrator(AgentRunner orchestrator)
    {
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
