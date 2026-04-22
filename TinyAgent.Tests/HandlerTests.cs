using AutoFixture;
using Microsoft.Extensions.Logging;
using Moq;
using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class HandlerTests
{
    private readonly Fixture _fixture = new();

    #region Idle State

    [Fact]
    public async Task HandleAsync_IdleState_Should_Return_InputReceivedMessage()
    {
        // Arrange.
        string expectedInput = _fixture.Create<string>();

        Mock<IInputProvider> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.GetUserInputAsync(It.IsAny<CancellationToken>())).ReturnsAsync(expectedInput);

        Mock<IOpenAIProvider> openAIProviderMock = new();
        Mock<ILogger<Handler>> loggerMock = new();
        Mock<IMessagePublisher> messagePublisherMock = new();

        CancellationTokenSource cancellationTokenSource = new();
        HistorySubscriber historySubscriber = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, messagePublisherMock.Object, historySubscriber, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Idle, new EmptyMessage(), cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        Assert.Single(messages);
        Assert.IsType<InputMessage>(messages[0]);
        Assert.Equal(expectedInput, ((InputMessage)messages[0]).Content);

        inputProviderMock.Verify(provider => provider.GetUserInputAsync(It.IsAny<CancellationToken>()), Times.Once);
        openAIProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.VerifyNoOtherCalls();
    }

    #endregion

    #region ParseInput State

    [Fact]
    public async Task HandleAsync_ParseInputState_IsCommand_Should_Return_CommandMessage()
    {
        // Arrange.
        string expectedCommand = Command.New;
        InputMessage inputReceivedMessage = new(Content: $"/{_fixture.Create<string>()}");

        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<IInputProvider> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.TryParseCommand(It.IsAny<string>(), out expectedCommand)).Returns(true);

        Mock<ILogger<Handler>> loggerMock = new();
        Mock<IMessagePublisher> messagePublisherMock = new();

        CancellationTokenSource cancellationTokenSource = new();
        HistorySubscriber historySubscriber = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, messagePublisherMock.Object, historySubscriber, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.ParseInput, inputReceivedMessage, cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        Assert.Single(messages);

        IMessage message = messages[0];

        Assert.IsType<CommandMessage>(message);
        CommandMessage commandMessage = (CommandMessage)message;

        Assert.Equal(expectedCommand, commandMessage.Name);
        Assert.Equal(string.Empty, commandMessage.Arguments);

        inputProviderMock.Verify(provider => provider.TryParseCommand(It.IsAny<string>(), out expectedCommand), Times.Once);
        openAIProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_ParseInputState_NotCommand_Should_Return_PromptReceivedMessage()
    {
        // Arrange.
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<IInputProvider> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.TryParseCommand(It.IsAny<string>(), out It.Ref<string>.IsAny)).Returns(false);

        Mock<ILogger<Handler>> loggerMock = new();
        Mock<IMessagePublisher> messagePublisherMock = new();

        InputMessage inputReceivedMessage = new(Content: _fixture.Create<string>());
        CancellationTokenSource cancellationTokenSource = new();
        HistorySubscriber historySubscriber = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, messagePublisherMock.Object, historySubscriber, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.ParseInput, inputReceivedMessage, cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        Assert.Single(messages);
        Assert.IsType<PromptMessage>(messages[0]);
        Assert.Equal(inputReceivedMessage.Content, ((PromptMessage)messages[0]).Content);

        inputProviderMock.Verify(provider => provider.TryParseCommand(It.IsAny<string>(), out It.Ref<string>.IsAny), Times.Once);
        openAIProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.Verify(message => message.Publish(It.Is<PromptMessage>(m => m.Content == inputReceivedMessage.Content)), Times.Once);
        messagePublisherMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_ParseInputState_NotInputReceivedMessage_Should_Throw_ArgumentException()
    {
        // Arrange.
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<IInputProvider> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.TryParseCommand(It.IsAny<string>(), out It.Ref<string>.IsAny)).Returns(true);

        Mock<ILogger<Handler>> loggerMock = new();
        Mock<IMessagePublisher> messagePublisherMock = new();

        EmptyMessage emptyMessage = new();
        CancellationTokenSource cancellationTokenSource = new();
        HistorySubscriber historySubscriber = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, messagePublisherMock.Object, historySubscriber, loggerMock.Object);

        // Act & Assert.
        await Assert.ThrowsAsync<ArgumentException>(async () => await handler.HandleAsync(State.ParseInput, emptyMessage, cancellationTokenSource.Token).ToArrayAsync());

        inputProviderMock.Verify(provider => provider.TryParseCommand(It.IsAny<string>(), out It.Ref<string>.IsAny), Times.Never);
        openAIProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.VerifyNoOtherCalls();
    }

    #endregion

    #region Generate State

    [Fact]
    public async Task HandleAsync_GenerateState_TextChunkReceivedMessage_Should_Return_Messages()
    {
        // Arrange.
        IMessage[] expectedMessages = [.. _fixture.CreateMany<TextChunkReceivedMessage>()];
        PromptMessage promptMessage = new(Content: _fixture.Create<string>());

        Mock<IOpenAIProvider> openAIProviderMock = new();
        openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<HistoryEntry>>(), It.IsAny<CancellationToken>()))
            .Returns(expectedMessages.ToAsyncEnumerable());

        Mock<IInputProvider> inputProviderMock = new();
        Mock<ILogger<Handler>> loggerMock = new();
        Mock<IMessagePublisher> messagePublisherMock = new();

        CancellationTokenSource cancellationTokenSource = new();
        HistorySubscriber historySubscriber = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, messagePublisherMock.Object, historySubscriber, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Generate, promptMessage, cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        Assert.Empty(messages);

        openAIProviderMock.Verify(provider => provider.StreamPromptAsync(promptMessage.Content, It.IsAny<IReadOnlyList<HistoryEntry>>(), cancellationTokenSource.Token), Times.Once);
        inputProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.Verify(message => message.Publish(It.IsAny<TextChunkReceivedMessage>()), Times.Exactly(expectedMessages.Length));
    }

    [Fact]
    public async Task HandleAsync_GenerateState_ToolCallReceivedMessage_Should_Return_ExtensionCallMessage()
    {
        // Arrange.
        IMessage[] expectedMessages = [_fixture.Create<ToolCallReceivedMessage>()];
        PromptMessage promptMessage = new(Content: _fixture.Create<string>());

        Mock<IOpenAIProvider> openAIProviderMock = new();
        openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<HistoryEntry>>(), It.IsAny<CancellationToken>()))
            .Returns(expectedMessages.ToAsyncEnumerable());

        Mock<IInputProvider> inputProviderMock = new();
        Mock<ILogger<Handler>> loggerMock = new();
        Mock<IMessagePublisher> messagePublisherMock = new();

        CancellationTokenSource cancellationTokenSource = new();
        HistorySubscriber historySubscriber = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, messagePublisherMock.Object, historySubscriber, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Generate, promptMessage, cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        Assert.Single(messages);
        Assert.IsType<ToolCallMessage>(messages[0]);

        openAIProviderMock.Verify(provider => provider.StreamPromptAsync(promptMessage.Content, It.IsAny<IReadOnlyList<HistoryEntry>>(), cancellationTokenSource.Token), Times.Once);
        inputProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_GenerateState_LengthLimitReachedMessage_Should_Return_GenerationCompletedMessage()
    {
        // Arrange.
        IMessage[] expectedMessages = [_fixture.Create<LengthLimitReachedMessage>()];
        PromptMessage promptMessage = new(Content: _fixture.Create<string>());

        Mock<IOpenAIProvider> openAIProviderMock = new();
        openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<HistoryEntry>>(), It.IsAny<CancellationToken>()))
            .Returns(expectedMessages.ToAsyncEnumerable());

        Mock<IInputProvider> inputProviderMock = new();
        Mock<ILogger<Handler>> loggerMock = new();
        Mock<IMessagePublisher> messagePublisherMock = new();

        CancellationTokenSource cancellationTokenSource = new();
        HistorySubscriber historySubscriber = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, messagePublisherMock.Object, historySubscriber, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Generate, promptMessage, cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        Assert.Single(messages);
        Assert.IsType<GenerationCompletedMessage>(messages[0]);

        openAIProviderMock.Verify(provider => provider.StreamPromptAsync(promptMessage.Content, It.IsAny<IReadOnlyList<HistoryEntry>>(), cancellationTokenSource.Token), Times.Once);
        inputProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.Verify(message => message.Publish(It.IsAny<LengthLimitReachedMessage>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_GenerateState_FinalOutputMessageReceived_Should_Publish_And_Return_GenerationCompletedMessage()
    {
        // Arrange.
        IMessage[] expectedMessages = [_fixture.Create<FinalOutputMessageReceived>()];
        PromptMessage promptMessage = new(Content: _fixture.Create<string>());

        Mock<IOpenAIProvider> openAIProviderMock = new();
        openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<HistoryEntry>>(), It.IsAny<CancellationToken>()))
            .Returns(expectedMessages.ToAsyncEnumerable());

        Mock<IInputProvider> inputProviderMock = new();
        Mock<ILogger<Handler>> loggerMock = new();
        Mock<IMessagePublisher> messagePublisherMock = new();

        CancellationTokenSource cancellationTokenSource = new();
        HistorySubscriber historySubscriber = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, messagePublisherMock.Object, historySubscriber, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Generate, promptMessage, cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        Assert.Single(messages);
        Assert.IsType<GenerationCompletedMessage>(messages[0]);

        openAIProviderMock.Verify(provider => provider.StreamPromptAsync(promptMessage.Content, It.IsAny<IReadOnlyList<HistoryEntry>>(), cancellationTokenSource.Token), Times.Once);
        inputProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.Verify(message => message.Publish(It.IsAny<FinalOutputMessageReceived>()), Times.Once);

    }

    [Fact]
    public async Task HandleAsync_GenerateState_NotPromptReceivedMessage_Should_Throw_ArgumentException()
    {
        // Arrange.
        EmptyMessage emptyMessage = new();

        Mock<IOpenAIProvider> openAIProviderMock = new();
        Mock<IInputProvider> inputProviderMock = new();
        Mock<ILogger<Handler>> loggerMock = new();
        Mock<IMessagePublisher> messagePublisherMock = new();

        CancellationTokenSource cancellationTokenSource = new();
        HistorySubscriber historySubscriber = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, messagePublisherMock.Object, historySubscriber, loggerMock.Object);

        // Act & Assert.
        await Assert.ThrowsAsync<ArgumentException>(async () => await handler.HandleAsync(State.Generate, emptyMessage, cancellationTokenSource.Token).ToArrayAsync());
        openAIProviderMock.VerifyNoOtherCalls();
        inputProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.VerifyNoOtherCalls();
    }

    #endregion
}