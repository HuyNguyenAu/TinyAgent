using Microsoft.Extensions.Logging;
using TinyAgent.Core.Tools;

namespace TinyAgent.Core.Runtime;

public sealed class UnsupportedStateException(State state) : Exception($"No handler implemented for state {state}.");

internal interface IStateProcessor
{
    IAsyncEnumerable<IMessage> HandleAsync(IMessage incomingMessage, CancellationToken cancellationToken);
}

public interface IStateHandler
{
    IAsyncEnumerable<IMessage> HandleAsync(State state, IMessage incomingMessage, CancellationToken cancellationToken);
}

internal sealed class StateHandler : IStateHandler
{
    private readonly Dictionary<State, IStateProcessor> _processors;
    private readonly HandleErrorStateHandler _errorStateHandler;
    private readonly ILogger<StateHandler> _logger;

    public StateHandler(IInputService inputService, IOpenAIProvider openAIProvider, ISkillCatalog skillCatalog, IToolCatalog toolCatalog, IPublisher messagePublisher, ILogger<StateHandler> logger)
    {
        _logger = logger;
        _errorStateHandler = new HandleErrorStateHandler(messagePublisher);
        _processors = CreateProcessors(inputService, openAIProvider, skillCatalog, toolCatalog, messagePublisher, _errorStateHandler);
    }

    public IAsyncEnumerable<IMessage> HandleAsync(State state, IMessage incomingMessage, CancellationToken cancellationToken)
    {
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Handling state: {State}", state);
        }

        ResetErrorStateIfNeeded(state, incomingMessage);

        return GetProcessor(state).HandleAsync(incomingMessage, cancellationToken);
    }

    private static Dictionary<State, IStateProcessor> CreateProcessors(
        IInputService inputService,
        IOpenAIProvider openAIProvider,
        ISkillCatalog skillCatalog,
        IToolCatalog toolCatalog,
        IPublisher messagePublisher,
        HandleErrorStateHandler errorStateHandler)
    {
        return new Dictionary<State, IStateProcessor>
        {
            [State.Idle] = new IdleStateHandler(inputService),
            [State.ParseInput] = new ParseInputStateHandler(inputService, messagePublisher),
            [State.Generate] = new GenerateStateHandler(openAIProvider, messagePublisher),
            [State.InvokeTool] = new InvokeToolStateHandler(skillCatalog, toolCatalog),
            [State.HandleError] = errorStateHandler
        };
    }

    private void ResetErrorStateIfNeeded(State state, IMessage incomingMessage)
    {
        if (incomingMessage is AbortMessage || (state == State.InvokeTool && incomingMessage is ToolInvocationResultMessage))
        {
            _errorStateHandler.Reset();
        }
    }

    private IStateProcessor GetProcessor(State state)
    {
        return _processors.TryGetValue(state, out IStateProcessor? processor)
            ? processor
            : throw new UnsupportedStateException(state);
    }
}