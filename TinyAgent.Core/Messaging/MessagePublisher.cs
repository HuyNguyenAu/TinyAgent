namespace TinyAgent.Core.Messaging;

public interface IMessage { }

public interface IPublisher
{
    void Publish(IMessage message);
    void Register(IConsumer consumer);
}

public interface IConsumer
{
    void OnMessage(IMessage message);
}

internal sealed class MessagePublisher : IPublisher
{
    private readonly List<IConsumer> _consumers = [];

    public void Publish(IMessage message)
    {
        IConsumer[] subscribers;

        lock (_consumers)
        {
            subscribers = [.. _consumers];
        }

        foreach (IConsumer subscriber in subscribers)
        {
            subscriber.OnMessage(message);
        }
    }

    public void Register(IConsumer consumer)
    {
        lock (_consumers)
        {
            _consumers.Add(consumer);
        }
    }
}
