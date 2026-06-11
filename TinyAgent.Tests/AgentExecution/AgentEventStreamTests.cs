namespace TinyAgent.Tests.AgentExecution;

public class AgentEventStreamTests
{
    private sealed class TestConsumer : IConsumer
    {
        public readonly List<object> ReceivedMessages = [];

        public void OnMessage(IMessage message)
        {
            ReceivedMessages.Add(message);
        }
    }

    [Fact]
    public void Publish_When_Subscriber_Is_Registered_Should_InvokeSubscriberWithPublishedMessage()
    {
        // Arrange.
        IMessage message = new OpenAITextYielded("hello");
        TestConsumer consumer = new();
        Publisher stream = new([consumer]);

        // Act.
        stream.Publish(message);

        // Assert.
        Assert.Single(consumer.ReceivedMessages);
        Assert.Same(message, consumer.ReceivedMessages[0]);
    }

    [Fact]
    public void Publish_When_Multiple_Consumers_Are_Registered_Should_InvokeAllSubscribedConsumers()
    {
        // Arrange.
        IMessage message = new GenerationCompleted("limit reached");
        TestConsumer firstConsumer = new();
        TestConsumer secondConsumer = new();
        Publisher stream = new([firstConsumer, secondConsumer]);


        // Act.
        stream.Publish(message);

        // Assert.
        Assert.Single(firstConsumer.ReceivedMessages);
        Assert.Same(message, firstConsumer.ReceivedMessages[0]);

        Assert.Single(secondConsumer.ReceivedMessages);
        Assert.Same(message, secondConsumer.ReceivedMessages[0]);
    }
}

