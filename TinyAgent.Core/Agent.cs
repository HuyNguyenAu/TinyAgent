using Microsoft.Extensions.Logging;

namespace TinyAgent.Core;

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

public sealed class TransitionException(State currentState, string type, IReadOnlyList<string> expectedTypes)
    : Exception($"Failed to transition from state {currentState} with message {type}. Expected: {string.Join(", ", expectedTypes)}");

public sealed class TriggerException(State currentState, IMessage message, Exception? inner = null)
    : Exception($"Failed to process message {message.GetType().Name} in state {currentState}", inner);

#endregion

#region Messages

public sealed record InputMessage(string Content): IMessage;
public sealed record PromptMessage(string Content): IMessage;
public sealed record CommandMessage(string Name, string Arguments): IMessage;
public sealed record CommandCompletedMessage(): IMessage;
public sealed record ToolCallMessage(string ToolName, string Arguments): IMessage;
public sealed record ToolResultMessage(string Content): IMessage;
public sealed record ToolErrorMessage(string Reason): IMessage;
public sealed record RetryMessage(): IMessage;
public sealed record AbortMessage(): IMessage;
public sealed record GenerationCompletedMessage(): IMessage;
public sealed record ResetMessage(): IMessage;
public sealed record SystemExceptionMessage(Exception Exception): IMessage;
public sealed record RebootMessage(): IMessage;
public sealed record ShutdownMessage(): IMessage;

#endregion

public interface IAgent
{
    public State CurrentState { get; }
    public void Trigger(IMessage message);
}

internal sealed class Agent(ILogger<Agent> logger) : IAgent
{
    public State CurrentState { get; private set; } = State.Idle;

    public void Trigger(IMessage message)
    {
        try
        {
            string[] expectedTypes = CurrentState switch
            {
                State.Idle => [nameof(InputMessage)],
                State.ParseInput => [nameof(PromptMessage), nameof(CommandMessage)],
                State.ExecuteCommand => [nameof(CommandCompletedMessage), nameof(SystemExceptionMessage)],
                State.Generate => [nameof(ToolCallMessage), nameof(GenerationCompletedMessage)],
                State.InvokeExtension => [nameof(ToolResultMessage), nameof(ToolErrorMessage)],
                State.HandleError => [nameof(RetryMessage), nameof(AbortMessage)],
                State.Panic => [nameof(RebootMessage), nameof(ShutdownMessage)],
                State.Terminated => [],
                _ => throw new InvalidOperationException($"Unhandled state: {CurrentState}")
            };

            State nextState = CurrentState switch
            {
                State.Idle when message is InputMessage => State.ParseInput,
                State.ParseInput when message is PromptMessage => State.Generate,
                State.ParseInput when message is CommandMessage => State.ExecuteCommand,
                State.ExecuteCommand when message is CommandCompletedMessage => State.Idle,
                State.ExecuteCommand when message is SystemExceptionMessage => State.Panic,
                State.Generate when message is ToolCallMessage => State.InvokeExtension,
                State.Generate when message is GenerationCompletedMessage => State.Idle,
                State.InvokeExtension when message is ToolResultMessage => State.Generate,
                State.InvokeExtension when message is ToolErrorMessage => State.HandleError,
                State.HandleError when message is RetryMessage => State.Generate,
                State.HandleError when message is AbortMessage => State.Idle,
                State.Panic when message is RebootMessage => State.Idle,
                State.Panic when message is ShutdownMessage => State.Terminated,
                State.Terminated => State.Terminated,
                _ => throw new TransitionException(CurrentState, message.GetType().Name, expectedTypes)
            };

            CurrentState = nextState;

            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug(
                    "Transitioned to state {State} on message {MessageType}",
                    CurrentState,
                    message.GetType().Name
                );
            }
        }
        catch (Exception e)
        {
            throw new TriggerException(CurrentState, message, e);
        }
    }
}