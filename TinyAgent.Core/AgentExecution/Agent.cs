namespace TinyAgent.Core.AgentExecution;

public interface IAgent
{
    AgentState CurrentState { get; }
    Task<IMessage> HandleAsync(IMessage @event, CancellationToken cancellationToken);
}

internal sealed class Agent(IEnumerable<IHandler> handlers) : IAgent
{
    private readonly Dictionary<AgentState, IHandler> _handlers = handlers.ToDictionary(handler => handler.State);
    private static readonly Dictionary<(AgentState, Type), AgentState> _transitions = new()
    {
        // Idle.
        { (AgentState.Idle, typeof(UserInputReceived)), AgentState.Parse },
        { (AgentState.Idle, typeof(ErrorOccurred)), AgentState.Panic },

        // Parse.
        { (AgentState.Parse, typeof(PromptRequested)), AgentState.Generate },
        { (AgentState.Parse, typeof(CommandRequested)), AgentState.ExecuteCommand },
        { (AgentState.Parse, typeof(ErrorOccurred)), AgentState.Panic },

        // Execute command.
        { (AgentState.ExecuteCommand, typeof(SessionClearRequested)), AgentState.Idle },
        { (AgentState.ExecuteCommand, typeof(ShutdownRequested)), AgentState.Terminated },
        { (AgentState.ExecuteCommand, typeof(ErrorOccurred)), AgentState.Panic },

        // Generate.
        { (AgentState.Generate, typeof(GenerationCompleted)), AgentState.Idle },
        { (AgentState.Generate, typeof(ToolExecutionRequested)), AgentState.InvokeTool },
        { (AgentState.Generate, typeof(ErrorOccurred)), AgentState.Panic },

        // Invoke tool.
        { (AgentState.InvokeTool, typeof(ToolExecutionCompleted)), AgentState.Generate },
        { (AgentState.InvokeTool, typeof(ToolExecutionFailed)), AgentState.HandleError },
        { (AgentState.InvokeTool, typeof(ErrorOccurred)), AgentState.Panic },

       
        // Handle error.
        { (AgentState.HandleError, typeof(RetryRequested)), AgentState.Generate },
        { (AgentState.HandleError, typeof(AbortRequested)), AgentState.Panic },
        { (AgentState.HandleError, typeof(ErrorOccurred)), AgentState.Panic },

        // Panic.
        { (AgentState.Panic, typeof(RebootRequested)), AgentState.Idle },
        { (AgentState.Panic, typeof(ShutdownRequested)), AgentState.Terminated },
        { (AgentState.Panic, typeof(ErrorOccurred)), AgentState.Panic },
    };

    public AgentState CurrentState { get; private set; } = AgentState.Idle;

    public async Task<IMessage> HandleAsync(IMessage @event, CancellationToken cancellationToken)
    {
        try
        {
            if (CurrentState == AgentState.Terminated)
            {
                return new TerminationRequested();
            }

            if (!_handlers.TryGetValue(CurrentState, out IHandler? handler))
            {
                throw new InvalidOperationException($"No handler found for current state {CurrentState}.");
            }

            IMessage result = await handler.HandleAsync(@event, cancellationToken);

            if (_transitions.TryGetValue((CurrentState, result.GetType()), out AgentState nextState))
            {
                CurrentState = nextState;
            }
            else
            {
                throw new InvalidOperationException($"No transition defined for state {CurrentState} and event {result.GetType().Name}.");
            }

            return result;
        }
        catch
        {
            CurrentState = AgentState.Terminated;
            throw;
        }
    }
}

