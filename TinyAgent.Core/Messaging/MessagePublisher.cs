namespace TinyAgent.Core;

public interface IMessage;

#region Publishers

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
        List<IConsumer> subscribers;

        lock (_consumers)
        {
            subscribers = [.. _consumers];
        }

        subscribers.ForEach(subscriber => subscriber.OnMessage(message));
    }

    public void Register(IConsumer consumer)
    {
        lock (_consumers)
        {
            _consumers.Add(consumer);
        }
    }
}

#endregion
