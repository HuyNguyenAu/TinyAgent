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

#endregion