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
        mockHandler.Setup(h => h.OnIdle()).Returns(new Mock<IMessage>().Object);
        mockHandler.Setup(h => h.OnParseInput()).Returns(new Mock<IMessage>().Object);
        mockHandler.Setup(h => h.OnExecuteCommand()).Returns(new Mock<IMessage>().Object);
        mockHandler.Setup(h => h.OnGenerate()).Returns(new Mock<IMessage>().Object);
        mockHandler.Setup(h => h.OnInvokeExtension()).Returns(new Mock<IMessage>().Object);
        mockHandler.Setup(h => h.OnHandleError()).Returns(new Mock<IMessage>().Object);
        mockHandler.Setup(h => h.OnCleanUp()).Returns(new Mock<IMessage>().Object);
        mockHandler.Setup(h => h.OnPanic()).Returns(new Mock<IMessage>().Object);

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
        mockAgent.SetupSequence(a => a.CurrentState.Identity)
           .Returns(State.Idle)
           .Returns(State.Panic);

        var mockDispatcher = new Mock<IDispatcher>();
        mockDispatcher.Setup(d => d.Dispatch(State.Idle)).Returns(idleMessage);
        mockDispatcher.Setup(d => d.Dispatch(State.Panic)).Returns(panicMessage);

        var cancellationTokenSource = new CancellationTokenSource();
        var orchestrator = new AgentOrchestrator(mockAgent.Object, mockDispatcher.Object);

        // Act.
        await orchestrator.RunAsync(cancellationTokenSource.Token);

        // Assert.
        mockDispatcher.Verify(d => d.Dispatch(State.Idle), Times.Once);
        mockAgent.Verify(a => a.Trigger(idleMessage), Times.Once);

        mockDispatcher.Verify(d => d.Dispatch(State.Panic), Times.Once);
        mockAgent.Verify(a => a.Trigger(panicMessage), Times.Never);
    }
}
