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
    private static readonly IReadOnlyDictionary<(State State, Type MessageType), State> stateTransitions =
        new Dictionary<(State, Type), State>
        {
            [(State.Idle, typeof(UserInputMessage))] = State.ParseInput,
            [(State.ParseInput, typeof(PromptRequestMessage))] = State.Generate,
            [(State.ParseInput, typeof(CommandRequestMessage))] = State.ExecuteCommand,
            [(State.ExecuteCommand, typeof(CommandExecutionCompletedMessage))] = State.Idle,
            [(State.ExecuteCommand, typeof(CommandErrorMessage))] = State.Panic,
            [(State.Generate, typeof(ToolInvocationMessage))] = State.InvokeTool,
            [(State.Generate, typeof(GenerationCompletedMessage))] = State.Idle,
            [(State.InvokeTool, typeof(ToolInvocationResultMessage))] = State.Generate,
            [(State.InvokeTool, typeof(ToolInvocationErrorMessage))] = State.HandleError,
            [(State.HandleError, typeof(RetryMessage))] = State.Generate,
            [(State.HandleError, typeof(AbortMessage))] = State.Idle,
            [(State.Panic, typeof(RebootMessage))] = State.Idle,
            [(State.Panic, typeof(ShutdownMessage))] = State.Terminated,
        };

    private static readonly IReadOnlyDictionary<State, string[]> expectedMessages =
        new Dictionary<State, string[]>
        {
            [State.Idle] = [nameof(UserInputMessage)],
            [State.ParseInput] = [nameof(PromptRequestMessage), nameof(CommandRequestMessage)],
            [State.ExecuteCommand] = [nameof(CommandExecutionCompletedMessage), nameof(CommandErrorMessage)],
            [State.Generate] = [nameof(ToolInvocationMessage), nameof(GenerationCompletedMessage)],
            [State.InvokeTool] = [nameof(ToolInvocationResultMessage), nameof(ToolInvocationErrorMessage)],
            [State.HandleError] = [nameof(RetryMessage), nameof(AbortMessage)],
            [State.Panic] = [nameof(RebootMessage), nameof(ShutdownMessage)],
            [State.Terminated] = []
        };

    public State CurrentState { get; private set; } = State.Idle;

    public void Trigger(IMessage incomingMessage)
    {
        try
        {
            if (CurrentState == State.Terminated)
            {
                return;
            }

            Type messageType = incomingMessage.GetType();

            if (!stateTransitions.TryGetValue((CurrentState, messageType), out State nextState))
            {
                throw new InvalidStateTransitionException(CurrentState, messageType.Name, ExpectedMessages(CurrentState));
            }

            CurrentState = nextState;

            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug("Transitioned to state {State} on message {MessageType}", CurrentState, messageType.Name);
            }
        }
        catch (Exception ex)
        {
            throw new MessageProcessingException(CurrentState, incomingMessage, ex);
        }
    }

    private static string[] ExpectedMessages(State state)
    {
        if (!expectedMessages.TryGetValue(state, out string[]? expected))
        {
            throw new InvalidOperationException($"Unhandled state: {state}");
        }

        return expected;
    }
}
