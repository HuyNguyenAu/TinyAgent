using AutoFixture;
using Microsoft.Extensions.Logging;
using Moq;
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
        _ = inputProviderMock.Setup(provider => provider.GetUserInputAsync(It.IsAny<CancellationToken>())).ReturnsAsync(expectedInput);

        Mock<IOpenAIProvider> openAIProviderMock = new();
        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Idle, new InitialMessage(), cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        _ = Assert.Single(messages);
        _ = Assert.IsType<UserInputMessage>(messages[0]);
        Assert.Equal(expectedInput, ((UserInputMessage)messages[0]).Content);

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
        UserInputMessage inputReceivedMessage = new(Content: $"/{_fixture.Create<string>()}");

        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<IInputService> inputProviderMock = new();
        _ = inputProviderMock.Setup(provider => provider.TryParseCommand(It.IsAny<string>(), out expectedCommand)).Returns(true);

        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.ParseInput, inputReceivedMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        _ = Assert.Single(messages);

        IMessage message = messages[0];

        _ = Assert.IsType<CommandRequestMessage>(message);
        CommandRequestMessage commandMessage = (CommandRequestMessage)message;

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
        _ = inputProviderMock.Setup(provider => provider.TryParseCommand(It.IsAny<string>(), out It.Ref<string>.IsAny)).Returns(false);

        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        UserInputMessage inputReceivedMessage = new(Content: _fixture.Create<string>());
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.ParseInput, inputReceivedMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        _ = Assert.Single(messages);
        _ = Assert.IsType<PromptRequestMessage>(messages[0]);
        Assert.Equal(inputReceivedMessage.Content, ((PromptRequestMessage)messages[0]).Content);

        inputProviderMock.Verify(provider => provider.TryParseCommand(It.IsAny<string>(), out It.Ref<string>.IsAny), Times.Once);
        openAIProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.Verify(message => message.Publish(It.Is<PromptRequestMessage>(m => m.Content == inputReceivedMessage.Content)), Times.Once);
        messagePublisherMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_When_ParseInputState_NotInputReceivedMessage_Should_Throw_ArgumentException()
    {
        // Arrange.
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<IInputService> inputProviderMock = new();
        _ = inputProviderMock.Setup(provider => provider.TryParseCommand(It.IsAny<string>(), out It.Ref<string>.IsAny)).Returns(true);

        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        InitialMessage emptyMessage = new();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        // Act & Assert.
        _ = await Assert.ThrowsAsync<ArgumentException>(async () => await handler.HandleAsync(State.ParseInput, emptyMessage, cancellationToken).ToArrayAsync(cancellationToken));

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
        PromptRequestMessage promptMessage = new(Content: _fixture.Create<string>());
        IMessage[] expectedMessages = [.. _fixture.CreateMany<AssistantTextChunkMessage>()];

        Mock<IInputService> inputProviderMock = new();

        Mock<IOpenAIProvider> openAIProviderMock = new();
        _ = openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(expectedMessages.ToAsyncEnumerable());

        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Generate, promptMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        Assert.Empty(messages);

        openAIProviderMock.Verify(provider => provider.StreamPromptAsync(promptMessage.Content, It.IsAny<CancellationToken>()), Times.Once);
        inputProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.Verify(message => message.Publish(It.IsAny<AssistantTextChunkMessage>()), Times.Exactly(expectedMessages.Length));
    }

    [Fact]
    public async Task HandleAsync_When_GenerateState_OpenAIToolCallMessage_Should_Return_ToolInvocationMessage()
    {
        // Arrange.
        IMessage[] expectedMessages = [_fixture.Create<OpenAIToolCallMessage>()];
        PromptRequestMessage promptMessage = new(Content: _fixture.Create<string>());

        Mock<IInputService> inputProviderMock = new();

        Mock<IOpenAIProvider> openAIProviderMock = new();
        _ = openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(expectedMessages.ToAsyncEnumerable());

        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        Mock<ILogger<StateHandler>> loggerMock = new();
        Mock<IPublisher> messagePublisherMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Generate, promptMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        _ = Assert.Single(messages);
        _ = Assert.IsType<ToolInvocationMessage>(messages[0]);

        openAIProviderMock.Verify(provider => provider.StreamPromptAsync(promptMessage.Content, It.IsAny<CancellationToken>()), Times.Once);
        inputProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_When_GenerateState_LengthLimitReachedMessage_Should_Return_GenerationCompletedMessage()
    {
        // Arrange.
        IMessage[] expectedMessages = [_fixture.Create<TextLengthLimitReachedMessage>()];
        PromptRequestMessage promptMessage = new(Content: _fixture.Create<string>());

        Mock<IInputService> inputProviderMock = new();

        Mock<IOpenAIProvider> openAIProviderMock = new();
        _ = openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(expectedMessages.ToAsyncEnumerable());

        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Generate, promptMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        _ = Assert.Single(messages);
        _ = Assert.IsType<GenerationCompletedMessage>(messages[0]);

        openAIProviderMock.Verify(provider => provider.StreamPromptAsync(promptMessage.Content, It.IsAny<CancellationToken>()), Times.Once);
        inputProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.Verify(message => message.Publish(It.IsAny<TextLengthLimitReachedMessage>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_When_GenerateState_FinalOutputMessageReceived_Should_Publish_And_Return_GenerationCompletedMessage()
    {
        // Arrange.
        IMessage[] expectedMessages = [_fixture.Create<FinalAssistantOutputMessage>()];
        PromptRequestMessage promptMessage = new(Content: _fixture.Create<string>());

        Mock<IInputService> inputProviderMock = new();

        Mock<IOpenAIProvider> openAIProviderMock = new();
        _ = openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(expectedMessages.ToAsyncEnumerable());

        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.Generate, promptMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        _ = Assert.Single(messages);
        _ = Assert.IsType<GenerationCompletedMessage>(messages[0]);

        openAIProviderMock.Verify(provider => provider.StreamPromptAsync(promptMessage.Content, It.IsAny<CancellationToken>()), Times.Once);
        inputProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.Verify(message => message.Publish(It.IsAny<FinalAssistantOutputMessage>()), Times.Once);

    }

    [Fact]
    public async Task HandleAsync_When_GenerateState_NotPromptReceivedMessage_Should_Throw_ArgumentException()
    {
        // Arrange.
        InitialMessage emptyMessage = new();

        Mock<IInputService> inputProviderMock = new();
        Mock<IOpenAIProvider> openAIProviderMock = new();
        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        // Act & Assert.
        _ = await Assert.ThrowsAsync<ArgumentException>(async () => await handler.HandleAsync(State.Generate, emptyMessage, cancellationToken).ToArrayAsync(cancellationToken));
        openAIProviderMock.VerifyNoOtherCalls();
        inputProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_When_GenerateState_Receives_UnsupportedStreamMessage_Should_Throw_UnsupportedStreamMessageException()
    {
        // Arrange.
        PromptRequestMessage promptMessage = new(Content: _fixture.Create<string>());
        IMessage[] expectedMessages = [new Mock<IMessage>().Object];

        Mock<IInputService> inputProviderMock = new();
        Mock<IOpenAIProvider> openAIProviderMock = new();
        _ = openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(expectedMessages.ToAsyncEnumerable());

        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        // Act & Assert.
        _ = await Assert.ThrowsAsync<UnsupportedStreamMessageException>(async () => await handler.HandleAsync(State.Generate, promptMessage, cancellationToken).ToArrayAsync(cancellationToken));
        messagePublisherMock.VerifyNoOtherCalls();
    }

    #endregion

    #region Unsupported State

    [Fact]
    public async Task HandleAsync_When_State_Is_Unsupported_Should_Throw_UnsupportedStateException()
    {
        // Arrange.
        Mock<IInputService> inputProviderMock = new();
        Mock<IOpenAIProvider> openAIProviderMock = new();
        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        // Act & Assert.
        _ = await Assert.ThrowsAsync<UnsupportedStateException>(async () => await handler.HandleAsync((State)999, new InitialMessage(), cancellationToken).ToArrayAsync(cancellationToken));
        openAIProviderMock.VerifyNoOtherCalls();
        inputProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.VerifyNoOtherCalls();
    }

    #endregion

    #region InvokeTool State

    [Fact]
    public async Task HandleAsync_When_InvokeToolState_SuccessfulProcess_Should_Return_ToolInvocationResultMessage()
    {
        // Arrange.
        string expectedResultContent = _fixture.Create<string>();
        ToolInvocationMessage toolInvocationMessage = new(_fixture.Create<string>(), _fixture.Create<string>(), _fixture.Create<string>());

        Mock<IInputService> inputProviderMock = new();
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        _ = mockProcessRunner.Setup(runner => runner.RunAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProcessResult(0, expectedResultContent, ""));

        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.InvokeTool, toolInvocationMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        _ = Assert.Single(messages);
        _ = Assert.IsType<ToolInvocationResultMessage>(messages[0]);
        Assert.Equal(expectedResultContent, ((ToolInvocationResultMessage)messages[0]).Content);
        Assert.Equal(toolInvocationMessage.ToolId, ((ToolInvocationResultMessage)messages[0]).ToolId);

        inputProviderMock.VerifyNoOtherCalls();
        openAIProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_When_InvokeToolState_FailedProcess_Should_Return_ToolInvocationErrorMessage()
    {
        // Arrange.
        string errorReason = _fixture.Create<string>();
        ToolInvocationMessage toolInvocationMessage = new(_fixture.Create<string>(), _fixture.Create<string>(), _fixture.Create<string>());

        Mock<IInputService> inputProviderMock = new();
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        _ = mockProcessRunner.Setup(runner => runner.RunAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new SkillExecutionException(errorReason));

        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.InvokeTool, toolInvocationMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        _ = Assert.Single(messages);
        _ = Assert.IsType<ToolInvocationErrorMessage>(messages[0]);
        Assert.Equal($"Error executing skill: {errorReason}", ((ToolInvocationErrorMessage)messages[0]).Reason);
        Assert.Equal(toolInvocationMessage.ToolId, ((ToolInvocationErrorMessage)messages[0]).ToolId);

        inputProviderMock.VerifyNoOtherCalls();
        openAIProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_When_InvokeToolState_Throws_GenericException_Should_Return_ToolInvocationErrorMessage()
    {
        // Arrange.
        ToolInvocationMessage toolInvocationMessage = new(_fixture.Create<string>(), _fixture.Create<string>(), _fixture.Create<string>());

        Mock<IInputService> inputProviderMock = new();
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        _ = mockProcessRunner.Setup(runner => runner.RunAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("generic failure"));

        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.InvokeTool, toolInvocationMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        _ = Assert.Single(messages);
        _ = Assert.IsType<ToolInvocationErrorMessage>(messages[0]);
        Assert.Equal("Error executing skill: An unexpected error occurred during skill execution.", ((ToolInvocationErrorMessage)messages[0]).Reason);
        Assert.Equal(toolInvocationMessage.ToolId, ((ToolInvocationErrorMessage)messages[0]).ToolId);

        inputProviderMock.VerifyNoOtherCalls();
        openAIProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_When_InvokeToolState_RegisteredSkillWithoutArguments_Should_Return_SkillInfo()
    {
        // Arrange.
        SkillMessage skill = new("read-file", "Read a file.", Path.Combine("skills", "read-file", "SKILL.md"), null, null, null, "# Read File Skill\nUse this skill to read a file content.");
        ToolInvocationMessage toolInvocationMessage = new(_fixture.Create<string>(), skill.Name, string.Empty);

        Mock<IInputService> inputProviderMock = new();
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        _ = skillCatalogMock.Setup(catalog => catalog.GetSkill(skill.Name)).Returns(skill);

        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.InvokeTool, toolInvocationMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        _ = Assert.Single(messages);
        _ = Assert.IsType<ToolInvocationResultMessage>(messages[0]);
        Assert.Equal(skill.Body, ((ToolInvocationResultMessage)messages[0]).Content);
        Assert.Equal(toolInvocationMessage.ToolId, ((ToolInvocationResultMessage)messages[0]).ToolId);

        mockProcessRunner.Verify(runner => runner.RunAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never());
        inputProviderMock.VerifyNoOtherCalls();
        openAIProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_When_InvokeToolState_SkillNotFound_Should_Return_ToolInvocationResultMessageWithNotFoundReason()
    {
        // Arrange.
        string skillName = _fixture.Create<string>();
        ToolInvocationMessage toolInvocationMessage = new(_fixture.Create<string>(), skillName, string.Empty);

        Mock<IInputService> inputProviderMock = new();
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        _ = skillCatalogMock.Setup(catalog => catalog.GetSkill(It.IsAny<string>())).Returns(null as SkillMessage);

        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.InvokeTool, toolInvocationMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        _ = Assert.Single(messages);
        _ = Assert.IsType<ToolInvocationResultMessage>(messages[0]);
        Assert.Equal($"Skill '{skillName}' not found.", ((ToolInvocationResultMessage)messages[0]).Content);
        Assert.Equal(toolInvocationMessage.ToolId, ((ToolInvocationResultMessage)messages[0]).ToolId);

        mockProcessRunner.Verify(runner => runner.RunAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never());
        inputProviderMock.VerifyNoOtherCalls();
        openAIProviderMock.VerifyNoOtherCalls();
        messagePublisherMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_When_HandleErrorState_WithinRetryLimit_Should_Return_RetryMessage()
    {
        // Arrange.
        string errorReason = _fixture.Create<string>();
        ToolInvocationErrorMessage errorMessage = new(_fixture.Create<string>(), errorReason);

        Mock<IInputService> inputProviderMock = new();
        Mock<IOpenAIProvider> openAIProviderMock = new();
        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] messages = await handler.HandleAsync(State.HandleError, errorMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        _ = Assert.Single(messages);
        RetryMessage retryMessage = Assert.IsType<RetryMessage>(messages[0]);
        Assert.Equal(errorReason, retryMessage.Reason);
        messagePublisherMock.Verify(message => message.Publish(It.Is<ToolInvocationErrorMessage>(m => m.Reason.Contains("Retrying after error") && m.Reason.Contains(errorReason))), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_When_HandleErrorState_BeyondRetryLimit_Should_Return_AbortMessage()
    {
        // Arrange.
        string errorReason = _fixture.Create<string>();
        ToolInvocationErrorMessage errorMessage = new(_fixture.Create<string>(), errorReason);

        Mock<IInputService> inputProviderMock = new();
        Mock<IOpenAIProvider> openAIProviderMock = new();
        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        for (int retry = 0; retry < 3; retry++)
        {
            _ = await handler.HandleAsync(State.HandleError, errorMessage, cancellationToken).ToArrayAsync(cancellationToken);
        }

        // Act.
        IMessage[] finalMessages = await handler.HandleAsync(State.HandleError, errorMessage, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        _ = Assert.Single(finalMessages);
        AbortMessage abortMessage = Assert.IsType<AbortMessage>(finalMessages[0]);
        Assert.Equal(errorReason, abortMessage.Reason);
        messagePublisherMock.Verify(message => message.Publish(It.Is<ToolInvocationErrorMessage>(m => m.Reason.Contains("Aborting after error") && m.Reason.Contains(errorReason))), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_When_GenerateState_RetryMessage_Should_Send_NullPrompt()
    {
        // Arrange.
        string promptContent = _fixture.Create<string>();
        IMessage[] expectedMessages = [_fixture.Create<AssistantTextChunkMessage>()];

        Mock<IInputService> inputProviderMock = new();
        Mock<IOpenAIProvider> openAIProviderMock = new();
        _ = openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns(expectedMessages.ToAsyncEnumerable());

        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        _ = await handler.HandleAsync(State.Generate, new PromptRequestMessage(promptContent), cancellationToken).ToArrayAsync(cancellationToken);

        // Act.
        IMessage[] retryMessages = await handler.HandleAsync(State.Generate, new RetryMessage(_fixture.Create<string>()), cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        Assert.Empty(retryMessages);
        openAIProviderMock.Verify(provider => provider.StreamPromptAsync(promptContent, It.IsAny<CancellationToken>()), Times.Once);
        openAIProviderMock.Verify(provider => provider.StreamPromptAsync(null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_When_GenerateState_RetryMessageWithoutPreviousPrompt_Should_Send_NullPrompt()
    {
        // Arrange.
        Mock<IInputService> inputProviderMock = new();
        Mock<IOpenAIProvider> openAIProviderMock = new();
        _ = openAIProviderMock.Setup(provider => provider.StreamPromptAsync(null, It.IsAny<CancellationToken>()))
            .Returns(Enumerable.Empty<IMessage>().ToAsyncEnumerable());

        Mock<ISkillCatalog> skillCatalogMock = new();
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillExecutor skillExecutor = new(mockProcessRunner.Object);
        Mock<IPublisher> messagePublisherMock = new();
        Mock<ILogger<StateHandler>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        StateHandler handler = new(inputProviderMock.Object, openAIProviderMock.Object, skillCatalogMock.Object, skillExecutor, messagePublisherMock.Object, loggerMock.Object);

        // Act.
        IMessage[] retryMessages = await handler.HandleAsync(State.Generate, new RetryMessage(_fixture.Create<string>()), cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        Assert.Empty(retryMessages);
        openAIProviderMock.Verify(provider => provider.StreamPromptAsync(null, It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion
}