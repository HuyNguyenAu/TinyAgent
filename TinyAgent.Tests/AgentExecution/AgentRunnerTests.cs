using Microsoft.Extensions.Logging;

namespace TinyAgent.Tests.AgentExecution;

public class AgentRunnerTests
{
    [Fact]
    public async Task RunAsync_When_State_Is_Terminated_Should_Exit()
    {
        // Arrange.
        Mock<IAgent> mockAgent = new();
        int stateCallCount = 0;
        mockAgent.Setup(agent => agent.CurrentState)
            .Returns(() => stateCallCount++ == 0 ? AgentState.Idle : AgentState.Terminated);

        mockAgent.Setup(agent => agent.HandleAsync(It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TerminationRequested());

        Mock<IPublisher> publisherMock = new();
        Mock<ILogger<AgentRunner>> loggerMock = new();

        AgentRunner agentRunner = new(mockAgent.Object, publisherMock.Object, loggerMock.Object);

        // Act.
        await agentRunner.RunAsync(TestContext.Current.CancellationToken);

        // Assert.
        mockAgent.Verify(agent => agent.HandleAsync(It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RunAsync_When_Agent_Throws_UnexpectedException_Should_LogError_And_Continue()
    {
        // Arrange.
        Mock<IAgent> mockAgent = new();
        int stateCallCount = 0;
        mockAgent.Setup(agent => agent.CurrentState)
            .Returns(() => stateCallCount++ == 0 ? AgentState.Idle : AgentState.Terminated);

        mockAgent.Setup(agent => agent.HandleAsync(It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .Throws(new InvalidOperationException("Agent failure"));

        Mock<IPublisher> publisherMock = new();
        Mock<ILogger<AgentRunner>> loggerMock = new();

        AgentRunner agentRunner = new(mockAgent.Object, publisherMock.Object, loggerMock.Object);

        // Act.
        await agentRunner.RunAsync(TestContext.Current.CancellationToken);

        // Assert.
        loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("An error occurred while handling event")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}

