using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class MessageBusTests
{
    private sealed class TestSubscriber : IMessageSubscriber
    {
        public readonly List<IMessage> ReceivedMessages = [];

        public void OnEvent(IMessage message)
        {
            ReceivedMessages.Add(message);
        }
    }

    [Fact]
    public void MessagePublisher_Publish_Should_InvokeSubscriberWithPublishedMessage()
    {
        // Arrange.
        IMessage message = new TextChunkReceivedMessage("hello");

        MessagePublisher publisher = new();

        TestSubscriber subscriber = new();
        publisher.Subscribe(subscriber);

        // Act.
        publisher.Publish(message);

        // Assert.
        Assert.Single(subscriber.ReceivedMessages);
        Assert.Same(message, subscriber.ReceivedMessages[0]);
    }

    [Fact]
    public void MessagePublisher_Publish_Should_InvokeAllSubscribedSubscribers()
    {
        // Arrange.
        IMessage message = new LengthLimitReachedMessage("limit reached");
        
        TestSubscriber firstSubscriber = new();
        TestSubscriber secondSubscriber = new();

        MessagePublisher publisher = new();
        publisher.Subscribe(firstSubscriber);
        publisher.Subscribe(secondSubscriber);

        // Act.
        publisher.Publish(message);

        // Assert.
        Assert.Single(firstSubscriber.ReceivedMessages);
        Assert.Same(message, firstSubscriber.ReceivedMessages[0]);

        Assert.Single(secondSubscriber.ReceivedMessages);
        Assert.Same(message, secondSubscriber.ReceivedMessages[0]);
    }
}
