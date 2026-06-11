using Microsoft.Extensions.Logging;

namespace TinyAgent.Tests.AgentExecution;

public class PanicHandlerTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public async Task HandleAsync_When_RecoverableError_Should_Return_RebootRequested()
    {
        // Arrange.
        string reason = _fixture.Create<string>();
        ErrorOccurred error = new(reason, IsRecoverable: true);

        Mock<ILogger<PanicHandler>> loggerMock = new();

        PanicHandler handler = new(loggerMock.Object);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act.
        IMessage result = await handler.HandleAsync(error, cancellationToken);

        // Assert.
        Assert.IsType<RebootRequested>(result);
    }

    [Fact]
    public async Task HandleAsync_When_NonRecoverableError_Should_Return_ShutdownRequested()
    {
        // Arrange.
        string reason = _fixture.Create<string>();
        ErrorOccurred error = new(reason, IsRecoverable: false);

        Mock<ILogger<PanicHandler>> loggerMock = new();

        PanicHandler handler = new(loggerMock.Object);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act.
        IMessage result = await handler.HandleAsync(error, cancellationToken);

        // Assert.
        Assert.IsType<ShutdownRequested>(result);
    }

    [Fact]
    public async Task HandleAsync_When_InvalidMessage_Should_Return_ErrorOccurred()
    {
        // Arrange.
        Mock<ILogger<PanicHandler>> loggerMock = new();

        PanicHandler handler = new(loggerMock.Object);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act.
        IMessage result = await handler.HandleAsync(new Initial(), cancellationToken);

        // Assert.
        Assert.IsType<ErrorOccurred>(result);
        var errorOccurred = (ErrorOccurred)result;
        Assert.False(errorOccurred.IsRecoverable);
    }
}

