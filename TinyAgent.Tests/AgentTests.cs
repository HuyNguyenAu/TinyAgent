using AutoFixture;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace TinyAgent.Tests;

public class AgentTests
{
    private readonly Fixture _fixture = new();

    #region Helpers

    private static void ArrangeState(Agent agent, params IMessage[] path)
    {
        foreach (IMessage message in path)
        {
            agent.Trigger(message);
        }
    }

    private List<IMessage> MessageFixtures()
    {
        return
        [
            _fixture.Create<UserInputMessage>(),
            _fixture.Create<PromptRequestMessage>(),
            _fixture.Create<CommandRequestMessage>(),
            _fixture.Create<CommandExecutionCompletedMessage>(),
            _fixture.Create<ToolInvocationMessage>(),
            _fixture.Create<ToolInvocationResultMessage>(),
            _fixture.Create<ToolInvocationErrorMessage>(),
            _fixture.Create<RetryMessage>(),
            _fixture.Create<AbortMessage>(),
            _fixture.Create<AbortMessage>(),
            _fixture.Create<GenerationCompletedMessage>(),
            _fixture.Create<CommandErrorMessage>(),
            _fixture.Create<RebootMessage>(),
            _fixture.Create<ShutdownMessage>(),
        ];
    }

    private static void AssertTriggerException(IAgent agent, IMessage message)
    {
        try
        {
            agent.Trigger(message);
        }
        catch (Exception ex)
        {
            _ = Assert.IsType<MessageProcessingException>(ex);
            _ = Assert.IsType<InvalidStateTransitionException>(ex.InnerException);
        }
    }

    #endregion

    #region Idle State

    [Fact]
    public void Trigger_When_From_Idle_State_With_InputMessage_Should_Transition_To_ParseInput()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger<Agent>> loggerMock = new();
            Agent agent = new(loggerMock.Object);

            // Act & Assert.
            if (message.GetType().Name == nameof(UserInputMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.ParseInput, agent.CurrentState);
            }
            else
            {
                AssertTriggerException(agent, message);
            }
        }
    }

    #endregion

    #region ParseInput State

    [Fact]
    public void Trigger_When_From_ParseInput_State_Should_Transition_To_Generate_On_PromptMessage_Or_To_ExecuteCommand_On_CommandMessage()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger<Agent>> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<UserInputMessage>());

            // Act & Assert.
            if (message.GetType().Name == nameof(PromptRequestMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.Generate, agent.CurrentState);
            }
            else if (message.GetType().Name == nameof(CommandRequestMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.ExecuteCommand, agent.CurrentState);
            }
            else
            {
                AssertTriggerException(agent, message);
            }
        }
    }

    #endregion

    #region ExecuteCommand State

    [Fact]
    public void Trigger_When_From_ExecuteCommand_State_Should_Transition_To_Idle_On_CommandCompleted_Or_To_Panic_On_SystemException()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger<Agent>> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<UserInputMessage>(), _fixture.Create<CommandRequestMessage>());

            // Act & Assert.
            if (message.GetType().Name == nameof(CommandExecutionCompletedMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.Idle, agent.CurrentState);
            }
            else if (message.GetType().Name == nameof(CommandErrorMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.Panic, agent.CurrentState);
            }
            else
            {
                AssertTriggerException(agent, message);
            }
        }
    }

    #endregion

    #region Generate State

    [Fact]
    public void Trigger_When_From_Generate_State_Should_Transition_To_InvokeTool_On_ToolCall_Or_To_Idle_On_GenerationCompleted()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger<Agent>> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<UserInputMessage>(), _fixture.Create<PromptRequestMessage>());

            // Act & Assert.
            if (message.GetType().Name == nameof(ToolInvocationMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.InvokeTool, agent.CurrentState);
            }
            else if (message.GetType().Name == nameof(GenerationCompletedMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.Idle, agent.CurrentState);
            }
            else
            {
                AssertTriggerException(agent, message);
            }
        }
    }

    #endregion

    #region InvokeTool State

    [Fact]
    public void Trigger_When_From_InvokeTool_State_Should_Transition_To_Generate_On_ToolInvocationResult()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger<Agent>> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<UserInputMessage>(), _fixture.Create<PromptRequestMessage>(), _fixture.Create<ToolInvocationMessage>());

            // Act & Assert.
            if (message.GetType().Name == nameof(ToolInvocationResultMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.Generate, agent.CurrentState);
            }
            else
            {
                AssertTriggerException(agent, message);
            }
        }
    }

    #endregion

    #region HandleError State

    [Fact]
    public void Trigger_When_From_HandleError_State_Should_Transition_To_Generate_On_Retry_Or_To_Idle_On_Abort()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger<Agent>> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<UserInputMessage>(), _fixture.Create<PromptRequestMessage>(), _fixture.Create<ToolInvocationMessage>(), _fixture.Create<ToolInvocationErrorMessage>());

            // Act & Assert.
            if (message.GetType().Name == nameof(RetryMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.Generate, agent.CurrentState);
            }
            else if (message.GetType().Name == nameof(AbortMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.Idle, agent.CurrentState);
            }
            else
            {
                AssertTriggerException(agent, message);
            }
        }
    }

    #endregion

    #region Panic State

    [Fact]
    public void Trigger_When_From_Panic_State_Should_Transition_To_Idle_On_Reboot_Or_To_Terminated_On_Shutdown()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger<Agent>> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<UserInputMessage>(), _fixture.Create<CommandRequestMessage>(), _fixture.Create<CommandErrorMessage>());

            // Act & Assert.
            if (message.GetType().Name == nameof(RebootMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.Idle, agent.CurrentState);
            }
            else if (message.GetType().Name == nameof(ShutdownMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.Terminated, agent.CurrentState);
            }
            else
            {
                AssertTriggerException(agent, message);
            }
        }
    }

    #endregion

    #region Terminated State

    [Fact]
    public void Trigger_When_From_Terminated_State_Should_Remain_Terminated()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger<Agent>> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<UserInputMessage>(), _fixture.Create<CommandRequestMessage>(), _fixture.Create<CommandErrorMessage>(), _fixture.Create<ShutdownMessage>());

            // Act.
            agent.Trigger(message);

            // Assert.
            Assert.Equal(State.Terminated, agent.CurrentState);
        }
    }

    #endregion
}