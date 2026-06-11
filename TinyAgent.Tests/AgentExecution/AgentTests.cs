namespace TinyAgent.Tests.AgentExecution;

public class AgentTests
{
    private readonly Fixture _fixture = new();

    private static Agent CreateAgent(params IHandler[] handlers)
    {
        return new Agent(handlers);
    }

    #region Lifecycle & Transitions

    [Fact]
    public async Task HandleAsync_From_Idle_When_UserInputReceived_Should_Transition_To_Parse()
    {
        // Arrange.
        UserInputReceived input = _fixture.Create<UserInputReceived>();
        IMessage resultEvent = new CommandRequested("quit", string.Empty);

        Mock<IHandler> idleHandlerMock = new();
        idleHandlerMock.Setup(h => h.State).Returns(AgentState.Idle);
        idleHandlerMock.Setup(h => h.HandleAsync(It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(input);

        Mock<IHandler> parseHandlerMock = new();
        parseHandlerMock.Setup(h => h.State).Returns(AgentState.Parse);
        parseHandlerMock.Setup(h => h.HandleAsync(It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(resultEvent);

        Agent agent = CreateAgent(idleHandlerMock.Object, parseHandlerMock.Object);

        // Act.
        IMessage result = await agent.HandleAsync(new Initial(), TestContext.Current.CancellationToken);

        // Assert.
        Assert.Equal(AgentState.Parse, agent.CurrentState);
        Assert.Equal(input, result);
    }

    [Fact]
    public async Task HandleAsync_When_No_Transition_Found_Should_Throw_InvalidOperationException()
    {
        // Arrange.
        Mock<IHandler> idleHandlerMock = new();
        idleHandlerMock.Setup(h => h.State).Returns(AgentState.Idle);
        idleHandlerMock.Setup(h => h.HandleAsync(It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ShutdownRequested()); // ShutdownRequested is not a valid transition from Idle

        Agent agent = CreateAgent(idleHandlerMock.Object);

        // Act & Assert.
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await agent.HandleAsync(new Initial(), TestContext.Current.CancellationToken));
    }

    #endregion

    #region Error Handling

    [Fact]
    public async Task HandleAsync_When_No_Handler_Found_Should_Throw_InvalidOperationException()
    {
        // Arrange.
        Agent agent = CreateAgent(); // No handlers

        // Act & Assert.
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await agent.HandleAsync(new Initial(), TestContext.Current.CancellationToken));
    }

    #endregion
}

