using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class MessageBusTests
{
    private sealed class TestConsumer : IConsumer
    {
        public readonly List<IMessage> ReceivedMessages = [];

        public void OnMessage(IMessage message)
        {
            ReceivedMessages.Add(message);
        }
    }

    [Fact]
    public void Publish_When_Subscriber_Is_Registered_Should_InvokeSubscriberWithPublishedMessage()
    {
        // Arrange.
        IMessage message = new AssistantTextChunkMessage("hello");

        MessagePublisher publisher = new();

        TestConsumer consumer = new();
        publisher.Register(consumer);

        // Act.
        publisher.Publish(message);

        // Assert.
        _ = Assert.Single(consumer.ReceivedMessages);
        Assert.Same(message, consumer.ReceivedMessages[0]);
    }

    [Fact]
    public void Publish_When_Multiple_Consumers_Are_Registered_Should_InvokeAllSubscribedConsumers()
    {
        // Arrange.
        IMessage message = new TextLengthLimitReachedMessage("limit reached");

        TestConsumer firstConsumer = new();
        TestConsumer secondConsumer = new();

        MessagePublisher publisher = new();
        publisher.Register(firstConsumer);
        publisher.Register(secondConsumer);

        // Act.
        publisher.Publish(message);

        // Assert.
        _ = Assert.Single(firstConsumer.ReceivedMessages);
        Assert.Same(message, firstConsumer.ReceivedMessages[0]);

        _ = Assert.Single(secondConsumer.ReceivedMessages);
        Assert.Same(message, secondConsumer.ReceivedMessages[0]);
    }
}
