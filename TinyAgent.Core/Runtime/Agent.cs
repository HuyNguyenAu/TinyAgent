using Microsoft.Extensions.Logging;

namespace TinyAgent.Core.Runtime;

public enum State { Idle, ParseInput, ExecuteCommand, Generate, InvokeTool, HandleError, Panic, Terminated }

public sealed class InvalidStateTransitionException(State currentState, string type, string[] expectedTypes)
    : Exception($"Failed to transition from state {currentState} with message {type}. Expected: {string.Join(", ", expectedTypes)}");
public sealed class MessageProcessingException(State currentState, IMessage message, Exception? inner = null)
    : Exception($"Failed to process message {message.GetType().Name} in state {currentState}", inner);

public sealed record UserInputMessage(string Content) : IMessage;
public sealed record PromptRequestMessage(string Content) : IMessage;
public sealed record CommandRequestMessage(string Name, string Arguments) : IMessage;
public sealed record CommandExecutionCompletedMessage() : IMessage;
public sealed record ToolInvocationMessage(string ToolId, string Name, string Arguments) : IMessage;
public sealed record ToolInvocationResultMessage(string ToolId, string Content) : IMessage;
public sealed record ToolInvocationErrorMessage(string ToolId, string Reason) : IMessage;
public sealed record RetryMessage(string Reason) : IMessage;
public sealed record AbortMessage(string Reason) : IMessage;
public sealed record GenerationCompletedMessage() : IMessage;
public sealed record CommandErrorMessage(Exception Exception) : IMessage;
public sealed record RebootMessage() : IMessage;
public sealed record ShutdownMessage() : IMessage;

public interface IAgent
{
    State CurrentState { get; }
    void Trigger(IMessage incomingMessage);
}

internal sealed class Agent(ILogger<Agent> logger) : IAgent
{
    public State CurrentState { get; private set; } = State.Idle;

    public void Trigger(IMessage incomingMessage)
    {
        try
        {
            CurrentState = (CurrentState, incomingMessage) switch
            {
                (State.Idle, UserInputMessage) => State.ParseInput,
                (State.ParseInput, PromptRequestMessage) => State.Generate,
                (State.ParseInput, CommandRequestMessage) => State.ExecuteCommand,
                (State.ExecuteCommand, CommandExecutionCompletedMessage) => State.Idle,
                (State.ExecuteCommand, CommandErrorMessage) => State.Panic,
                (State.Generate, ToolInvocationMessage) => State.InvokeTool,
                (State.Generate, GenerationCompletedMessage) => State.Idle,
                (State.InvokeTool, ToolInvocationResultMessage) => State.Generate,
                (State.InvokeTool, ToolInvocationErrorMessage) => State.HandleError,
                (State.HandleError, RetryMessage) => State.Generate,
                (State.HandleError, AbortMessage) => State.Idle,
                (State.Panic, RebootMessage) => State.Idle,
                (State.Panic, ShutdownMessage) => State.Terminated,
                (State.Terminated, _) => State.Terminated,
                _ => throw new InvalidStateTransitionException(CurrentState, incomingMessage.GetType().Name, ExpectedMessages(CurrentState))
            };

            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug("Transitioned to state {State} on message {MessageType}", CurrentState, incomingMessage.GetType().Name);
            }
        }
        catch (Exception ex)
        {
            throw new MessageProcessingException(CurrentState, incomingMessage, ex);
        }

        static string[] ExpectedMessages(State state)
        {
            return state switch
            {
                State.Idle => [nameof(UserInputMessage)],
                State.ParseInput => [nameof(PromptRequestMessage), nameof(CommandRequestMessage)],
                State.ExecuteCommand => [nameof(CommandExecutionCompletedMessage), nameof(CommandErrorMessage)],
                State.Generate => [nameof(ToolInvocationMessage), nameof(GenerationCompletedMessage)],
                State.InvokeTool => [nameof(ToolInvocationResultMessage), nameof(ToolInvocationErrorMessage)],
                State.HandleError => [nameof(RetryMessage), nameof(AbortMessage)],
                State.Panic => [nameof(RebootMessage), nameof(ShutdownMessage)],
                State.Terminated => [],
                _ => throw new InvalidOperationException($"Unhandled state: {state}")
            };
        }
    }
}
