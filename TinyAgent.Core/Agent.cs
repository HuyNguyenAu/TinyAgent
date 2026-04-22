namespace TinyAgent.Core;

using System;

#region Types

public enum State
{
    Idle,
    ParseInput,
    ExecuteCommand,
    Generate,
    InvokeExtension,
    HandleError,
    Panic,
    Terminated
}

#endregion

#region Exceptions

public sealed class TransitionException(State currentState, string type, string[] expectedTypes)
    : Exception($"Failed to transition from state {currentState} with message {type}. Expected: {string.Join(", ", expectedTypes)}");

public sealed class TriggerException(State currentState, IMessage message, Exception? inner = null)
    : Exception($"Failed to process message {message.GetType().Name} in state {currentState}", inner);

#endregion

#region Messages

public sealed record InputMessage(string Content) : Message;
public sealed record PromptMessage(string Content) : Message;
public sealed record CommandMessage(string Name, string Arguments) : Message;
public sealed record CommandCompletedMessage() : Message;
public sealed record ToolCallMessage(string ToolName, string Arguments) : Message;
public sealed record ToolResultMessage(string Content) : Message;
public sealed record ToolErrorMessage(string Reason) : Message;
public sealed record RetryMessage() : Message;
public sealed record AbortMessage() : Message;
public sealed record GenerationCompletedMessage() : Message;
public sealed record ResetMessage() : Message;
public sealed record SystemExceptionMessage(Exception Exception) : Message;
public sealed record RebootMessage() : Message;
public sealed record ShutdownMessage() : Message;

#endregion

#region States

public interface IState
{
    public State Identity { get; }
    IState Transition(IMessage message);
}

internal sealed class IdleState : IState
{
    public State Identity => State.Idle;
    public IState Transition(IMessage message) => message switch
    {
        InputMessage => new ParseInputState(),
        _ => throw new TransitionException(Identity, message.Type, [nameof(InputMessage)])
    };
}

internal sealed class ParseInputState : IState
{
    public State Identity => State.ParseInput;
    public IState Transition(IMessage message) => message switch
    {
        PromptMessage => new GenerateState(),
        CommandMessage => new ExecuteCommandState(),
        _ => throw new TransitionException(Identity, message.Type, [nameof(PromptMessage), nameof(CommandMessage)])
    };
}

internal sealed class ExecuteCommandState : IState
{
    public State Identity => State.ExecuteCommand;
    public IState Transition(IMessage message) => message switch
    {
        CommandCompletedMessage => new IdleState(),
        SystemExceptionMessage => new PanicState(),
        _ => throw new TransitionException(Identity, message.Type, [nameof(CommandCompletedMessage), nameof(SystemExceptionMessage)])
    };
}

internal sealed class GenerateState : IState
{
    public State Identity => State.Generate;
    public IState Transition(IMessage message) => message switch
    {
        ToolCallMessage => new InvokeExtensionState(),
        GenerationCompletedMessage => new IdleState(),
        _ => throw new TransitionException(Identity, message.Type, [nameof(ToolCallMessage), nameof(GenerationCompletedMessage)])
    };
}

internal sealed class InvokeExtensionState : IState
{
    public State Identity => State.InvokeExtension;
    public IState Transition(IMessage message) => message switch
    {
        ToolResultMessage => new GenerateState(),
        ToolErrorMessage => new HandleErrorState(),
        _ => throw new TransitionException(Identity, message.Type, [nameof(ToolResultMessage), nameof(ToolErrorMessage)])
    };
}

internal sealed class HandleErrorState : IState
{
    public State Identity => State.HandleError;
    public IState Transition(IMessage message) => message switch
    {
        RetryMessage => new GenerateState(),
        AbortMessage => new IdleState(),
        _ => throw new TransitionException(Identity, message.Type, [nameof(RetryMessage), nameof(AbortMessage)])
    };
}

public sealed class PanicState : IState
{
    public State Identity => State.Panic;
    public IState Transition(IMessage message) => message switch
    {
        RebootMessage => new IdleState(),
        ShutdownMessage => new TerminatedState(),
        _ => throw new TransitionException(Identity, message.Type, [nameof(RebootMessage), nameof(ShutdownMessage)])
    };
}

internal sealed class TerminatedState : IState
{
    public State Identity => State.Terminated;
    public IState Transition(IMessage message) => this;
}

#endregion

public interface IAgent
{
    public IState CurrentState { get; }
    public void Trigger(IMessage message);
}

internal sealed class Agent(ILogger logger) : IAgent
{
    public IState CurrentState { get; private set; } = new IdleState();

    public void Trigger(IMessage message)
    {
        try
        {
            IState nextState = CurrentState.Transition(message);

            CurrentState = nextState;

            logger.LogDebug(
                "Transitioned to state {State} on message {MessageType}",
                CurrentState.Identity,
                message.GetType().Name
            );
        }
        catch (Exception e)
        {
            throw new TriggerException(CurrentState.Identity, message, e);
        }
    }
}