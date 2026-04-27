using System.Text;

namespace TinyAgent.Core;

public enum HistoryEntryRole
{
    System,
    Assistant,
    User,
    Developer,
    ToolCall,
    ToolResult,
    ToolError
}

public sealed record HistoryEntry(
    HistoryEntryRole Role,
    string Content,
    string? ToolName = null,
    string? ToolArguments = null
);

public interface IHistoryConsumer : IConsumer
{
    IReadOnlyList<HistoryEntry> GetHistory();
}

internal sealed class HistoryConsumer : IHistoryConsumer
{
    private readonly List<HistoryEntry> _entries = [];
    private readonly StringBuilder _assistantBuffer = new();
    private readonly Lock _sync = new();

    public IReadOnlyList<HistoryEntry> GetHistory()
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
                    CommitAssistantBufferIfNeeded();
                    _entries.Add(new HistoryEntry(
                        HistoryEntryRole.User,
                        promptMessage.Content
                    ));
                    break;
                case AssistantTextChunkMessage textChunkReceivedMessage:
                    _assistantBuffer.Append(textChunkReceivedMessage.Content);
                    break;
                case TextLengthLimitReachedMessage lengthLimitReachedMessage:
                    _assistantBuffer.Append(lengthLimitReachedMessage.Content);
                    CommitAssistantBufferIfNeeded();
                    break;
                case FinalAssistantOutputMessage finalOutputMessageReceived:
                    _assistantBuffer.Append(finalOutputMessageReceived.Content);
                    CommitAssistantBufferIfNeeded();
                    break;
                case OpenAIToolCallMessage toolCallReceivedMessage:
                    CommitAssistantBufferIfNeeded();
                    _entries.Add(new HistoryEntry(
                        HistoryEntryRole.ToolCall,
                        toolCallReceivedMessage.Arguments,
                        toolCallReceivedMessage.ToolName,
                        toolCallReceivedMessage.Arguments
                    ));
                    break;
                case ToolInvocationResultMessage toolResultMessage:
                    _entries.Add(new HistoryEntry(
                        HistoryEntryRole.ToolResult,
                        toolResultMessage.Content
                    ));
                    break;
                case ToolInvocationErrorMessage toolErrorMessage:
                    _entries.Add(new HistoryEntry(
                        HistoryEntryRole.ToolError,
                        toolErrorMessage.Reason
                    ));
                    break;
            }
        }
    }

    private void CommitAssistantBufferIfNeeded()
    {
        if (_assistantBuffer.Length == 0)
        {
            return;
        }

        _entries.Add(new HistoryEntry(
            HistoryEntryRole.Assistant,
            _assistantBuffer.ToString()
        ));

        _assistantBuffer.Clear();
    }
}
