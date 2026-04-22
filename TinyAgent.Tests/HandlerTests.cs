using AutoFixture;
using Moq;
using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class HandlerTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public async Task Handler_HandleAsync_IdleState_Should_Return_InputReceivedMessage()
    {
        // Arrange.
        string expectedInput = _fixture.Create<string>();

        Mock<IInputProvider> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.GetUserInputAsync(It.IsAny<CancellationToken>())).ReturnsAsync(expectedInput);

        Mock<IOpenAIProvider> openAIProviderMock = new();
        Mock<IStreamEventPublisher> streamEventPublisherMock = new();
        Mock<ILogger> loggerMock = new();

        CancellationTokenSource cancellationTokenSource = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, streamEventPublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Idle, new EmptyMessage(), cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        Assert.Single(messages);

        IMessage message = messages[0];

        Assert.IsType<InputMessage>(message);
        Assert.Equal(expectedInput, ((InputMessage)message).Content);
    }

    [Fact]
    public async Task Handler_HandleAsync_ParseInputState_IsCommand_Should_Return_CommandMessage()
    {
        // Arrange.
        Mock<IOpenAIProvider> openAIProviderMock = new();

        var expectedCommand = Command.New;
        Mock<IInputProvider> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.TryParseCommand(It.IsAny<string>(), out expectedCommand)).Returns(true);

        Mock<IStreamEventPublisher> streamEventPublisherMock = new();
        Mock<ILogger> loggerMock = new();

        InputMessage inputReceivedMessage = new(Content: $"/{_fixture.Create<string>()}");
        CancellationTokenSource cancellationTokenSource = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, streamEventPublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.ParseInput, inputReceivedMessage, cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        Assert.Single(messages);

        IMessage message = messages[0];

        Assert.IsType<CommandMessage>(message);
        CommandMessage commandMessage = (CommandMessage)message;

        Assert.Equal(expectedCommand.ToString(), commandMessage.Name);
        Assert.Equal(string.Empty, commandMessage.Arguments);
    }

    [Fact]
    public async Task Handler_HandleAsync_ParseInputState_NotCommand_Should_Return_PromptReceivedMessage()
    {
        // Arrange.
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<IInputProvider> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.TryParseCommand(It.IsAny<string>(), out It.Ref<Command>.IsAny)).Returns(false);

        Mock<IStreamEventPublisher> streamEventPublisherMock = new();
        Mock<ILogger> loggerMock = new();

        InputMessage inputReceivedMessage = new(Content: _fixture.Create<string>());
        CancellationTokenSource cancellationTokenSource = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, streamEventPublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.ParseInput, inputReceivedMessage, cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        Assert.Single(messages);

        IMessage message = messages[0];

        Assert.IsType<PromptMessage>(message);
        Assert.Equal(inputReceivedMessage.Content, ((PromptMessage)message).Content);
    }

    [Fact]
    public async Task Handler_HandleAsync_ParseInputState_NotInputReceivedMessage_Should_Throw_ArgumentException()
    {
        // Arrange.
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<IInputProvider> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.TryParseCommand(It.IsAny<string>(), out It.Ref<Command>.IsAny)).Returns(true);

        Mock<IStreamEventPublisher> streamEventPublisherMock = new();
        Mock<ILogger> loggerMock = new();

        EmptyMessage emptyMessage = new();
        CancellationTokenSource cancellationTokenSource = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, streamEventPublisherMock.Object, loggerMock.Object);

        // Act & Assert.
        await Assert.ThrowsAsync<ArgumentException>(async () => await handler.HandleAsync(State.ParseInput, emptyMessage, cancellationTokenSource.Token).ToArrayAsync());
    }

    [Fact]
    public async Task Handler_HandleAsync_GenerateState_TextChunkReceivedMessage_Should_Return_Messages()
    {
        // Arrange.
        IMessage[] expectedMessages = [.. _fixture.CreateMany<TextChunkReceivedMessage>()];
        Mock<IOpenAIProvider> openAIProviderMock = new();
        openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(expectedMessages.ToAsyncEnumerable());

        Mock<IInputProvider> inputProviderMock = new();
        Mock<IStreamEventPublisher> streamEventPublisherMock = new();
        Mock<ILogger> loggerMock = new();

        PromptMessage promptMessage = new(Content: _fixture.Create<string>());
        CancellationTokenSource cancellationTokenSource = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, streamEventPublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Generate, promptMessage, cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        Assert.Empty(messages);
        
        streamEventPublisherMock.Verify(publisher => publisher.Publish(It.IsAny<TextChunkReceivedMessage>()), Times.Exactly(expectedMessages.Length));
    }

    [Fact]
    public async Task Handler_HandleAsync_GenerateState_ToolCallReceivedMessage_Should_Return_ExtensionCallMessage()
    {
        // Arrange.
        IMessage[] expectedMessages = [_fixture.Create<ToolCallReceivedMessage>()];
        Mock<IOpenAIProvider> openAIProviderMock = new();
        openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(expectedMessages.ToAsyncEnumerable());

        Mock<IInputProvider> inputProviderMock = new();
        Mock<IStreamEventPublisher> streamEventPublisherMock = new();
        Mock<ILogger> loggerMock = new();

        PromptMessage promptMessage = new(Content: _fixture.Create<string>());
        CancellationTokenSource cancellationTokenSource = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, streamEventPublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Generate, promptMessage, cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        Assert.Equal(expectedMessages.Length, messages.Length);

        Assert.IsType<ToolCallMessage>(messages[0]);

        ToolCallMessage toolCallMessage = (ToolCallMessage)messages[0];

        Assert.Equal(toolCallMessage.ToolName, toolCallMessage.ToolName);
        Assert.Equal(toolCallMessage.Arguments, toolCallMessage.Arguments);
    }

    [Fact]
    public async Task Handler_HandleAsync_GenerateState_LengthLimitReachedMessage_Should_Return_GenerationCompletedMessage()
    {
        // Arrange.
        IMessage[] expectedMessages = [_fixture.Create<LengthLimitReachedMessage>()];
        Mock<IOpenAIProvider> openAIProviderMock = new();
        openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(expectedMessages.ToAsyncEnumerable());

        Mock<IInputProvider> inputProviderMock = new();
        Mock<IStreamEventPublisher> streamEventPublisherMock = new();
        Mock<ILogger> loggerMock = new();

        PromptMessage promptMessage = new(Content: _fixture.Create<string>());
        CancellationTokenSource cancellationTokenSource = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, streamEventPublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Generate, promptMessage, cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        Assert.Single(messages);
        Assert.IsType<GenerationCompletedMessage>(messages[0]);

        streamEventPublisherMock.Verify(publisher => publisher.Publish(expectedMessages[0]), Times.Once);
    }

    [Fact]
    public async Task Handler_HandleAsync_GenerateState_FinalOutputMessageReceived_Should_Publish_And_Return_GenerationCompletedMessage()
    {
        // Arrange.
        IMessage[] expectedMessages = [_fixture.Create<FinalOutputMessageReceived>()];
        Mock<IOpenAIProvider> openAIProviderMock = new();
        openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(expectedMessages.ToAsyncEnumerable());

        Mock<IInputProvider> inputProviderMock = new();
        Mock<IStreamEventPublisher> streamEventPublisherMock = new();
        Mock<ILogger> loggerMock = new();

        PromptMessage promptMessage = new(Content: _fixture.Create<string>());
        CancellationTokenSource cancellationTokenSource = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, streamEventPublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Generate, promptMessage, cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        Assert.Single(messages);
        Assert.IsType<GenerationCompletedMessage>(messages[0]);

        streamEventPublisherMock.Verify(publisher => publisher.Publish(expectedMessages[0]), Times.Once);
    }

    [Fact]
    public async Task Handler_HandleAsync_GenerateState_NotPromptReceivedMessage_Should_Throw_ArgumentException()
    {
        // Arrange.
        Mock<IOpenAIProvider> openAIProviderMock = new();
        Mock<IInputProvider> inputProviderMock = new();
        Mock<IStreamEventPublisher> streamEventPublisherMock = new();
        Mock<ILogger> loggerMock = new();

        EmptyMessage emptyMessage = new();
        CancellationTokenSource cancellationTokenSource = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, streamEventPublisherMock.Object, loggerMock.Object);

        // Act & Assert.
        await Assert.ThrowsAsync<ArgumentException>(async () => await handler.HandleAsync(State.Generate, emptyMessage, cancellationTokenSource.Token).ToArrayAsync());
    }

    //    [Fact]
    //    public async Task Handler_HandleAsync_CleanUp_Should_Return_ResetRequestedMessage()
    //    {
    //        // Arrange.
    //        Mock<IOpenAIProvider> openAIProviderMock = new();
    //        Mock<IInputProvider> inputProviderMock = new();
    //        Mock<ILogger> loggerMock = new();

    //        OperationSucceededMessage operationSucceededMessage = new();
    //        CancellationTokenSource cancellationTokenSource = new();
    //        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, loggerMock.Object);

    //        // Act.
    //        IMessage[] messages = await handler.HandleAsync(State.CleanUp, operationSucceededMessage, cancellationTokenSource.Token).ToArrayAsync();

    //        // Assert.
    //        Assert.Single(messages);
    //        Assert.IsType<ResetRequestedMessage>(messages[0]);
    //    }

    //    [Fact]
    //    public async Task Handler_HandleAsync_CleanUp_NotOperationSucceededMessage_Should_Throw_ArgumentException()
    //    {
    //        // Arrange.
    //        Mock<IOpenAIProvider> openAIProviderMock = new();
    //        Mock<IInputProvider> inputProviderMock = new();
    //        Mock<ILogger> loggerMock = new();

    //        EmptyMessage emptyMessage = new();
    //        CancellationTokenSource cancellationTokenSource = new();
    //        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, loggerMock.Object);

    //        // Act & Assert.
    //        await Assert.ThrowsAsync<ArgumentException>(async () => await handler.HandleAsync(State.CleanUp, emptyMessage, cancellationTokenSource.Token).ToArrayAsync());
    //    }

    //    [Fact]
    //    public async Task Handler_HandleAsync_CleanUp_NotAbortRequestedMessage_Should_Throw_ArgumentException()
    //    {
    //        // Arrange.
    //        Mock<IOpenAIProvider> openAIProviderMock = new();
    //        Mock<IInputProvider> inputProviderMock = new();
    //        Mock<ILogger> loggerMock = new();

    //        EmptyMessage emptyMessage = new();
    //        CancellationTokenSource cancellationTokenSource = new();
    //        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, loggerMock.Object);

    //        // Act & Assert.
    //        await Assert.ThrowsAsync<ArgumentException>(async () => await handler.HandleAsync(State.CleanUp, emptyMessage, cancellationTokenSource.Token).ToArrayAsync());
    //    }
}
