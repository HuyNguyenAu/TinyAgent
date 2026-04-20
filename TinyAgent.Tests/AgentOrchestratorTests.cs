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
        var expectedInput = _fixture.Create<string>();
        using var reader = new StringReader(expectedInput);

        Console.SetIn(reader);

        var cancellationTokenSource = new CancellationTokenSource();
        var inputProvider = new InputProvider();

        // Act.
        var result = await inputProvider.GetUserInputAsync(cancellationTokenSource.Token);

        // Assert.
        Assert.Equal(expectedInput, result);
    }

    [Fact]
    public async Task Handler_OnIdleAsync_Should_Return_Input_Received_Message()
    {
        // Arrange.
        var expectedInput = _fixture.Create<string>();
        
        var inputProviderMock = new Mock<IInputProvider>();
        inputProviderMock.Setup(provider => provider.GetUserInputAsync(It.IsAny<CancellationToken>())).ReturnsAsync(expectedInput);
        
        var cancellationTokenSource = new CancellationTokenSource();
        var handler = new Handler(inputProviderMock.Object);
        
        // Act.
        var message = await handler.OnIdleAsync(cancellationTokenSource.Token);
        
        // Assert.
        Assert.IsType<InputReceivedMessage>(message);
        Assert.Equal(expectedInput, ((InputReceivedMessage)message).Content);
    }

    [Fact]
    public async Task Handler_Should_Call_Get_User_Input_On_Handle_On_Idle()
    {
        // Arrange.
        var inputProviderMock = new Mock<IInputProvider>();
        var cancellationTokenSource = new CancellationTokenSource();
        var handler = new Handler(inputProviderMock.Object);

        // Act.
        await handler.OnIdleAsync(cancellationTokenSource.Token);

        // Assert.
        inputProviderMock.Verify(provider => provider.GetUserInputAsync(It.IsAny<CancellationToken>()), Times.Once);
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
        var mockHandler = new Mock<IHandler>();
        mockHandler.Setup(handler => handler.OnIdleAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new Mock<IMessage>().Object);
        mockHandler.Setup(handler => handler.OnParseInputAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new Mock<IMessage>().Object);
        mockHandler.Setup(handler => handler.OnExecuteCommandAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new Mock<IMessage>().Object);
        mockHandler.Setup(handler => handler.OnGenerateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new Mock<IMessage>().Object);
        mockHandler.Setup(handler => handler.OnInvokeExtensionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new Mock<IMessage>().Object);
        mockHandler.Setup(handler => handler.OnHandleErrorAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new Mock<IMessage>().Object);
        mockHandler.Setup(handler => handler.OnCleanUpAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new Mock<IMessage>().Object);
        mockHandler.Setup(handler => handler.OnPanicAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new Mock<IMessage>().Object);

        var cancellationTokenSource = new CancellationTokenSource();
        var dispatcher = new Dispatcher(mockHandler.Object);

        // Act.
        await dispatcher.DispatchAsync(state, cancellationTokenSource.Token);

        // Assert.
        if (state == State.Idle)
        {
            mockHandler.Verify(handler => handler.OnIdleAsync(It.IsAny<CancellationToken>()), Times.Once);
        }
        else if (state == State.ParseInput)
        {
            mockHandler.Verify(handler => handler.OnParseInputAsync(It.IsAny<CancellationToken>()), Times.Once);
        }
        else if (state == State.ExecuteCommand)
        {
            mockHandler.Verify(handler => handler.OnExecuteCommandAsync(It.IsAny<CancellationToken>()), Times.Once);
        }
        else if (state == State.Generate)
        {
            mockHandler.Verify(handler => handler.OnGenerateAsync(It.IsAny<CancellationToken>()), Times.Once);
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
        var idleMessage = new Mock<IMessage>().Object;
        var panicMessage = new Mock<IMessage>().Object;

        var mockAgent = new Mock<IAgent>();
        mockAgent.SetupSequence(agent => agent.CurrentState.Identity)
           .Returns(State.Idle)
           .Returns(State.Panic);

        var mockDispatcher = new Mock<IDispatcher>();
        mockDispatcher.Setup(dispatch => dispatch.DispatchAsync(State.Idle, It.IsAny<CancellationToken>())).ReturnsAsync(idleMessage);
        mockDispatcher.Setup(dispatch => dispatch.DispatchAsync(State.Panic, It.IsAny<CancellationToken>())).ReturnsAsync(panicMessage);

        var cancellationTokenSource = new CancellationTokenSource();
        var orchestrator = new AgentOrchestrator(mockAgent.Object, mockDispatcher.Object);

        // Act.
        await orchestrator.RunAsync(cancellationTokenSource.Token);

        // Assert.
        mockDispatcher.Verify(dispatch => dispatch.DispatchAsync(State.Idle, It.IsAny<CancellationToken>()), Times.Once);
        mockAgent.Verify(agent => agent.Trigger(idleMessage), Times.Once);

        mockDispatcher.Verify(dispatch => dispatch.DispatchAsync(State.Panic, It.IsAny<CancellationToken>()), Times.Once);
        mockAgent.Verify(agent => agent.Trigger(panicMessage), Times.Never);
    }

    [Fact]
    public async Task AgentOrchestrator_RunAsync_Should_Stop_Execution_When_Cancellation_Is_Requested()
    {
        // Arrange.
        var mockAgent = new Mock<IAgent>();
        var mockDispatcher = new Mock<IDispatcher>();
        var cancellationTokenSource = new CancellationTokenSource(0);
        var orchestrator = new AgentOrchestrator(mockAgent.Object, mockDispatcher.Object);

        // Act.
        await orchestrator.RunAsync(cancellationTokenSource.Token);

        // Assert.
        mockDispatcher.Verify(dispatch => dispatch.DispatchAsync(It.IsAny<State>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
