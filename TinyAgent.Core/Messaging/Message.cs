namespace TinyAgent.Core.Messaging;

public interface IMessage;

#region OpenAI Stream Messages

public sealed record OpenAITextYielded(string PartialContent) : IMessage;
public sealed record OpenAIToolCallRequested(string ToolId, string ToolName, string Arguments, string? FinalContent) : IMessage;
public sealed record OpenAIGenerationCompleted(string? FinalContent, string FinishReason) : IMessage;

#endregion

#region Agent Runner Events

public sealed record Initial() : IMessage;
public sealed record TerminationRequested() : IMessage;

#endregion

#region Agent Events

public sealed record UserInputReceived(string Content) : IMessage;
public sealed record PromptRequested(string Content) : IMessage;
public sealed record CommandRequested(string Name, string Arguments) : IMessage;
public sealed record SessionClearRequested() : IMessage;
public sealed record GenerationCompleted(string Content) : IMessage;
public sealed record ToolExecutionRequested(string ToolId, string ToolName, string Arguments, string Content) : IMessage;
public sealed record ToolExecutionCompleted(string ToolId, string ToolName, string Result) : IMessage;
public sealed record ToolExecutionFailed(string ToolId, string ToolName, string Reason, Exception? Exception = null) : IMessage;
public sealed record RetryRequested(string ToolId, string Reason) : IMessage;
public sealed record AbortRequested(string Reason) : IMessage;
public sealed record ErrorOccurred(string Reason, bool IsRecoverable, Exception? Exception = null) : IMessage;
public sealed record RebootRequested() : IMessage;
public sealed record ShutdownRequested() : IMessage;

#endregion

#region Tool Events

public sealed record ToolsDiscovered(string[] ToolNames) : IMessage;
public sealed record ToolExecutionStarted(string Content) : IMessage;

#endregion
