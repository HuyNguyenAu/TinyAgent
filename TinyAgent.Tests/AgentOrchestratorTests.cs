using Moq;
using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class AgentOrchestratorTests
{
    [Fact]
    public async Task Should_Call_Get_User_Input_On_Handle_On_Idle()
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
    public async Task Should_Call_Correct_Handler(State state)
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
    public async Task Should_Dispatch_State_And_Trigger_Message_Then_Exit_On_Panic()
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
    public async Task Should_Stop_Execution_When_Cancellation_Is_Requested()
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
