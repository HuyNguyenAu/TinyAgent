namespace TinyAgent.Core.Messaging;

public interface IPublisher
{
    void Publish(IMessage message);
}

internal sealed class Publisher(IConsumer[] consumers) : IPublisher
{
    public void Publish(IMessage message)
    {
        foreach (IConsumer consumer in consumers)
        {
            consumer.OnMessage(message);
        }
    }
}
