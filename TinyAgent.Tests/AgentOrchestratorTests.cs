using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace TinyAgent.Tests;

public class AgentOrchestratorTests
{
    [Theory]
    [InlineData(State.Idle)]
    [InlineData(State.ParseInput)]
    [InlineData(State.ExecuteCommand)]
    [InlineData(State.Generate)]
    [InlineData(State.InvokeTool)]
    [InlineData(State.HandleError)]
    [InlineData(State.Panic)]
    [InlineData(State.Terminated)]
    public async Task HandleAsync_When_State_Is_Dispatched_Should_Be_Called_For_Each_State(State state)
    {
        // Arrange.
        Mock<IStateHandler> mockHandler = new();
        _ = mockHandler.Setup(handler => handler.HandleAsync(It.IsAny<State>(), It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .Returns(AsyncEnumerable.Empty<IMessage>());

        Mock<IMessage> mockMessage = new();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act.
        _ = await mockHandler.Object.HandleAsync(state, mockMessage.Object, cancellationToken).ToArrayAsync(cancellationToken);

        // Assert.
        mockHandler.Verify(handler => handler.HandleAsync(state, It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AgentOrchestrator_RunAsync_When_State_Is_Terminated_Should_Dispatch_State_And_Trigger_Message_Then_Exit()
    {
        // Arrange.
        Mock<IMessage> idleMessage = new();
        Mock<IMessage> panicMessage = new();
        Mock<IMessage> terminatedMessage = new();

        Mock<IAgent> mockAgent = new();
        _ = mockAgent.SetupSequence(agent => agent.CurrentState)
            .Returns(State.Idle)
            .Returns(State.Panic)
            .Returns(State.Terminated);

        Mock<IStateHandler> mockHandler = new();
        _ = mockHandler.Setup(handler => handler.HandleAsync(State.Idle, It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .Returns(new List<IMessage> { idleMessage.Object }.ToAsyncEnumerable());
        _ = mockHandler.Setup(handler => handler.HandleAsync(State.Panic, It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .Returns(new List<IMessage> { panicMessage.Object }.ToAsyncEnumerable());
        _ = mockHandler.Setup(handler => handler.HandleAsync(State.Terminated, It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .Returns(new List<IMessage> { terminatedMessage.Object }.ToAsyncEnumerable());

        Mock<ILogger<AgentRunner>> loggerMock = new();

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        AgentRunner orchestrator = new(mockAgent.Object, mockHandler.Object, loggerMock.Object);

        // Act.
        await orchestrator.RunAsync(cancellationToken);

        // Assert.
        mockHandler.Verify(handler => handler.HandleAsync(State.Idle, It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Once);
        mockAgent.Verify(agent => agent.Trigger(idleMessage.Object), Times.Once);

        mockHandler.Verify(handler => handler.HandleAsync(State.Panic, It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Once);
        mockAgent.Verify(agent => agent.Trigger(panicMessage.Object), Times.Once);
    }

    [Fact]
    public async Task AgentOrchestrator_RunAsync_When_Cancellation_Is_Requested_Should_Stop_Execution()
    {
        // Arrange.
        Mock<IAgent> mockAgent = new();
        Mock<IStateHandler> mockHandler = new();
        Mock<ILogger<AgentRunner>> loggerMock = new();

        using CancellationTokenSource cancellationTokenSource = new(0);
        AgentRunner orchestrator = new(mockAgent.Object, mockHandler.Object, loggerMock.Object);

        // Act.
        await orchestrator.RunAsync(cancellationTokenSource.Token);

        // Assert.
        mockAgent.Verify(agent => agent.Trigger(It.IsAny<IMessage>()), Times.Never);
        mockHandler.Verify(handler => handler.HandleAsync(It.IsAny<State>(), It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AgentOrchestrator_RunAsync_When_Cancellation_Is_Requested_During_Handler_Enumeration_Should_Stop_Gracefully()
    {
        // Arrange.
        Mock<IAgent> mockAgent = new();
        _ = mockAgent.Setup(agent => agent.CurrentState).Returns(State.Idle);

        static async IAsyncEnumerable<IMessage> GetMessages([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            yield return new Mock<IMessage>().Object;
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }

        Mock<IStateHandler> mockHandler = new();
        _ = mockHandler.Setup(handler => handler.HandleAsync(State.Idle, It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .Returns((State state, IMessage message, CancellationToken cancellationToken) => GetMessages(cancellationToken));

        Mock<ILogger<AgentRunner>> loggerMock = new();

        using CancellationTokenSource cancellationTokenSource = new();
        cancellationTokenSource.CancelAfter(TimeSpan.FromMilliseconds(50));

        AgentRunner orchestrator = new(mockAgent.Object, mockHandler.Object, loggerMock.Object);

        // Act.
        await orchestrator.RunAsync(cancellationTokenSource.Token);

        // Assert.
        mockAgent.Verify(agent => agent.Trigger(It.IsAny<IMessage>()), Times.Once);
        mockHandler.Verify(handler => handler.HandleAsync(State.Idle, It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
