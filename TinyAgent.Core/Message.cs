namespace TinyAgent.Core;

public interface IMessage
{
    public string Type { get; }
}

public abstract record Message : IMessage
{
    public string Type => GetType().Name;
}

// Agent messages.
public record EmptyMessage() : Message;
public record InputReceivedMessage(string Content) : Message;
public record CommandReceivedMessage(string Command, string[] Args) : Message;
public record PromptReceivedMessage(string Content) : Message;
public record ExtensionCallMessage(string ToolName, string Arguments) : Message;
public record ExtensionResultMessage(string Content) : Message;
public record OperationSucceededMessage() : Message;
public record OperationFailedMessage(string Reason, Exception? Exception = null) : Message;
public record RetryRequestedMessage() : Message;
public record AbortRequestedMessage() : Message;
public record ResetRequestedMessage() : Message;
public record CriticalFailureMessage(string Reason, Exception Exception) : Message;

// OpenAI provider messages.
public record TextChunkReceivedMessage(string Content) : Message;
public record LengthLimitReachedMessage(string Content) : Message;
public record FinalOutputMessageReceived(string Content) : Message;
public record ToolCallReceivedMessage(string ToolName, string Arguments) : Message;