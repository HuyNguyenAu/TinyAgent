using Moq;
using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class AgentOrchestratorTests
{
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
        mockHandler.Setup(handler => handler.OnIdle()).Returns(new Mock<IMessage>().Object);
        mockHandler.Setup(handler => handler.OnParseInput()).Returns(new Mock<IMessage>().Object);
        mockHandler.Setup(handler => handler.OnExecuteCommand()).Returns(new Mock<IMessage>().Object);
        mockHandler.Setup(handler => handler.OnGenerate()).Returns(new Mock<IMessage>().Object);
        mockHandler.Setup(handler => handler.OnInvokeExtension()).Returns(new Mock<IMessage>().Object);
        mockHandler.Setup(handler => handler.OnHandleError()).Returns(new Mock<IMessage>().Object);
        mockHandler.Setup(handler => handler.OnCleanUp()).Returns(new Mock<IMessage>().Object);
        mockHandler.Setup(handler => handler.OnPanic()).Returns(new Mock<IMessage>().Object);

        var dispatcher = new Dispatcher(mockHandler.Object);

        // Act.
        dispatcher.Dispatch(state);

        // Assert.
        if (state == State.Idle)
        {
            mockHandler.Verify(handler => handler.OnIdle(), Times.Once);
        }
        else if (state == State.ParseInput)
        {
            mockHandler.Verify(handler => handler.OnParseInput(), Times.Once);
        }
        else if (state == State.ExecuteCommand)
        {
            mockHandler.Verify(handler => handler.OnExecuteCommand(), Times.Once);
        }
        else if (state == State.Generate)
        {
            mockHandler.Verify(handler => handler.OnGenerate(), Times.Once);
        }
        else if (state == State.InvokeExtension)
        {
            mockHandler.Verify(handler => handler.OnInvokeExtension(), Times.Once);
        }
        else if (state == State.HandleError)
        {
            mockHandler.Verify(handler => handler.OnHandleError(), Times.Once);
        }
        else if (state == State.CleanUp)
        {
            mockHandler.Verify(handler => handler.OnCleanUp(), Times.Once);
        }
        else if (state == State.Panic)
        {
            mockHandler.Verify(handler => handler.OnPanic(), Times.Once);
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
        mockDispatcher.Setup(dispatch => dispatch.Dispatch(State.Idle)).Returns(idleMessage);
        mockDispatcher.Setup(dispatch => dispatch.Dispatch(State.Panic)).Returns(panicMessage);

        var cancellationTokenSource = new CancellationTokenSource();
        var orchestrator = new AgentOrchestrator(mockAgent.Object, mockDispatcher.Object);

        // Act.
        await orchestrator.RunAsync(cancellationTokenSource.Token);

        // Assert.
        mockDispatcher.Verify(dispatch => dispatch.Dispatch(State.Idle), Times.Once);
        mockAgent.Verify(agent => agent.Trigger(idleMessage), Times.Once);

        mockDispatcher.Verify(dispatch => dispatch.Dispatch(State.Panic), Times.Once);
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
        mockDispatcher.Verify(dispatch => dispatch.Dispatch(It.IsAny<State>()), Times.Never);
    }
}
