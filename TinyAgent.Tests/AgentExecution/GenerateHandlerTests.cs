namespace TinyAgent.Tests.AgentExecution;

public class GenerateHandlerTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public async Task HandleAsync_When_NoToolCall_Should_Return_GenerationCompleted()
    {
        // Arrange.
        string normalContent = "Hello! How can I help you today?";
        OpenAIGenerationCompleted finalMessage = new(normalContent, "stop");

        Mock<IOpenAIProvider> openAIProviderMock = new();
        openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(new IMessage[] { finalMessage }.ToAsyncEnumerable());

        Mock<IPublisher> publisherMock = new();

        GenerateHandler handler = new(openAIProviderMock.Object, publisherMock.Object);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        PromptRequested promptMessage = new(_fixture.Create<string>());

        // Act.
        IMessage result = await handler.HandleAsync(promptMessage, cancellationToken);

        // Assert.
        Assert.IsType<GenerationCompleted>(result);
        var generationCompleted = (GenerationCompleted)result;
        Assert.Equal(normalContent, generationCompleted.Content);

        publisherMock.Verify(p => p.Publish(finalMessage), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_When_ToolCall_Should_Return_ToolExecutionRequested()
    {
        // Arrange.
        string toolName = "search";
        string toolArgs = "{\"query\": \"test\"}";
        OpenAIToolCallRequested toolCall = new("1", toolName, toolArgs, "I will search.");
        OpenAIGenerationCompleted finalMessage = new(null, "tool_calls");

        Mock<IOpenAIProvider> openAIProviderMock = new();
        openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(new IMessage[] { toolCall, finalMessage }.ToAsyncEnumerable());

        Mock<IPublisher> publisherMock = new();

        GenerateHandler handler = new(openAIProviderMock.Object, publisherMock.Object);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        PromptRequested promptMessage = new(_fixture.Create<string>());

        // Act.
        IMessage result = await handler.HandleAsync(promptMessage, cancellationToken);

        // Assert.
        Assert.IsType<ToolExecutionRequested>(result);
        var toolExecutionRequested = (ToolExecutionRequested)result;
        Assert.Equal(toolName, toolExecutionRequested.ToolName);
        Assert.Equal(toolArgs, toolExecutionRequested.Arguments);
        Assert.Equal("I will search.", toolExecutionRequested.Content);
    }

    [Fact]
    public async Task HandleAsync_When_ParallelToolCalls_Should_Return_Them_Sequentially()
    {
        // Arrange.
        OpenAIToolCallRequested toolCall1 = new("1", "tool1", "{}", "Text1");
        OpenAIToolCallRequested toolCall2 = new("2", "tool2", "{}", "Text2");
        OpenAIGenerationCompleted finalMessage = new(null, "tool_calls");

        Mock<IOpenAIProvider> openAIProviderMock = new();
        openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(new IMessage[] { toolCall1, toolCall2, finalMessage }.ToAsyncEnumerable());

        Mock<IPublisher> publisherMock = new();

        GenerateHandler handler = new(openAIProviderMock.Object, publisherMock.Object);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act 1: Initial Prompt.
        IMessage result1 = await handler.HandleAsync(new PromptRequested("test"), cancellationToken);

        // Assert 1: Should return tool 1.
        Assert.IsType<ToolExecutionRequested>(result1);
        Assert.Equal("tool1", ((ToolExecutionRequested)result1).ToolName);

        // Act 2: Tool 1 completed.
        IMessage result2 = await handler.HandleAsync(new ToolExecutionCompleted("1", "tool1", "res1"), cancellationToken);

        // Assert 2: Should return tool 2 (from queue, NO OpenAI call).
        Assert.IsType<ToolExecutionRequested>(result2);
        Assert.Equal("tool2", ((ToolExecutionRequested)result2).ToolName);

        // Act 3: Tool 2 completed.
        openAIProviderMock.Setup(provider => provider.StreamPromptAsync(null, It.IsAny<CancellationToken>()))
            .Returns(new IMessage[] { new OpenAIGenerationCompleted("Final", "stop") }.ToAsyncEnumerable());

        IMessage result3 = await handler.HandleAsync(new ToolExecutionCompleted("2", "tool2", "res2"), cancellationToken);

        // Assert 3: Queue empty, should call OpenAI and return final generation.
        Assert.IsType<GenerationCompleted>(result3);
        Assert.Equal("Final", ((GenerationCompleted)result3).Content);
        
        openAIProviderMock.Verify(p => p.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}

