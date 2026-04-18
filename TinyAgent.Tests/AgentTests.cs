using Xunit;
using TinyAgent.Core;

namespace TinyAgent.Tests;

public class AgentTests
{
    private readonly Agent _agent;

    public AgentTests()
    {
        _agent = new Agent();
    }

    [Fact]
    public void TestAgentStateTransitions()
    {
        // Arrange
        var agent = new Agent();
        // Act & Assert
        // (Here you would simulate triggers and assert state transitions)
        // For example:
        // agent.Trigger(Trigger.Submit);
        // Assert.Equal(State.ProcessInput, agent.CurrentState);
    }
}