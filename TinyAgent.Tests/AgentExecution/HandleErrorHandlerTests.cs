namespace TinyAgent.Tests.AgentExecution;

public class HandleErrorHandlerTests
{
    [Fact]
    public async Task HandleAsync_When_RetryAllowed_Should_Return_RetryRequested()
    {
        // Arrange
        Mock<IToolRetryTracker> retryTrackerMock = new();
        retryTrackerMock.Setup(t => t.ShouldRetry(It.IsAny<string>())).Returns(true);
        
        HandleErrorHandler handler = new(retryTrackerMock.Object);

        ToolExecutionFailed errorMessage = new("id", "name", "error");
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act
        IMessage result = await handler.HandleAsync(errorMessage, cancellationToken);

        // Assert
        Assert.IsType<RetryRequested>(result);
        RetryRequested retryRequested = (RetryRequested)result;
        Assert.Equal("id", retryRequested.ToolId);
        retryTrackerMock.Verify(t => t.RecordFailure("name"), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_When_RetryLimitReached_Should_Return_AbortRequested()
    {
        // Arrange
        Mock<IToolRetryTracker> retryTrackerMock = new();
        retryTrackerMock.Setup(t => t.ShouldRetry(It.IsAny<string>())).Returns(false);
        
        HandleErrorHandler handler = new(retryTrackerMock.Object);

        ToolExecutionFailed errorMessage = new("id", "name", "error");
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act
        IMessage result = await handler.HandleAsync(errorMessage, cancellationToken);

        // Assert
        Assert.IsType<AbortRequested>(result);
        retryTrackerMock.Verify(t => t.Reset("name"), Times.Once);
    }
}

