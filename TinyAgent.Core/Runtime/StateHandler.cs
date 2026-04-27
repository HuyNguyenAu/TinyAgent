using Microsoft.Extensions.Logging;

namespace TinyAgent.Core;

#region Exceptions

public sealed class UnsupportedStreamMessageException(string type, IReadOnlyList<string> expectedTypes)
    : Exception($"Expected stream message of type {string.Join(" or ", expectedTypes)} but received {type}.");
public sealed class UnsupportedStateException(State state) : Exception($"No handler implemented for state {state}.");

#endregion

public interface IStateHandler
{
    IAsyncEnumerable<IMessage> HandleAsync(State state, IMessage incomingMessage, CancellationToken cancellationToken);
}

internal sealed class StateHandler : IStateHandler
{
    private readonly IInputService _inputService;
    private readonly IOpenAIProvider _openAIProvider;
    private readonly ISkillCatalog _skillCatalog;
    private readonly SkillExecutor _skillExecutor;
    private readonly IPublisher _messagePublisher;
    private readonly ILogger<StateHandler> _logger;
    private readonly IReadOnlyDictionary<State, IStateProcessor> _processors;

    public StateHandler(
        IInputService inputService,
        IOpenAIProvider openAIProvider,
        ISkillCatalog skillCatalog,
        SkillExecutor skillExecutor,
        IPublisher messagePublisher,
        ILogger<StateHandler> logger)
    {
        _inputService = inputService;
        _openAIProvider = openAIProvider;
        _skillCatalog = skillCatalog;
        _skillExecutor = skillExecutor;
        _messagePublisher = messagePublisher;
        _logger = logger;

        _processors = new Dictionary<State, IStateProcessor>
        {
            [State.Idle] = new IdleStateHandler(_inputService),
            [State.ParseInput] = new ParseInputStateHandler(_inputService, _messagePublisher),
            [State.Generate] = new GenerateStateHandler(_openAIProvider, _messagePublisher),
            [State.InvokeTool] = new InvokeToolStateHandler(_skillCatalog, _skillExecutor)
        };
    }

    public IAsyncEnumerable<IMessage> HandleAsync(State state, IMessage incomingMessage, CancellationToken cancellationToken)
    {
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Handling state: {State}", state);
        }

        if (!_processors.TryGetValue(state, out IStateProcessor? processor))
        {
            throw new UnsupportedStateException(state);
        }

        return processor.HandleAsync(incomingMessage, cancellationToken);
    }
}

internal interface IStateProcessor
{
    State State { get; }
    IAsyncEnumerable<IMessage> HandleAsync(IMessage incomingMessage, CancellationToken cancellationToken);
}
