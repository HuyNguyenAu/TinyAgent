using Microsoft.Extensions.Logging;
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
    [InlineData(State.Panic)]
    [InlineData(State.Terminated)]
    public async Task Handler_HandleAsync_Should_Be_Called_For_Each_State(State state)
    {
        // Arrange.
        Mock<IHandler> mockHandler = new();
        mockHandler.Setup(handler => handler.HandleAsync(It.IsAny<State>(), It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .Returns(AsyncEnumerable.Empty<IMessage>());

        Mock<IMessage> mockMessage = new();
        CancellationTokenSource cancellationTokenSource = new();

        // Act.
        await mockHandler.Object.HandleAsync(state, mockMessage.Object, cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        mockHandler.Verify(handler => handler.HandleAsync(state, It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AgentOrchestrator_RunAsync_Should_Dispatch_State_And_Trigger_Message_Then_Exit_On_Panic()
    {
        // Arrange.
        Mock<IMessage> idleMessage = new();
        Mock<IMessage> panicMessage = new();

        Mock<IAgent> mockAgent = new();
        mockAgent.SetupSequence(agent => agent.CurrentState)
            .Returns(State.Idle)
            .Returns(State.Panic);

        Mock<IHandler> mockHandler = new();
        mockHandler.Setup(handler => handler.HandleAsync(State.Idle, It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .Returns(new List<IMessage> { idleMessage.Object }.ToAsyncEnumerable());
        mockHandler.Setup(handler => handler.HandleAsync(State.Panic, It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .Returns(new List<IMessage> { panicMessage.Object }.ToAsyncEnumerable());

        Mock<ILogger<AgentOrchestrator>> loggerMock = new();

        CancellationTokenSource cancellationTokenSource = new();
        AgentOrchestrator orchestrator = new AgentOrchestrator(mockAgent.Object, mockHandler.Object, loggerMock.Object);

        // Act.
        await orchestrator.RunAsync(cancellationTokenSource.Token);

        // Assert.
        mockHandler.Verify(handler => handler.HandleAsync(State.Idle, It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Once);
        mockAgent.Verify(agent => agent.Trigger(idleMessage.Object), Times.Once);

        mockHandler.Verify(handler => handler.HandleAsync(State.Panic, It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Once);
        mockAgent.Verify(agent => agent.Trigger(panicMessage.Object), Times.Once);
    }

    [Fact]
    public async Task AgentOrchestrator_RunAsync_Should_Stop_Execution_When_Cancellation_Is_Requested()
    {
        // Arrange.
        Mock<IAgent> mockAgent = new();
        Mock<IHandler> mockHandler = new();
        Mock<ILogger<AgentOrchestrator>> loggerMock = new();

        CancellationTokenSource cancellationTokenSource = new(0);
        AgentOrchestrator orchestrator = new(mockAgent.Object, mockHandler.Object, loggerMock.Object);

        // Act.
        await orchestrator.RunAsync(cancellationTokenSource.Token);

        // Assert.
        mockAgent.Verify(agent => agent.Trigger(It.IsAny<IMessage>()), Times.Never);
        mockHandler.Verify(handler => handler.HandleAsync(It.IsAny<State>(), It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
