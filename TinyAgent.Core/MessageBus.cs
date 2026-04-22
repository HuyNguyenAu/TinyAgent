using System.Text;

namespace TinyAgent.Core;

public interface IMessage;

#region Message Publisher

public interface IMessagePublisher
{
    void Publish(IMessage message);
    void Subscribe(IMessageSubscriber subscriber);
}

internal sealed class MessagePublisher : IMessagePublisher
{
    private readonly List<IMessageSubscriber> _subscribers = [];

    public void Publish(IMessage message)
    {
        List<IMessageSubscriber> subscribers;

        lock (_subscribers)
        {
            subscribers = [.. _subscribers];
        }

        foreach (IMessageSubscriber subscriber in subscribers)
        {
            subscriber.OnEvent(message);
        }
    }

    public void Subscribe(IMessageSubscriber subscriber)
    {
        lock (_subscribers)
        {
            _subscribers.Add(subscriber);
        }
    }
}

#endregion

#region Message Subscriber

public interface IMessageSubscriber
{
    void OnEvent(IMessage message);
}

internal sealed class ConsoleMessageSubscriber : IMessageSubscriber
{
    public void OnEvent(IMessage message)
    {
        switch (message)
        {
            case TextChunkReceivedMessage textChunkReceivedMessage:
                Console.Write(textChunkReceivedMessage.Content);
                break;
            case LengthLimitReachedMessage lengthLimitReachedMessage:
                Console.WriteLine(lengthLimitReachedMessage.Content);
                break;
            case FinalOutputMessageReceived finalOutputMessageReceived:
                Console.WriteLine(finalOutputMessageReceived.Content);
                break;
        }
    }
}

public enum ConversationRole
{
    User,
    Assistant,
    ToolRequest,
    ToolResult
}

public sealed record ConversationHistoryEntry(
    ConversationRole Role,
    string Content,
    string? ToolName = null,
    string? ToolArguments = null
);

public sealed class ConversationHistorySubscriber : IMessageSubscriber
{
    private readonly List<ConversationHistoryEntry> _entries = [];
    private readonly StringBuilder _assistantBuffer = new();
    private readonly Lock _sync = new();

    public IReadOnlyList<ConversationHistoryEntry> History
    {
        get
        {
            lock (_sync)
            {
                return [.. _entries];
            }
        }
    }

    public void OnEvent(IMessage message)
    {
        lock (_sync)
        {
            switch (message)
            {
                case PromptMessage promptMessage:
                    CommitAssistantBufferIfNeeded();
                    _entries.Add(new ConversationHistoryEntry(
                        ConversationRole.User,
                        promptMessage.Content
                    ));
                    break;
                case TextChunkReceivedMessage textChunkReceivedMessage:
                    _assistantBuffer.Append(textChunkReceivedMessage.Content);
                    break;
                case LengthLimitReachedMessage lengthLimitReachedMessage:
                    _assistantBuffer.Append(lengthLimitReachedMessage.Content);
                    CommitAssistantBufferIfNeeded();
                    break;
                case FinalOutputMessageReceived finalOutputMessageReceived:
                    _assistantBuffer.Append(finalOutputMessageReceived.Content);
                    CommitAssistantBufferIfNeeded();
                    break;
                case ToolCallReceivedMessage toolCallReceivedMessage:
                    CommitAssistantBufferIfNeeded();
                    _entries.Add(new ConversationHistoryEntry(
                        ConversationRole.ToolRequest,
                        toolCallReceivedMessage.Arguments,
                        toolCallReceivedMessage.ToolName,
                        toolCallReceivedMessage.Arguments
                    ));
                    break;
                case ToolResultMessage toolResultMessage:
                    _entries.Add(new ConversationHistoryEntry(
                        ConversationRole.ToolResult,
                        toolResultMessage.Content
                    ));
                    break;
                case ToolErrorMessage toolErrorMessage:
                    _entries.Add(new ConversationHistoryEntry(
                        ConversationRole.ToolResult,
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

        _entries.Add(new ConversationHistoryEntry(
            ConversationRole.Assistant,
            _assistantBuffer.ToString()
        ));

        _assistantBuffer.Clear();
    }
}

#endregion