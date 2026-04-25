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
    public async Task HandleAsync_When_IdleState_Should_Return_InputReceivedMessage()
    {
        // Arrange.
        string expectedInput = _fixture.Create<string>();

        Mock<IInputService> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.GetUserInputAsync(It.IsAny<CancellationToken>())).ReturnsAsync(expectedInput);

        Mock<IOpenAIProvider> openAIProviderMock = new();
        Mock<ISkillService> skillServiceMock = new();
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<Handler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillServiceMock.Object, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Idle, new EmptyMessage(), cancellationToken).ToArrayAsync(cancellationToken);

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
    public async Task HandleAsync_When_ParseInputState_IsCommand_Should_Return_CommandMessage()
    {
        // Arrange.
        string expectedCommand = Command.New;
        InputMessage inputReceivedMessage = new(Content: $"/{_fixture.Create<string>()}");

        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<IInputService> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.TryParseCommand(It.IsAny<string>(), out expectedCommand)).Returns(true);

        Mock<ISkillService> skillServiceMock = new();
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<Handler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillServiceMock.Object, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.ParseInput, inputReceivedMessage, cancellationToken).ToArrayAsync(cancellationToken);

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
    public async Task HandleAsync_When_ParseInputState_NotCommand_Should_Return_PromptReceivedMessage()
    {
        // Arrange.
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<IInputService> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.TryParseCommand(It.IsAny<string>(), out It.Ref<string>.IsAny)).Returns(false);

        Mock<ISkillService> skillServiceMock = new();
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<Handler>> loggerMock = new();

        InputMessage inputReceivedMessage = new(Content: _fixture.Create<string>());
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillServiceMock.Object, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.ParseInput, inputReceivedMessage, cancellationToken).ToArrayAsync(cancellationToken);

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
    public async Task HandleAsync_When_ParseInputState_NotInputReceivedMessage_Should_Throw_ArgumentException()
    {
        // Arrange.
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<IInputService> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.TryParseCommand(It.IsAny<string>(), out It.Ref<string>.IsAny)).Returns(true);

        Mock<ISkillService> skillServiceMock = new();
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<Handler>> loggerMock = new();

        EmptyMessage emptyMessage = new();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillServiceMock.Object, messagePublisherMock.Object, loggerMock.Object);

        // Act & Assert.
        await Assert.ThrowsAsync<ArgumentException>(async () => await handler.HandleAsync(State.ParseInput, emptyMessage, cancellationToken).ToArrayAsync(cancellationToken));

        inputProviderMock.Verify(provider => provider.TryParseCommand(It.IsAny<string>(), out It.Ref<string>.IsAny), Times.Never);
        openAIProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.VerifyNoOtherCalls();
    }

    #endregion

    #region Generate State

    [Fact]
    public async Task HandleAsync_When_GenerateState_TextChunkReceivedMessage_Should_Return_Messages()
    {
        // Arrange.
        PromptMessage promptMessage = new(Content: _fixture.Create<string>());
        IMessage[] expectedMessages = [.. _fixture.CreateMany<TextChunkReceivedMessage>()];

        Mock<IInputService> inputProviderMock = new();

        Mock<IOpenAIProvider> openAIProviderMock = new();
        openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(expectedMessages.ToAsyncEnumerable());

        Mock<ISkillService> skillServiceMock = new();
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<Handler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillServiceMock.Object, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Generate, promptMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        Assert.Empty(messages);

        openAIProviderMock.Verify(provider => provider.StreamPromptAsync(promptMessage.Content, It.IsAny<CancellationToken>()), Times.Once);
        inputProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.Verify(message => message.Publish(It.IsAny<TextChunkReceivedMessage>()), Times.Exactly(expectedMessages.Length));
    }

    [Fact]
    public async Task HandleAsync_When_GenerateState_ToolCallReceivedMessage_Should_Return_ExtensionCallMessage()
    {
        // Arrange.
        IMessage[] expectedMessages = [_fixture.Create<ToolCallReceivedMessage>()];
        PromptMessage promptMessage = new(Content: _fixture.Create<string>());

        Mock<IInputService> inputProviderMock = new();

        Mock<IOpenAIProvider> openAIProviderMock = new();
        openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(expectedMessages.ToAsyncEnumerable());

        Mock<ISkillService> skillServiceMock = new();
        Mock<ILogger<Handler>> loggerMock = new();
        Mock<IPublisher> messagePublisherMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillServiceMock.Object, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Generate, promptMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        Assert.Single(messages);
        Assert.IsType<ExtensionCallMessage>(messages[0]);

        openAIProviderMock.Verify(provider => provider.StreamPromptAsync(promptMessage.Content, It.IsAny<CancellationToken>()), Times.Once);
        inputProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_When_GenerateState_LengthLimitReachedMessage_Should_Return_GenerationCompletedMessage()
    {
        // Arrange.
        IMessage[] expectedMessages = [_fixture.Create<LengthLimitReachedMessage>()];
        PromptMessage promptMessage = new(Content: _fixture.Create<string>());

        Mock<IInputService> inputProviderMock = new();

        Mock<IOpenAIProvider> openAIProviderMock = new();
        openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(expectedMessages.ToAsyncEnumerable());

        Mock<ISkillService> skillServiceMock = new();
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<Handler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillServiceMock.Object, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Generate, promptMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        Assert.Single(messages);
        Assert.IsType<GenerationCompletedMessage>(messages[0]);

        openAIProviderMock.Verify(provider => provider.StreamPromptAsync(promptMessage.Content, It.IsAny<CancellationToken>()), Times.Once);
        inputProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.Verify(message => message.Publish(It.IsAny<LengthLimitReachedMessage>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_When_GenerateState_FinalOutputMessageReceived_Should_Publish_And_Return_GenerationCompletedMessage()
    {
        // Arrange.
        IMessage[] expectedMessages = [_fixture.Create<FinalOutputMessageReceived>()];
        PromptMessage promptMessage = new(Content: _fixture.Create<string>());

        Mock<IInputService> inputProviderMock = new();

        Mock<IOpenAIProvider> openAIProviderMock = new();
        openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(expectedMessages.ToAsyncEnumerable());

        Mock<ISkillService> skillServiceMock = new();
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<Handler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillServiceMock.Object, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Generate, promptMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        Assert.Single(messages);
        Assert.IsType<GenerationCompletedMessage>(messages[0]);

        openAIProviderMock.Verify(provider => provider.StreamPromptAsync(promptMessage.Content, It.IsAny<CancellationToken>()), Times.Once);
        inputProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.Verify(message => message.Publish(It.IsAny<FinalOutputMessageReceived>()), Times.Once);

    }

    [Fact]
    public async Task HandleAsync_When_GenerateState_NotPromptReceivedMessage_Should_Throw_ArgumentException()
    {
        // Arrange.
        EmptyMessage emptyMessage = new();

        Mock<IInputService> inputProviderMock = new();
        Mock<IOpenAIProvider> openAIProviderMock = new();
        Mock<ISkillService> skillServiceMock = new();
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<Handler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillServiceMock.Object, messagePublisherMock.Object, loggerMock.Object);

        // Act & Assert.
        await Assert.ThrowsAsync<ArgumentException>(async () => await handler.HandleAsync(State.Generate, emptyMessage, cancellationToken).ToArrayAsync(cancellationToken));
        openAIProviderMock.VerifyNoOtherCalls();
        inputProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.VerifyNoOtherCalls();
    }

    #endregion

    #region InvokeExtension State

    [Fact]
    public async Task HandleAsync_When_InvokeExtensionState_SuccessfulProcess_Should_Return_ExtensionResultMessage()
    {
        // Arrange.
        string expectedResultContent = _fixture.Create<string>();
        ExtensionCallMessage extensionCallMessage = new(_fixture.Create<string>(), _fixture.Create<string>());

        Mock<IInputService> inputProviderMock = new();
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<ISkillService> skillServiceMock = new();
        skillServiceMock.Setup(service => service.ExecuteSkillAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResultContent);

        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<Handler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillServiceMock.Object, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.InvokeExtension, extensionCallMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        Assert.Single(messages);
        Assert.IsType<ExtensionResultMessage>(messages[0]);
        Assert.Equal(expectedResultContent, ((ExtensionResultMessage)messages[0]).Content);

        inputProviderMock.VerifyNoOtherCalls();
        openAIProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_When_InvokeExtensionState_FailedProcess_Should_Return_ExtensionErrorMessage()
    {
        // Arrange.
        string errorReason = _fixture.Create<string>();
        ExtensionCallMessage extensionCallMessage = new(_fixture.Create<string>(), _fixture.Create<string>());

        Mock<IInputService> inputProviderMock = new();
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<ISkillService> skillServiceMock = new();
        skillServiceMock.Setup(service => service.ExecuteSkillAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new SkillExecutionException(errorReason));

        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<Handler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillServiceMock.Object, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.InvokeExtension, extensionCallMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        Assert.Single(messages);
        Assert.IsType<ExtensionErrorMessage>(messages[0]);
        Assert.Equal($"Error executing skill: {errorReason}", ((ExtensionErrorMessage)messages[0]).Reason);

        inputProviderMock.VerifyNoOtherCalls();
        openAIProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.VerifyNoOtherCalls();
    }

    #endregion
}