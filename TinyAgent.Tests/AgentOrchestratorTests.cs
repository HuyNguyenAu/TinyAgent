using AutoFixture;
using Moq;
using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class AgentOrchestratorTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public async Task InputProvider_GetUserInputAsync_Should_Return_String()
    {
        // Arrange.
        string expectedInput = _fixture.Create<string>();
        using StringReader reader = new(expectedInput);

        Console.SetIn(reader);

        CancellationTokenSource cancellationTokenSource = new();
        InputProvider inputProvider = new();

        // Act.
        string result = await inputProvider.GetUserInputAsync(cancellationTokenSource.Token);

        // Assert.
        Assert.Equal(expectedInput, result);
    }

    [Fact]
    public void InputProvider_TryParseCommand_Should_Return_True_For_Valid_Commands()
    {
        // Arrange.
        InputProvider inputProvider = new();

        // Act & Assert.
        foreach (Command command in Enum.GetValues<Command>())
        {
            string commandValue = $"/{command.ToString().ToLower()}";
            bool result = inputProvider.TryParseCommand(commandValue, out Command? parsedCommand);

            Assert.True(result);
            Assert.Equal(command, parsedCommand);
        }
    }

    [Fact]
    public void InputProvider_TryParseCommand_Should_Return_False_For_Invalid_Commands()
    {
        // Arrange.
        InputProvider inputProvider = new();

        // Act & Assert.
        foreach (Command command in Enum.GetValues<Command>())
        {
            bool result = inputProvider.TryParseCommand(command.ToString(), out Command? parsedCommand);

            Assert.False(result);
            Assert.Null(parsedCommand);
        }
    }

    [Fact]
    public async Task Handler_OnIdleAsync_Should_Return_InputReceivedMessage()
    {
        // Arrange.
        string expectedInput = _fixture.Create<string>();

        Mock<IInputProvider> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.GetUserInputAsync(It.IsAny<CancellationToken>())).ReturnsAsync(expectedInput);

        Mock<IOpenAIProvider> openAIProviderMock = new();

        CancellationTokenSource cancellationTokenSource = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object);

        // Act.
        IMessage[] messages = await handler.OnIdleAsync(cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        Assert.Single(messages);

        IMessage message = messages[0];

        Assert.IsType<InputReceivedMessage>(message);
        Assert.Equal(expectedInput, ((InputReceivedMessage)message).Content);
    }

    [Fact]
    public async Task Handler_OnParseInputAsync_IsCommand_Should_Throw_NotImplementedException()
    {
        // Arrange.
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<IInputProvider> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.TryParseCommand(It.IsAny<string>(), out It.Ref<Command?>.IsAny)).Returns(true);

        InputReceivedMessage inputReceivedMessage = new(Content: $"/{_fixture.Create<string>()}");
        CancellationTokenSource cancellationTokenSource = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object);

        // Act & Assert.
        await Assert.ThrowsAsync<NotImplementedException>(async () => await handler.OnParseInputAsync(inputReceivedMessage, cancellationTokenSource.Token).ToArrayAsync());
    }

    [Fact]
    public async Task Handler_OnParseInputAsync_NotCommand_Should_Return_PromptReceivedMessage()
    {
        // Arrange.
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<IInputProvider> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.TryParseCommand(It.IsAny<string>(), out It.Ref<Command?>.IsAny)).Returns(false);

        InputReceivedMessage inputReceivedMessage = new(Content: _fixture.Create<string>());
        CancellationTokenSource cancellationTokenSource = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object);

        // Act.
        IMessage[] messages = await handler.OnParseInputAsync(inputReceivedMessage, cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        Assert.Single(messages);

        IMessage message = messages[0];

        Assert.IsType<PromptReceivedMessage>(message);
        Assert.Equal(inputReceivedMessage.Content, ((PromptReceivedMessage)message).Content);
    }

    [Fact]
    public async Task Handler_OnParseInputAsync_NotInputReceivedMessage_Should_Throw_ArgumentException()
    {
        // Arrange.
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<IInputProvider> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.TryParseCommand(It.IsAny<string>(), out It.Ref<Command?>.IsAny)).Returns(true);

        EmptyMessage emptyMessage = new();
        CancellationTokenSource cancellationTokenSource = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object);

        // Act & Assert.
        await Assert.ThrowsAsync<ArgumentException>(async () => await handler.OnParseInputAsync(emptyMessage, cancellationTokenSource.Token).ToArrayAsync());
    }

    [Theory]
    [InlineData(State.Idle)]
    [InlineData(State.ParseInput)]
    [InlineData(State.ExecuteCommand)]
    [InlineData(State.Generate)]
    [InlineData(State.InvokeExtension)]
    [InlineData(State.HandleError)]
    [InlineData(State.CleanUp)]
    [InlineData(State.Panic)]
    public async Task Dispatcher_DispatchAsync_Should_Call_Correct_Handler(State state)
    {
        // Arrange
        Mock<IHandler> mockHandler = new();
        mockHandler.Setup(handler => handler.OnIdleAsync(It.IsAny<CancellationToken>()))
            .Returns(new List<IMessage>().ToAsyncEnumerable());
        mockHandler.Setup(handler => handler.OnParseInputAsync(It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .Returns(new List<IMessage>().ToAsyncEnumerable());
        mockHandler.Setup(handler => handler.OnExecuteCommandAsync(It.IsAny<CancellationToken>()))
            .Returns(new List<IMessage>().ToAsyncEnumerable());
        mockHandler.Setup(handler => handler.OnGenerateAsync(It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .Returns(new List<IMessage>().ToAsyncEnumerable());
        mockHandler.Setup(handler => handler.OnInvokeExtensionAsync(It.IsAny<CancellationToken>()))
            .Returns(new List<IMessage>().ToAsyncEnumerable());
        mockHandler.Setup(handler => handler.OnHandleErrorAsync(It.IsAny<CancellationToken>()))
            .Returns(new List<IMessage>().ToAsyncEnumerable());
        mockHandler.Setup(handler => handler.OnCleanUpAsync(It.IsAny<CancellationToken>()))
            .Returns(new List<IMessage>().ToAsyncEnumerable());
        mockHandler.Setup(handler => handler.OnPanicAsync(It.IsAny<CancellationToken>()))
            .Returns(new List<IMessage>().ToAsyncEnumerable());

        Mock<IMessage> mockMessage = new();
        CancellationTokenSource cancellationTokenSource = new();
        Dispatcher dispatcher = new(mockHandler.Object);

        // Act.
        await dispatcher.DispatchAsync(state, mockMessage.Object, cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        if (state == State.Idle)
        {
            mockHandler.Verify(handler => handler.OnIdleAsync(It.IsAny<CancellationToken>()), Times.Once);
        }
        else if (state == State.ParseInput)
        {
            mockHandler.Verify(handler => handler.OnParseInputAsync(It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Once);
        }
        else if (state == State.ExecuteCommand)
        {
            mockHandler.Verify(handler => handler.OnExecuteCommandAsync(It.IsAny<CancellationToken>()), Times.Once);
        }
        else if (state == State.Generate)
        {
            mockHandler.Verify(handler => handler.OnGenerateAsync(It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Once);
        }
        else if (state == State.InvokeExtension)
        {
            mockHandler.Verify(handler => handler.OnInvokeExtensionAsync(It.IsAny<CancellationToken>()), Times.Once);
        }
        else if (state == State.HandleError)
        {
            mockHandler.Verify(handler => handler.OnHandleErrorAsync(It.IsAny<CancellationToken>()), Times.Once);
        }
        else if (state == State.CleanUp)
        {
            mockHandler.Verify(handler => handler.OnCleanUpAsync(It.IsAny<CancellationToken>()), Times.Once);
        }
        else if (state == State.Panic)
        {
            mockHandler.Verify(handler => handler.OnPanicAsync(It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    [Fact]
    public async Task AgentOrchestrator_RunAsync_Should_Dispatch_State_And_Trigger_Message_Then_Exit_On_Panic()
    {
        // Arrange.
        Mock<IMessage> idleMessage = new();
        Mock<IMessage> panicMessage = new();

        var mockAgent = new Mock<IAgent>();
        mockAgent.SetupSequence(agent => agent.CurrentState.Identity)
           .Returns(State.Idle)
           .Returns(State.Panic);

        var mockDispatcher = new Mock<IDispatcher>();
        mockDispatcher.Setup(dispatch => dispatch.DispatchAsync(State.Idle, It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .Returns(new List<IMessage> { idleMessage.Object }.ToAsyncEnumerable());
        mockDispatcher.Setup(dispatch => dispatch.DispatchAsync(State.Panic, It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .Returns(new List<IMessage> { panicMessage.Object }.ToAsyncEnumerable());

        var cancellationTokenSource = new CancellationTokenSource();
        var orchestrator = new AgentOrchestrator(mockAgent.Object, mockDispatcher.Object);

        // Act.
        await orchestrator.RunAsync(cancellationTokenSource.Token);

        // Assert.
        mockDispatcher.Verify(dispatch => dispatch.DispatchAsync(State.Idle, It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Once);
        mockAgent.Verify(agent => agent.Trigger(idleMessage.Object), Times.Once);

        mockDispatcher.Verify(dispatch => dispatch.DispatchAsync(State.Panic, It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Once);
        mockAgent.Verify(agent => agent.Trigger(panicMessage.Object), Times.Once);
    }

    [Fact]
    public async Task AgentOrchestrator_RunAsync_Should_Stop_Execution_When_Cancellation_Is_Requested()
    {
        // Arrange.
        Mock<IAgent> mockAgent = new();
        Mock<IDispatcher> mockDispatcher = new();
        CancellationTokenSource cancellationTokenSource = new(0);
        AgentOrchestrator orchestrator = new(mockAgent.Object, mockDispatcher.Object);

        // Act.
        await orchestrator.RunAsync(cancellationTokenSource.Token);

        // Assert.
        mockAgent.Verify(agent => agent.Trigger(It.IsAny<IMessage>()), Times.Never);
        mockDispatcher.Verify(dispatch => dispatch.DispatchAsync(It.IsAny<State>(), It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
