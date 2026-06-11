namespace TinyAgent.Tests.AgentExecution;

public class ExecuteCommandHandlerTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public async Task HandleAsync_When_NewCommand_Should_Return_SessionClearRequested()
    {
        // Arrange.
        ExecuteCommandHandler handler = new();

        CommandRequested commandMessage = new(Command.New, string.Empty);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act.
        IMessage result = await handler.HandleAsync(commandMessage, cancellationToken);

        // Assert.
        Assert.IsType<SessionClearRequested>(result);
    }

    [Fact]
    public async Task HandleAsync_When_QuitCommand_Should_Return_ShutdownRequested()
    {
        // Arrange.
        ExecuteCommandHandler handler = new();

        CommandRequested commandMessage = new(Command.Quit, string.Empty);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act.
        IMessage result = await handler.HandleAsync(commandMessage, cancellationToken);

        // Assert.
        Assert.IsType<ShutdownRequested>(result);
    }

    [Fact]
    public async Task HandleAsync_When_UnknownCommand_Should_Return_ErrorOccurred()
    {
        // Arrange.
        ExecuteCommandHandler handler = new();

        CommandRequested commandMessage = new(_fixture.Create<string>(), string.Empty);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act.
        IMessage result = await handler.HandleAsync(commandMessage, cancellationToken);

        // Assert.
        Assert.IsType<ErrorOccurred>(result);
        var errorOccurred = (ErrorOccurred)result;
        Assert.True(errorOccurred.IsRecoverable);
    }

    [Fact]
    public async Task HandleAsync_When_NotCommandRequested_Should_Return_ErrorOccurred()
    {
        // Arrange.
        ExecuteCommandHandler handler = new();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act
        IMessage result = await handler.HandleAsync(new Initial(), cancellationToken);

        // Assert.
        Assert.IsType<ErrorOccurred>(result);
        var errorOccurred = (ErrorOccurred)result;
        Assert.False(errorOccurred.IsRecoverable);
    }
}

