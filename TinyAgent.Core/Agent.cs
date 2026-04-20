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

public record EmptyMessage() : Message;
public record InputReceivedMessage(string Content) : Message;
public record CommandReceivedMessage(string Command, string[] Args) : Message;
public record PromptReceivedMessage(string Content) : Message;
public record ExtensionCallMessage(string ToolName, string Arguments) : Message;
public record ExtensionResultMessage(string Content) : Message;
public record FinalOutputMessage(string Content) : Message;
public record OperationSucceededMessage() : Message;
public record OperationFailedMessage(string Reason, Exception? Exception = null) : Message;
public record RetryRequestedMessage() : Message;
public record AbortRequestedMessage() : Message;
public record ResetRequestedMessage() : Message;
public record CriticalFailureMessage(string Reason, Exception Exception) : Message;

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
        if (message is InputReceivedMessage)
        {
            return new ParseInputState();
        }

        throw new TransitionException(Identity, message.Type, [nameof(CommandReceivedMessage)]);
    }
}

internal sealed class ParseInputState() : IState
{
    public State Identity => State.ParseInput;

    public IState Transition(IMessage message)
    {
        if (message is CommandReceivedMessage)
        {
            return new ExecuteCommandState();
        }
        else if (message is PromptReceivedMessage)
        {
            return new GenerateState();
        }

        throw new TransitionException(Identity, message.Type, [nameof(CommandReceivedMessage), nameof(PromptReceivedMessage)]);
    }
}

internal sealed class ExecuteCommandState : IState
{
    public State Identity => State.ExecuteCommand;

    public IState Transition(IMessage message)
    {
        if (message is OperationSucceededMessage)
        {
            return new CleanUpState();
        }
        else if (message is OperationFailedMessage)
        {
            return new HandleErrorState();
        }

        throw new TransitionException(Identity, message.Type, [nameof(OperationSucceededMessage), nameof(OperationFailedMessage)]);
    }
}

internal sealed class GenerateState : IState
{
    public State Identity => State.Generate;

    public IState Transition(IMessage message)
    {
        if (message is ExtensionCallMessage)
        {
            return new InvokeExtensionState();
        }
        else if (message is FinalOutputMessage)
        {
            return new CleanUpState();
        }
        else if (message is OperationFailedMessage)
        {
            return new HandleErrorState();
        }

        throw new TransitionException(Identity, message.Type, [nameof(ExtensionCallMessage), nameof(FinalOutputMessage), nameof(OperationFailedMessage)]);
    }
}

internal sealed class InvokeExtensionState : IState
{
    public State Identity => State.InvokeExtension;

    public IState Transition(IMessage message)
    {
        if (message is ExtensionResultMessage)
        {
            return new GenerateState();
        }
        else if (message is OperationFailedMessage)
        {
            return new HandleErrorState();
        }

        throw new TransitionException(Identity, message.Type, [nameof(ExtensionResultMessage), nameof(OperationFailedMessage)]);
    }
}

internal sealed class HandleErrorState : IState
{
    public State Identity => State.HandleError;

    public IState Transition(IMessage message)
    {
        if (message is RetryRequestedMessage)
        {
            return new GenerateState();
        }
        else if (message is AbortRequestedMessage)
        {
            return new CleanUpState();
        }

        throw new TransitionException(Identity, message.Type, [nameof(RetryRequestedMessage), nameof(AbortRequestedMessage)]);
    }
}

internal sealed class CleanUpState : IState
{
    public State Identity => State.CleanUp;

    public IState Transition(IMessage message)
    {
        if (message is ResetRequestedMessage)
        {
            return new IdleState();
        }
        else if (message is CriticalFailureMessage)
        {
            return new PanicState();
        }

        throw new TransitionException(Identity, message.Type, [nameof(ResetRequestedMessage), nameof(CriticalFailureMessage)]);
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
            IState nextState = CurrentState.Transition(message);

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