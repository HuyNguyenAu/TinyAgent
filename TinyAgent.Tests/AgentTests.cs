using Xunit;
using TinyAgent.Core;

namespace TinyAgent.Tests;

public class AgentTests
{
    private static void ArrangeState(Agent agent, params Trigger[] path)
    {
        foreach (var trigger in path)
        {
            agent.Transition(trigger);
        }
    }

    [Theory]
    [InlineData(Trigger.Submit)]
    [InlineData(Trigger.Command)]
    [InlineData(Trigger.ToolCall)]
    [InlineData(Trigger.Stop)]
    [InlineData(Trigger.Error)]
    [InlineData(Trigger.Unrecoverable)]
    [InlineData(Trigger.None)]
    public void Should_Transition_From_Idle_State_Expect_No_Exception(Trigger trigger)
    {
        // Arrange.
        var agent = new Agent();

        // Act & Assert.
        if (trigger == Trigger.Submit)
        {
            agent.Transition(trigger);
        }
        else
        {
            Assert.Throws<TransitionException>(() => agent.Transition(trigger));
        }
    }

    [Theory]
    [InlineData(Trigger.Submit)]
    [InlineData(Trigger.Command)]
    [InlineData(Trigger.ToolCall)]
    [InlineData(Trigger.Stop)]
    [InlineData(Trigger.Error)]
    [InlineData(Trigger.Unrecoverable)]
    [InlineData(Trigger.None)]
    public void Should_Transition_From_ProcessInput_State_Expect_No_Exception(Trigger trigger)
    {
        // Arrange.
        var agent = new Agent();
        ArrangeState(agent, Trigger.Submit);

        if (trigger == Trigger.Command || trigger == Trigger.None || trigger == Trigger.Error)
        {
            agent.Transition(trigger);
        }
        else
        {
            Assert.Throws<TransitionException>(() => agent.Transition(trigger));
        }
    }

    [Theory]
    [InlineData(Trigger.Submit)]
    [InlineData(Trigger.Command)]
    [InlineData(Trigger.ToolCall)]
    [InlineData(Trigger.Stop)]
    [InlineData(Trigger.Error)]
    [InlineData(Trigger.Unrecoverable)]
    [InlineData(Trigger.None)]
    public void Should_Transition_From_ExecuteCommand_State_Expect_No_Exception(Trigger trigger)
    {
        // Arrange.
        var agent = new Agent();
        ArrangeState(agent, Trigger.Submit, Trigger.Command);

        if (trigger == Trigger.None || trigger == Trigger.Error)
        {
            agent.Transition(trigger);
        }
        else
        {
            Assert.Throws<TransitionException>(() => agent.Transition(trigger));
        }
    }

    [Theory]
    [InlineData(Trigger.Submit)]
    [InlineData(Trigger.Command)]
    [InlineData(Trigger.ToolCall)]
    [InlineData(Trigger.Stop)]
    [InlineData(Trigger.Error)]
    [InlineData(Trigger.Unrecoverable)]
    [InlineData(Trigger.None)]
    public void Should_Transition_From_EvaluateResponse_State_Expect_No_Exception(Trigger trigger)
    {
        // Arrange.
        var agent = new Agent();
        ArrangeState(agent, Trigger.Submit, Trigger.None, Trigger.None);

        // Act & Assert.
        if (trigger == Trigger.None || trigger == Trigger.ToolCall || trigger == Trigger.Stop)
        {
            agent.Transition(trigger);
        }
        else
        {
            Assert.Throws<TransitionException>(() => agent.Transition(trigger));
        }
    }

    [Theory]
    [InlineData(Trigger.Submit)]
    [InlineData(Trigger.Command)]
    [InlineData(Trigger.ToolCall)]
    [InlineData(Trigger.Stop)]
    [InlineData(Trigger.Error)]
    [InlineData(Trigger.Unrecoverable)]
    [InlineData(Trigger.None)]
    public void Should_Transition_From_ExecuteTool_State_Expect_No_Exception(Trigger trigger)
    {
        // Arrange.
        var agent = new Agent();
        ArrangeState(agent, Trigger.Submit, Trigger.None, Trigger.None, Trigger.ToolCall);

        // Act & Assert.
        if (trigger == Trigger.None || trigger == Trigger.Error)
        {
            agent.Transition(trigger);
        }
        else
        {
            Assert.Throws<TransitionException>(() => agent.Transition(trigger));
        }
    }

    [Theory]
    [InlineData(Trigger.Submit)]
    [InlineData(Trigger.Command)]
    [InlineData(Trigger.ToolCall)]
    [InlineData(Trigger.Stop)]
    [InlineData(Trigger.Error)]
    [InlineData(Trigger.Unrecoverable)]
    [InlineData(Trigger.None)]
    public void Should_Transition_From_HandleError_State_Expect_No_Exception(Trigger trigger)
    {
        // Arrange.
        var agent = new Agent();
        ArrangeState(agent, Trigger.Submit, Trigger.Error);

        // Act & Assert.
        if (trigger == Trigger.None || trigger == Trigger.Unrecoverable)
        {
            agent.Transition(trigger);
        }
        else
        {
            Assert.Throws<TransitionException>(() => agent.Transition(trigger));
        }
    }

    [Theory]
    [InlineData(Trigger.Submit)]
    [InlineData(Trigger.Command)]
    [InlineData(Trigger.ToolCall)]
    [InlineData(Trigger.Stop)]
    [InlineData(Trigger.Error)]
    [InlineData(Trigger.Unrecoverable)]
    [InlineData(Trigger.None)]
    public void Should_Transition_From_CleanUp_State_Expect_No_Exception(Trigger trigger)
    {
        // Arrange.
        var agent = new Agent();
        ArrangeState(agent, Trigger.Submit, Trigger.Command, Trigger.None);

        // Act & Assert.
        if (trigger == Trigger.None || trigger == Trigger.Error)
        {
            agent.Transition(trigger);
        }
        else
        {
            Assert.Throws<TransitionException>(() => agent.Transition(trigger));
        }
    }
}