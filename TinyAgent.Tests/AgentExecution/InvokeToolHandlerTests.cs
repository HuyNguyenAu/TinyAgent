namespace TinyAgent.Tests.AgentExecution;

public class InvokeToolHandlerTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public async Task HandleAsync_When_MessageIsNotToolExecutionRequested_Should_Return_ErrorOccurred()
    {
        // Arrange.
        Mock<IToolCatalog> toolCatalogMock = new();
        Mock<IPublisher> publisherMock = new();
        Mock<IToolRetryTracker> retryTrackerMock = new();
        InvokeToolHandler handler = new(toolCatalogMock.Object, publisherMock.Object, retryTrackerMock.Object);
        IMessage invalidMessage = new Mock<IMessage>().Object;

        // Act
        IMessage result = await handler.HandleAsync(invalidMessage, TestContext.Current.CancellationToken);

        // Assert
        Assert.IsType<ErrorOccurred>(result);
        var errorOccurred = (ErrorOccurred)result;
        Assert.False(errorOccurred.IsRecoverable);
    }

    [Fact]
    public async Task HandleAsync_When_ToolExists_Should_ExecuteToolAndReturnCompleted()
    {
        // Arrange
        string toolName = _fixture.Create<string>();
        string toolId = _fixture.Create<string>();
        string arguments = _fixture.Create<string>();
        string toolContent = _fixture.Create<string>();
        string invocationMessage = _fixture.Create<string>();

        Mock<ITool> toolMock = new();
        toolMock.Setup(tool => tool.ExecuteAsync(arguments, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ToolResult(true, toolContent));
        toolMock.Setup(tool => tool.GetInvocationMessage(arguments)).Returns(invocationMessage);

        Mock<IToolCatalog> toolCatalogMock = new();
        toolCatalogMock.Setup(catalog => catalog.GetTool(toolName)).Returns(toolMock.Object);

        Mock<IPublisher> publisherMock = new();
        Mock<IToolRetryTracker> retryTrackerMock = new();
        InvokeToolHandler handler = new(toolCatalogMock.Object, publisherMock.Object, retryTrackerMock.Object);

        ToolExecutionRequested invocationMessageObj = new(toolId, toolName, arguments, _fixture.Create<string>());

        // Act.
        IMessage result = await handler.HandleAsync(invocationMessageObj, TestContext.Current.CancellationToken);

        // Assert.
        ToolExecutionCompleted resultMsg = Assert.IsType<ToolExecutionCompleted>(result);

        Assert.Equal(toolId, resultMsg.ToolId);
        Assert.Equal(toolName, resultMsg.ToolName);
        Assert.Equal(toolContent, resultMsg.Result);

        publisherMock.Verify(p => p.Publish(It.Is<ToolExecutionStarted>(e => e.Content == invocationMessage)), Times.Once);
        retryTrackerMock.Verify(t => t.Reset(toolName), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_When_ToolDoesNotExist_Should_ReturnFailed()
    {
        // Arrange
        string toolName = _fixture.Create<string>();
        string toolId = _fixture.Create<string>();

        Mock<IToolCatalog> toolCatalogMock = new();
        toolCatalogMock.Setup(catalog => catalog.GetTool(toolName)).Returns((ITool?)null);

        Mock<IPublisher> publisherMock = new();
        Mock<IToolRetryTracker> retryTrackerMock = new();
        InvokeToolHandler handler = new(toolCatalogMock.Object, publisherMock.Object, retryTrackerMock.Object);

        ToolExecutionRequested invocationMessage = new(toolId, toolName, _fixture.Create<string>(), _fixture.Create<string>());

        // Act.
        IMessage result = await handler.HandleAsync(invocationMessage, TestContext.Current.CancellationToken);

        // Assert.
        ToolExecutionFailed errorMsg = Assert.IsType<ToolExecutionFailed>(result);

        Assert.Equal(toolId, errorMsg.ToolId);
        Assert.Contains("not found", errorMsg.Reason);
    }

    [Fact]
    public async Task HandleAsync_When_ToolThrows_Should_ReturnFailed()
    {
        // Arrange.
        string toolName = _fixture.Create<string>();
        string toolId = _fixture.Create<string>();
        string exceptionMessage = _fixture.Create<string>();

        Mock<ITool> toolMock = new();
        toolMock.Setup(tool => tool.ExecuteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ThrowsAsync(new Exception(exceptionMessage));
        toolMock.Setup(tool => tool.GetInvocationMessage(It.IsAny<string>())).Returns("invoking...");

        Mock<IToolCatalog> toolCatalogMock = new();
        toolCatalogMock.Setup(catalog => catalog.GetTool(toolName)).Returns(toolMock.Object);

        Mock<IPublisher> publisherMock = new();
        Mock<IToolRetryTracker> retryTrackerMock = new();
        InvokeToolHandler handler = new(toolCatalogMock.Object, publisherMock.Object, retryTrackerMock.Object);

        ToolExecutionRequested invocationMessage = new(toolId, toolName, _fixture.Create<string>(), _fixture.Create<string>());

        // Act.
        IMessage result = await handler.HandleAsync(invocationMessage, TestContext.Current.CancellationToken);

        // Assert.
        ToolExecutionFailed errorMsg = Assert.IsType<ToolExecutionFailed>(result);
        Assert.Equal(toolId, errorMsg.ToolId);
        Assert.Equal("Failed to execute tool.", errorMsg.Reason);
        Assert.Equal(exceptionMessage, errorMsg.Exception?.Message);
    }

    [Fact]
    public async Task HandleAsync_When_ReloadTools_Should_CallDiscoverToolsAsync()
    {
        // Arrange
        string toolName = "reload_tools";
        string toolId = _fixture.Create<string>();

        Mock<ITool> toolMock = new();
        toolMock.Setup(tool => tool.ExecuteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ToolResult(true, "Reloading...", RequestReload: true));
        toolMock.Setup(tool => tool.GetInvocationMessage(It.IsAny<string>())).Returns("invoking...");

        Mock<IToolCatalog> toolCatalogMock = new();
        toolCatalogMock.Setup(catalog => catalog.GetTool(toolName)).Returns(toolMock.Object);

        Mock<IPublisher> publisherMock = new();
        Mock<IToolRetryTracker> retryTrackerMock = new();
        InvokeToolHandler handler = new(toolCatalogMock.Object, publisherMock.Object, retryTrackerMock.Object);

        ToolExecutionRequested invocationMessage = new(toolId, toolName, _fixture.Create<string>(), _fixture.Create<string>());

        // Act.
        IMessage result = await handler.HandleAsync(invocationMessage, TestContext.Current.CancellationToken);

        // Assert.
        Assert.IsType<ToolExecutionCompleted>(result);
        toolCatalogMock.Verify(catalog => catalog.DiscoverToolsAsync(It.IsAny<CancellationToken>()), Times.Once);
        retryTrackerMock.Verify(t => t.Reset(toolName), Times.Once);
    }
}

