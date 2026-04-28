using System.Text;

namespace TinyAgent.Core.Messaging;

public enum HistoryEntryRole { System, Assistant, User, Developer, ToolCall, ToolResult, ToolError }
public sealed record HistoryEntry(HistoryEntryRole Role, string Content, string? ToolId = null, string? ToolName = null, string? ToolArguments = null);

public interface IHistoryConsumer : IConsumer { HistoryEntry[] GetHistory(); }

internal sealed class HistoryConsumer : IHistoryConsumer
{
    private readonly List<HistoryEntry> _entries = [];
    private readonly StringBuilder _assistantBuffer = new();
    private readonly Lock _sync = new();

    public HistoryEntry[] GetHistory()
    {
        lock (_sync)
        {
            return [.. _entries];
        }
    }

    public void OnMessage(IMessage message)
    {
        lock (_sync)
        {
            switch (message)
            {
                case PromptRequestMessage promptMessage:
                    CommitAssistantBuffer();
                    _entries.Add(new HistoryEntry(HistoryEntryRole.User, promptMessage.Content));
                    break;
                case AssistantTextChunkMessage chunk:
                    _ = _assistantBuffer.Append(chunk.Content);
                    break;
                case TextLengthLimitReachedMessage length:
                    _ = _assistantBuffer.Append(length.Content);
                    CommitAssistantBuffer();
                    break;
                case FinalAssistantOutputMessage final:
                    _ = _assistantBuffer.Append(final.Content);
                    CommitAssistantBuffer();
                    break;
                case OpenAIToolCallMessage call:
                    CommitAssistantBuffer();
                    _entries.Add(new HistoryEntry(HistoryEntryRole.ToolCall, call.Arguments, call.ToolId, call.ToolName, call.Arguments));
                    break;
                case ToolInvocationResultMessage result:
                    _entries.Add(new HistoryEntry(HistoryEntryRole.ToolResult, result.Content, result.ToolId));
                    break;
                case ToolInvocationErrorMessage error:
                    _entries.Add(new HistoryEntry(HistoryEntryRole.ToolError, error.Reason, error.ToolId));
                    break;
            }
        }
    }

    private void CommitAssistantBuffer()
    {
        if (_assistantBuffer.Length > 0)
        {
            _entries.Add(new HistoryEntry(HistoryEntryRole.Assistant, _assistantBuffer.ToString()));
            _ = _assistantBuffer.Clear();
        }
    }
}
