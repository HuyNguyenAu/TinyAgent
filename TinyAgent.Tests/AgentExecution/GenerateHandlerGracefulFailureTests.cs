using System.Text;
using AutoFixture;
using Moq;
using TinyAgent.Core.AgentExecution.Handlers;
using TinyAgent.Core.Messaging;
using TinyAgent.Core.OpenAI;

namespace TinyAgent.Tests.AgentExecution;

public class GenerateHandlerGracefulFailureTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public async Task HandleAsync_When_StreamEndsAbruptlyWithText_Should_Salvage_Content()
    {
        // Arrange.
        Mock<IOpenAIProvider> openAIProviderMock = new();
        string partialContent = "This is some partial text...";
        // Stream only yields text, but no OpenAIGenerationCompleted
        openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(new IMessage[] { new OpenAITextYielded(partialContent) }.ToAsyncEnumerable());

        Mock<IPublisher> publisherMock = new();

        GenerateHandler handler = new(openAIProviderMock.Object, publisherMock.Object);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        PromptRequested promptMessage = new("test");

        // Act.
        IMessage result = await handler.HandleAsync(promptMessage, cancellationToken);

        // Assert.
        // Currently this fails and returns ErrorOccurred. We want it to return GenerationCompleted.
        Assert.IsType<GenerationCompleted>(result);
        var generationCompleted = (GenerationCompleted)result;
        Assert.Equal(partialContent, generationCompleted.Content);
    }

    [Fact]
    public async Task HandleAsync_When_StreamEndsAbruptlyWithToolCall_Should_Salvage_ToolCall()
    {
        // Arrange.
        string toolName = "search";
        string toolArgs = "{\"query\": \"test\"}";
        OpenAIToolCallRequested toolCall = new("1", toolName, toolArgs, "I will search.");
        
        Mock<IOpenAIProvider> openAIProviderMock = new();
        // Real OpenAIProvider behavior: yields tool call but NOT OpenAIGenerationCompleted for FinishReason.ToolCalls (currently)
        openAIProviderMock.Setup(provider => provider.StreamPromptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(new IMessage[] { toolCall }.ToAsyncEnumerable());

        Mock<IPublisher> publisherMock = new();

        GenerateHandler handler = new(openAIProviderMock.Object, publisherMock.Object);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        PromptRequested promptMessage = new("test");

        // Act.
        IMessage result = await handler.HandleAsync(promptMessage, cancellationToken);

        // Assert.
        // Currently this fails and returns ErrorOccurred. We want it to return ToolExecutionRequested.
        Assert.IsType<ToolExecutionRequested>(result);
        var toolExecutionRequested = (ToolExecutionRequested)result;
        Assert.Equal(toolName, toolExecutionRequested.ToolName);
        Assert.Equal("I will search.", toolExecutionRequested.Content);
    }
}
