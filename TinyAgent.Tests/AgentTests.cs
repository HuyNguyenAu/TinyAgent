using AutoFixture;
using Moq;
using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class AgentTests
{
    private readonly Fixture _fixture = new();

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
            _fixture.Create<InputReceivedMessage>(),
            _fixture.Create<CommandReceivedMessage>(),
            _fixture.Create<PromptReceivedMessage>(),
            _fixture.Create<ExtensionCallMessage>(),
            _fixture.Create<ExtensionResultMessage>(),
            _fixture.Create<FinalOutputMessageReceived>(),
            _fixture.Create<OperationSucceededMessage>(),
            _fixture.Create<OperationFailedMessage>(),
            _fixture.Create<RetryRequestedMessage>(),
            _fixture.Create<AbortRequestedMessage>(),
            _fixture.Create<ResetRequestedMessage>(),
            _fixture.Create<CriticalFailureMessage>()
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

    [Fact]
    public void Agent_Trigger_Should_Transition_From_Idle_State()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger> loggerMock = new();
            Agent agent = new(loggerMock.Object);

            // Act & Assert.
            if (message.Type == nameof(InputReceivedMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.ParseInput, agent.CurrentState.Identity);
            }
            else
            {
                AssertTriggerException(agent, message);
            }
        }
    }

    [Fact]
    public void Agent_Trigger_Should_Transition_From_ParseInput_State()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<InputReceivedMessage>());

            // Act & Assert.
            if (message.Type == nameof(CommandReceivedMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.ExecuteCommand, agent.CurrentState.Identity);
            }
            else if (message.Type == nameof(PromptReceivedMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.Generate, agent.CurrentState.Identity);
            }
            else
            {
                AssertTriggerException(agent, message);
            }
        }
    }

    [Fact]
    public void Agent_Trigger_Should_Transition_From_ExecuteCommand_State()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<InputReceivedMessage>(), _fixture.Create<CommandReceivedMessage>());

            // Act & Assert.
            if (message.Type == nameof(OperationSucceededMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.CleanUp, agent.CurrentState.Identity);
            }
            else if (message.Type == nameof(OperationFailedMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.HandleError, agent.CurrentState.Identity);
            }
            else
            {
                AssertTriggerException(agent, message);
            }
        }
    }

    [Fact]
    public void Agent_Trigger_Should_Transition_From_Generate_State()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<InputReceivedMessage>(), _fixture.Create<PromptReceivedMessage>());

            // Act & Assert.
            if (message.Type == nameof(ExtensionCallMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.InvokeExtension, agent.CurrentState.Identity);
            }
            else if (message.Type == nameof(FinalOutputMessageReceived))
            {
                agent.Trigger(message);

                Assert.Equal(State.CleanUp, agent.CurrentState.Identity);
            }
            else
            {
                AssertTriggerException(agent, message);
            }
        }
    }

    [Fact]
    public void Agent_Trigger_Should_Transition_From_ExecuteTool_State()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<InputReceivedMessage>(), _fixture.Create<PromptReceivedMessage>(), _fixture.Create<ExtensionCallMessage>());

            // Act & Assert.
            if (message.Type == nameof(ExtensionResultMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.Generate, agent.CurrentState.Identity);
            }
            else
            {
                AssertTriggerException(agent, message);
            }
        }
    }

    [Fact]
    public void Agent_Trigger_Should_Transition_From_HandleError_State()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<InputReceivedMessage>(), _fixture.Create<PromptReceivedMessage>(), _fixture.Create<OperationFailedMessage>());

            // Act & Assert.
            if (message.Type == nameof(RetryRequestedMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.Generate, agent.CurrentState.Identity);
            }
            else if (message.Type == nameof(AbortRequestedMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.CleanUp, agent.CurrentState.Identity);
            }
            else
            {
                AssertTriggerException(agent, message);
            }
        }
    }

    [Fact]
    public void Agent_Trigger_Should_Transition_From_CleanUp_State()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<InputReceivedMessage>(), _fixture.Create<CommandReceivedMessage>(), _fixture.Create<OperationSucceededMessage>());

            // Act & Assert.
            if (message.Type == nameof(ResetRequestedMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.Idle, agent.CurrentState.Identity);
            }
            else if (message.Type == nameof(CriticalFailureMessage))
            {
                agent.Trigger(message);

                Assert.Equal(State.Panic, agent.CurrentState.Identity);
            }
            else
            {
                AssertTriggerException(agent, message);
            }
        }
    }

    [Fact]
    public void Agent_Trigger_Should_Remain_In_Panic_State()
    {
        foreach (IMessage message in MessageFixtures())
        {
            // Arrange.
            Mock<ILogger> loggerMock = new();
            Agent agent = new(loggerMock.Object);
            ArrangeState(agent, _fixture.Create<InputReceivedMessage>(), _fixture.Create<CommandReceivedMessage>(), _fixture.Create<OperationSucceededMessage>(), _fixture.Create<CriticalFailureMessage>());

            // Act.
            agent.Trigger(message);

            // Assert.
            Assert.Equal(State.Panic, agent.CurrentState.Identity);
        }
    }
}