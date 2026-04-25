using AutoFixture;
using Microsoft.Extensions.Logging;
using Moq;
using TinyAgent.Core;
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
            _fixture.Create<InputMessage>(),
            _fixture.Create<PromptMessage>(),
            _fixture.Create<CommandMessage>(),
            _fixture.Create<CommandCompletedMessage>(),
            _fixture.Create<ExtensionCallMessage>(),
            _fixture.Create<ExtensionResultMessage>(),
            _fixture.Create<ExtensionErrorMessage>(),
            _fixture.Create<RetryMessage>(),
            _fixture.Create<AbortMessage>(),
            _fixture.Create<AbortMessage>(),
            _fixture.Create<GenerationCompletedMessage>(),
            _fixture.Create<ResetMessage>(),
            _fixture.Create<SystemExceptionMessage>(),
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
        catch (Exception e)
        {
            Assert.IsType<TriggerException>(e);
            Assert.IsType<TransitionException>(e.InnerException);
        }
    }

    #endregion

    [Fact]
    public void Trigger_When_From_Idle_State_With_InputMessage_Should_Transition_To_ParseInput()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger<Agent>> loggerMock = new();
            Agent agent = new(loggerMock.Object);

            // Act & Assert.
            if (message.GetType().Name == nameof(InputMessage))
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

    [Fact]
    public void Trigger_When_From_ParseInput_State_Should_Transition_To_Generate_On_PromptMessage_Or_To_ExecuteCommand_On_CommandMessage()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger<Agent>> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<InputMessage>());

            // Act & Assert.
            if (message.GetType().Name == nameof(PromptMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.Generate, agent.CurrentState);
            }
            else if (message.GetType().Name == nameof(CommandMessage))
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

    [Fact]
    public void Trigger_When_From_ExecuteCommand_State_Should_Transition_To_Idle_On_CommandCompleted_Or_To_Panic_On_SystemException()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger<Agent>> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<InputMessage>(), _fixture.Create<CommandMessage>());

            // Act & Assert.
            if (message.GetType().Name == nameof(CommandCompletedMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.Idle, agent.CurrentState);
            }
            else if (message.GetType().Name == nameof(SystemExceptionMessage))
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

    [Fact]
    public void Trigger_When_From_Generate_State_Should_Transition_To_InvokeExtension_On_ToolCall_Or_To_Idle_On_GenerationCompleted()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger<Agent>> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<InputMessage>(), _fixture.Create<PromptMessage>());

            // Act & Assert.
            if (message.GetType().Name == nameof(ExtensionCallMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.InvokeExtension, agent.CurrentState);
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

    [Fact]
    public void Trigger_When_From_InvokeExtension_State_Should_Transition_To_Generate_On_ExtensionResult()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger<Agent>> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<InputMessage>(), _fixture.Create<PromptMessage>(), _fixture.Create<ExtensionCallMessage>());

            // Act & Assert.
            if (message.GetType().Name == nameof(ExtensionResultMessage))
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

    [Fact]
    public void Trigger_When_From_HandleError_State_Should_Transition_To_Generate_On_Retry_Or_To_Idle_On_Abort()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger<Agent>> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<InputMessage>(), _fixture.Create<PromptMessage>(), _fixture.Create<ExtensionCallMessage>(), _fixture.Create<ExtensionErrorMessage>());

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

    [Fact]
    public void Trigger_When_From_Panic_State_Should_Transition_To_Idle_On_Reboot_Or_To_Terminated_On_Shutdown()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger<Agent>> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<InputMessage>(), _fixture.Create<CommandMessage>(), _fixture.Create<SystemExceptionMessage>());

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

    [Fact]
    public void Trigger_When_From_Terminated_State_Should_Remain_Terminated()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger<Agent>> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<InputMessage>(), _fixture.Create<CommandMessage>(), _fixture.Create<SystemExceptionMessage>(), _fixture.Create<ShutdownMessage>());

            // Act.
            agent.Trigger(message);

            // Assert.
            Assert.Equal(State.Terminated, agent.CurrentState);
        }
    }
}