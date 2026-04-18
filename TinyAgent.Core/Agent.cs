namespace TinyAgent.Core;

internal enum State
{
    Idle,
    ProcessInput,
    ExecuteCommand,
    LLM,
    EvaluateResponse,
    ExecuteTool,
    HandleError,
    CleanUp,
    Panic,
}

public enum Trigger
{
    Submit,
    Command,
    ToolCall,
    Stop,
    Error,
    Unrecoverable,
    None,
}

internal sealed class TransitionException(State currentState, Trigger trigger) : Exception($"Unexpected transition from {currentState} on trigger {trigger}");

public interface IAgent
{
    public void Transition(Trigger trigger);
}

internal sealed class Agent : IAgent
{
    private State _currentState = State.Idle;
    private readonly Dictionary<(State, Trigger), State> _transitions = new()
    {
        // Initial state.
        {(State.Idle, Trigger.Submit), State.ProcessInput},
        // ProcessInput transitions.
        {(State.ProcessInput, Trigger.Command), State.ExecuteCommand},
        {(State.ProcessInput, Trigger.None), State.LLM},
        {(State.ProcessInput, Trigger.Error), State.HandleError},
        // ExecuteCommand transitions.
        {(State.ExecuteCommand, Trigger.None), State.CleanUp},
        {(State.ExecuteCommand, Trigger.Error), State.HandleError},
        // LLM transitions.
        {(State.LLM, Trigger.None), State.EvaluateResponse},
        {(State.LLM, Trigger.Error), State.HandleError},
        // EvaluateResponse transitions.
        {(State.EvaluateResponse, Trigger.None), State.LLM},
        {(State.EvaluateResponse, Trigger.ToolCall), State.ExecuteTool},
        {(State.EvaluateResponse, Trigger.Stop), State.CleanUp},
        // ExecuteTool transitions.
        {(State.ExecuteTool, Trigger.None), State.LLM},
        {(State.ExecuteTool, Trigger.Error), State.HandleError},
        // HandleError transitions.
        {(State.HandleError, Trigger.None), State.LLM},
        {(State.HandleError, Trigger.Unrecoverable), State.CleanUp},
        // CleanUp transitions.
        {(State.CleanUp, Trigger.None), State.Idle},
        {(State.CleanUp, Trigger.Error), State.Panic}
    };

    public void Transition(Trigger trigger)
    {
        if (_transitions.TryGetValue((_currentState, trigger), out var nextState))
        {
            _currentState = nextState;
            return;
        }

        throw new TransitionException(_currentState, trigger);
    }
}
