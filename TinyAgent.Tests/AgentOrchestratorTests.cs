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
