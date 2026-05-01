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
                    AddHistoryEntry(HistoryEntryRole.User, promptMessage.Content);
                    break;
                case AssistantTextChunkMessage chunk:
                    AppendAssistantText(chunk.Content);
                    break;
                case TextLengthLimitReachedMessage length:
                    AppendAssistantTextAndCommit(length.Content);
                    break;
                case FinalAssistantOutputMessage final:
                    AppendAssistantTextAndCommit(final.Content);
                    break;
                case OpenAIToolCallMessage call:
                    CommitAssistantBuffer();
                    AddHistoryEntry(HistoryEntryRole.ToolCall, call.Arguments, call.ToolId, call.ToolName, call.Arguments);
                    break;
                case ToolInvocationResultMessage result:
                    AddHistoryEntry(HistoryEntryRole.ToolResult, result.Content, result.ToolId);
                    break;
                case ToolInvocationErrorMessage error:
                    AddHistoryEntry(HistoryEntryRole.ToolError, error.Reason, error.ToolId);
                    break;
            }
        }
    }

    private void AddHistoryEntry(HistoryEntryRole role, string content, string? toolId = null, string? toolName = null, string? toolArguments = null)
    {
        _entries.Add(new HistoryEntry(role, content, toolId, toolName, toolArguments));
    }

    private void AppendAssistantText(string content)
    {
        _ = _assistantBuffer.Append(content);
    }

    private void AppendAssistantTextAndCommit(string content)
    {
        AppendAssistantText(content);
        CommitAssistantBuffer();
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
