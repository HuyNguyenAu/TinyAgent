namespace TinyAgent.Core;

public enum State
{
    Idle,
    ParseInput,
    ExecuteCommand,
    Generate,
    InvokeExtension,
    HandleError,
    CleanUp,
    Panic
}

public sealed class TransitionException(State currentState, string type, string[] expectedTypes)
    : Exception($"Failed to transition from state {currentState} with message {type}. Expected message {string.Join(" or ", expectedTypes)}");
public sealed class TriggerException(State currentState, IMessage message, Exception? inner = null)
    : Exception($"Failed to process message {message.GetType().Name} in state {currentState}", inner);

public interface IMessage
{
    public string Type { get; }
}

public abstract record Message : IMessage
{
    public string Type => GetType().Name;
}

public record InputReceived(string Content) : Message;
public record CliCommandReceived(string Command, string[] Args) : Message;
public record PromptReceived(string Content) : Message;
public record ExtensionCall(string ToolName, string Arguments) : Message;
public record ExtensionResult(string Content) : Message;
public record FinalOutput(string Content) : Message;
public record OperationSucceeded() : Message;
public record OperationFailed(string Reason, Exception? Exception = null) : Message;
public record RetryRequested() : Message;
public record AbortRequested() : Message;
public record ResetRequested() : Message;
public record CriticalFailure(string Reason, Exception Exception) : Message;

public interface IState
{
    public State Identity { get; }

    IState Transition(IMessage message);
}

internal sealed class IdleState : IState
{
    public State Identity => State.Idle;

    public IState Transition(IMessage message)
    {
        if (message is InputReceived)
        {
            return new ParseInputState();
        }

        throw new TransitionException(Identity, message.Type, [nameof(CliCommandReceived)]);
    }
}

internal sealed class ParseInputState() : IState
{
    public State Identity => State.ParseInput;

    public IState Transition(IMessage message)
    {
        if (message is CliCommandReceived)
        {
            return new ExecuteCommandState();
        }
        else if (message is PromptReceived)
        {
            return new GenerateState();
        }

        throw new TransitionException(Identity, message.Type, [nameof(CliCommandReceived), nameof(PromptReceived)]);
    }
}

internal sealed class ExecuteCommandState : IState
{
    public State Identity => State.ExecuteCommand;

    public IState Transition(IMessage message)
    {
        if (message is OperationSucceeded)
        {
            return new CleanUpState();
        }
        else if (message is OperationFailed)
        {
            return new HandleErrorState();
        }

        throw new TransitionException(Identity, message.Type, [nameof(OperationSucceeded), nameof(OperationFailed)]);
    }
}

internal sealed class GenerateState : IState
{
    public State Identity => State.Generate;

    public IState Transition(IMessage message)
    {
        if (message is ExtensionCall)
        {
            return new InvokeExtensionState();
        }
        else if (message is FinalOutput)
        {
            return new CleanUpState();
        }
        else if (message is OperationFailed)
        {
            return new HandleErrorState();
        }

        throw new TransitionException(Identity, message.Type, [nameof(ExtensionCall), nameof(FinalOutput), nameof(OperationFailed)]);
    }
}

internal sealed class InvokeExtensionState : IState
{
    public State Identity => State.InvokeExtension;

    public IState Transition(IMessage message)
    {
        if (message is ExtensionResult)
        {
            return new GenerateState();
        }
        else if (message is OperationFailed)
        {
            return new HandleErrorState();
        }

        throw new TransitionException(Identity, message.Type, [nameof(ExtensionResult), nameof(OperationFailed)]);
    }
}

internal sealed class HandleErrorState : IState
{
    public State Identity => State.HandleError;

    public IState Transition(IMessage message)
    {
        if (message is RetryRequested)
        {
            return new GenerateState();
        }
        else if (message is AbortRequested)
        {
            return new CleanUpState();
        }

        throw new TransitionException(Identity, message.Type, [nameof(RetryRequested), nameof(AbortRequested)]);
    }
}

internal sealed class CleanUpState : IState
{
    public State Identity => State.CleanUp;

    public IState Transition(IMessage message)
    {
        if (message is ResetRequested)
        {
            return new IdleState();
        }
        else if (message is CriticalFailure)
        {
            return new PanicState();
        }

        throw new TransitionException(Identity, message.Type, [nameof(ResetRequested), nameof(CriticalFailure)]);
    }
}

internal sealed class PanicState : IState
{
    public State Identity => State.Panic;

    public IState Transition(IMessage message)
    {
        return this; // Terminal state, no transitions allowed.
    }
}

public interface IAgent
{
    public IState CurrentState { get; }

    public void Trigger(IMessage message);
}

internal sealed class Agent : IAgent
{
    public IState CurrentState { get; private set; } = new IdleState();

    public void Trigger(IMessage message)
    {
        try
        {
            var nextState = CurrentState.Transition(message);

            if (nextState == CurrentState && CurrentState.Identity != State.Panic)
            {
                throw new TriggerException(CurrentState.Identity, message);
            }

            CurrentState = nextState;
        }
        catch (Exception e)
        {
            throw new TriggerException(CurrentState.Identity, message, e);
        }
    }
}