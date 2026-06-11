namespace TinyAgent.Core.Messaging;

public interface IConsumer
{
    void OnMessage(IMessage message);
}
