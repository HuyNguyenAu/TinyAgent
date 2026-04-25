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

public sealed record InputMessage(string Content) : IMessage;
public sealed record PromptMessage(string Content) : IMessage;
public sealed record CommandMessage(string Name, string Arguments) : IMessage;
public sealed record CommandCompletedMessage() : IMessage;
public sealed record ExtensionCallMessage(string FileName, string Arguments) : IMessage;
public sealed record ExtensionResultMessage(string Content) : IMessage;
public sealed record ExtensionErrorMessage(string Reason) : IMessage;
public sealed record RetryMessage() : IMessage;
public sealed record AbortMessage() : IMessage;
public sealed record GenerationCompletedMessage() : IMessage;
public sealed record ResetMessage() : IMessage;
public sealed record SystemExceptionMessage(Exception Exception) : IMessage;
public sealed record RebootMessage() : IMessage;
public sealed record ShutdownMessage() : IMessage;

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
            State nextState = (CurrentState, message) switch
            {
                (State.Idle, InputMessage) => State.ParseInput,
                (State.ParseInput, PromptMessage) => State.Generate,
                (State.ParseInput, CommandMessage) => State.ExecuteCommand,
                (State.ExecuteCommand, CommandCompletedMessage) => State.Idle,
                (State.ExecuteCommand, SystemExceptionMessage) => State.Panic,
                (State.Generate, ExtensionCallMessage) => State.InvokeExtension,
                (State.Generate, GenerationCompletedMessage) => State.Idle,
                (State.InvokeExtension, ExtensionResultMessage) => State.Generate,
                (State.InvokeExtension, ExtensionErrorMessage) => State.HandleError,
                (State.HandleError, RetryMessage) => State.Generate,
                (State.HandleError, AbortMessage) => State.Idle,
                (State.Panic, RebootMessage) => State.Idle,
                (State.Panic, ShutdownMessage) => State.Terminated,
                (State.Terminated, _) => State.Terminated,
                _ => throw new TransitionException(CurrentState, message.GetType().Name, ExpectedMessages(CurrentState))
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

        static IReadOnlyList<string> ExpectedMessages(State state) => state switch
        {
            State.Idle => [nameof(InputMessage)],
            State.ParseInput => [nameof(PromptMessage), nameof(CommandMessage)],
            State.ExecuteCommand => [nameof(CommandCompletedMessage), nameof(SystemExceptionMessage)],
            State.Generate => [nameof(ExtensionCallMessage), nameof(GenerationCompletedMessage)],
            State.InvokeExtension => [nameof(ExtensionResultMessage), nameof(ExtensionErrorMessage)],
            State.HandleError => [nameof(RetryMessage), nameof(AbortMessage)],
            State.Panic => [nameof(RebootMessage), nameof(ShutdownMessage)],
            State.Terminated => [],
            _ => throw new InvalidOperationException($"Unhandled state: {state}")
        };
    }
}