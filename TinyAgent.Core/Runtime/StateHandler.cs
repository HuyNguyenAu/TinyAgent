using Microsoft.Extensions.Logging;

namespace TinyAgent.Core.Runtime;

public sealed class UnsupportedStreamMessageException(string type, IReadOnlyList<string> expectedTypes)
    : Exception($"Expected stream message of type {string.Join(" or ", expectedTypes)} but received {type}.");
public sealed class UnsupportedStateException(State state) : Exception($"No handler implemented for state {state}.");

public interface IStateHandler
{
    IAsyncEnumerable<IMessage> HandleAsync(State state, IMessage incomingMessage, CancellationToken cancellationToken);
}

internal sealed class StateHandler : IStateHandler
{
    private readonly Dictionary<State, IStateProcessor> _processors;
    private readonly HandleErrorStateHandler _errorStateHandler;
    private readonly ILogger<StateHandler> _logger;

    public StateHandler(IInputService inputService, IOpenAIProvider openAIProvider, ISkillCatalog skillCatalog, SkillExecutor skillExecutor, IPublisher messagePublisher, ILogger<StateHandler> logger)
    {
        _logger = logger;
        _errorStateHandler = new HandleErrorStateHandler(messagePublisher);
        _processors = new Dictionary<State, IStateProcessor>
        {
            [State.Idle] = new IdleStateHandler(inputService),
            [State.ParseInput] = new ParseInputStateHandler(inputService, messagePublisher),
            [State.Generate] = new GenerateStateHandler(openAIProvider, messagePublisher),
            [State.InvokeTool] = new InvokeToolStateHandler(skillCatalog, skillExecutor),
            [State.HandleError] = _errorStateHandler
        };
    }

    public IAsyncEnumerable<IMessage> HandleAsync(State state, IMessage incomingMessage, CancellationToken cancellationToken)
    {
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Handling state: {State}", state);
        }

        if (incomingMessage is AbortMessage || (state == State.Generate && incomingMessage is ToolInvocationResultMessage))
        {
            _errorStateHandler.Reset();
        }

        return !_processors.TryGetValue(state, out IStateProcessor? processor)
            ? throw new UnsupportedStateException(state)
            : processor.HandleAsync(incomingMessage, cancellationToken);
    }
}

internal interface IStateProcessor
{
    IAsyncEnumerable<IMessage> HandleAsync(IMessage incomingMessage, CancellationToken cancellationToken);
}
