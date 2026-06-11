using System.ClientModel;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Chat;

namespace TinyAgent.Core.Utils;

public static class Extensions
{
    public static IServiceCollection AddTinyAgent(this IServiceCollection services, IConfiguration configuration)
    {
        // Configuration.
        services.AddOptions<OpenAIOptions>().Bind(configuration.GetRequiredSection(OpenAIOptions.SectionName));
        services.AddOptions<ToolRetryOptions>().Bind(configuration.GetRequiredSection(ToolRetryOptions.SectionName));
        services.AddOptions<ToolOptions>().Bind(configuration.GetRequiredSection(ToolOptions.SectionName));
        services.AddOptions<LogOptions>().Bind(configuration.GetRequiredSection(LogOptions.SectionName));
        services.AddOptions<SessionOptions>().Bind(configuration.GetRequiredSection(SessionOptions.SectionName));

        // OpenAI.
        services.AddSingleton(serviceProvider =>
        {
            OpenAIOptions options = serviceProvider.GetRequiredService<IOptions<OpenAIOptions>>().Value;
            return new ChatClient(options.Model, new ApiKeyCredential(options.ApiKey), new OpenAIClientOptions
            {
                Endpoint = new Uri(options.Endpoint)
            });
        });
        services.AddSingleton<IOpenAIProvider, OpenAIProvider>();
        services.AddSingleton<ISystemPromptService, SystemPromptService>();

        // Services.
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
        services.AddSingleton<IToolRetryTracker, ToolRetryTracker>();
        services.AddSingleton<ISessionStore, SessionStore>();

        // UI.
        services.AddSingleton<ITerminal, Terminal>();

        // Messaging.
        services.AddSingleton<IPublisher>(serviceProvider =>
       {
           return new Publisher([
                serviceProvider.GetRequiredService<ITerminal>(),
                serviceProvider.GetRequiredService<ISessionStore>()
           ]);
       });

        // Tools.
        services.AddSingleton<IToolLoader, ToolLoader>();
        services.AddSingleton<IToolCatalog, ToolCatalog>();

        // Input.
        services.AddSingleton<ICommandParser, CommandParser>();

        // Runtime.
        services.AddSingleton<IAgent, Agent>();
        services.AddSingleton<IAgentRunner, AgentRunner>();

        // Handlers.
        services.AddSingleton<IHandler, IdleHandler>();
        services.AddSingleton<IHandler, ParseHandler>();
        services.AddSingleton<IHandler, ExecuteCommandHandler>();
        services.AddSingleton<IHandler, GenerateHandler>();
        services.AddSingleton<IHandler, InvokeToolHandler>();
        services.AddSingleton<IHandler, HandleErrorHandler>();
        services.AddSingleton<IHandler, PanicHandler>();

        return services;
    }
}

