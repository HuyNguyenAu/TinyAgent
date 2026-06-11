namespace TinyAgent.Tests.AgentExecution;

public class IdleHandlerTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public async Task HandleAsync_When_Called_Should_Return_UserInputReceived_From_Terminal()
    {
        // Arrange.
        string expectedInput = _fixture.Create<string>();

        Mock<ITerminal> terminalMock = new();
        terminalMock.Setup(service => service.GetUserInputAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedInput);

        IdleHandler handler = new(terminalMock.Object);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act.
        IMessage result = await handler.HandleAsync(new Initial(), cancellationToken);

        // Assert.
        UserInputReceived userInputMessage = Assert.IsType<UserInputReceived>(result);
        Assert.Equal(expectedInput, userInputMessage.Content);

        terminalMock.Verify(services => services.GetUserInputAsync(cancellationToken), Times.Once);
        terminalMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_When_Cancelled_Should_Throw_OperationCanceledException()
    {
        // Arrange.
        Mock<ITerminal> terminalMock = new();
        terminalMock.Setup(service => service.GetUserInputAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        IdleHandler handler = new(terminalMock.Object);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(async () => await handler.HandleAsync(new Initial(), cancellationToken));
    }
}

