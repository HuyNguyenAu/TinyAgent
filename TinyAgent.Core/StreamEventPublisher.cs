namespace TinyAgent.Core;

public interface IStreamEventPublisher
{
    void Publish(IMessage message);
    void Subscribe(IStreamEventSubscriber subscriber);
}

public interface IStreamEventSubscriber
{
    void OnStreamEvent(IMessage message);
}

internal sealed class StreamEventPublisher : IStreamEventPublisher
{
    private readonly List<IStreamEventSubscriber> _subscribers = [];

    public void Publish(IMessage message)
    {
        List<IStreamEventSubscriber> subscribers;

        lock (_subscribers)
        {
            subscribers = [.. _subscribers];
        }

        foreach (IStreamEventSubscriber subscriber in subscribers)
        {
            subscriber.OnStreamEvent(message);
        }
    }

    public void Subscribe(IStreamEventSubscriber subscriber)
    {
        lock (_subscribers)
        {
            _subscribers.Add(subscriber);
        }
    }
}

internal sealed class ConsoleStreamEventSubscriber : IStreamEventSubscriber
{
    public void OnStreamEvent(IMessage message)
    {
        if (message is TextChunkReceivedMessage textChunkReceivedMessage)
        {
            Console.Write(textChunkReceivedMessage.Content);
            return;
        }

        if (message is LengthLimitReachedMessage lengthLimitReachedMessage)
        {
            Console.WriteLine(lengthLimitReachedMessage.Content);
            return;
        }

        if (message is FinalOutputMessageReceived finalOutputMessageReceived)
        {
            Console.WriteLine(finalOutputMessageReceived.Content);
            return;
        }
    }
}
