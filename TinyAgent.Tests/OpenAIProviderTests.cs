using AutoFixture;
using Moq;
using OpenAI.Chat;
using System.ClientModel;
using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class OpenAIProviderTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public async Task OpenAIProvider_StreamPromptAsync_Should_Yield_TextChunks_And_FinalOutput()
    {
        // Arrange.
#pragma warning disable OPENAI001

        List<StreamingChatCompletionUpdate> streamingChatCompletionUpdates = [
            OpenAIChatModelFactory.StreamingChatCompletionUpdate(contentUpdate: [
                ChatMessageContentPart.CreateTextPart(_fixture.Create<string>())
            ], role: ChatMessageRole.User),
            OpenAIChatModelFactory.StreamingChatCompletionUpdate(contentUpdate: [
                ChatMessageContentPart.CreateTextPart(_fixture.Create<string>()),
                ChatMessageContentPart.CreateTextPart(_fixture.Create<string>())
            ], role: ChatMessageRole.Assistant, finishReason: ChatFinishReason.Stop),
        ];

#pragma warning restore OPENAI001

        Mock<ChatClient> mockClient = new();
        mockClient.Setup(c => c.CompleteChatStreamingAsync(It.IsAny<IEnumerable<ChatMessage>>(), null, It.IsAny<CancellationToken>()))
                  .Returns(AsyncCollectionResult<StreamingChatCompletionUpdate>.FromPages([streamingChatCompletionUpdates]));

        var provider = new OpenAIProvider(mockClient.Object);

        // Act.
        var result = provider.StreamPromptAsync(_fixture.Create<string>(), CancellationToken.None);

        // Assert.
        var messages = await result.ToListAsync();

        Assert.Equal(streamingChatCompletionUpdates.Sum(items => items.ContentUpdate.Count), messages.Count);

        Assert.IsType<TextChunkReceivedMessage>(messages[0]);
        Assert.Equal(streamingChatCompletionUpdates[0].ContentUpdate[0].Text, ((TextChunkReceivedMessage)messages[0]).Content);

        Assert.IsType<TextChunkReceivedMessage>(messages[1]);
        Assert.Equal(streamingChatCompletionUpdates[1].ContentUpdate[0].Text, ((TextChunkReceivedMessage)messages[1]).Content);

        Assert.IsType<FinalOutputMessageReceived>(messages[2]);
        Assert.Equal(streamingChatCompletionUpdates[1].ContentUpdate[1].Text, ((FinalOutputMessageReceived)messages[2]).Content);
    }

    [Fact]
    public async Task OpenAIProvider_StreamPromptAsync_Should_Yield_TextChunks_And_LengthLimitReached()
    {
        // Arrange.
#pragma warning disable OPENAI001

        List<StreamingChatCompletionUpdate> streamingChatCompletionUpdates = [
            OpenAIChatModelFactory.StreamingChatCompletionUpdate(contentUpdate: [
                ChatMessageContentPart.CreateTextPart(_fixture.Create<string>())
            ], role: ChatMessageRole.User),
            OpenAIChatModelFactory.StreamingChatCompletionUpdate(contentUpdate: [
                ChatMessageContentPart.CreateTextPart(_fixture.Create<string>()),
                ChatMessageContentPart.CreateTextPart(_fixture.Create<string>())
            ], role: ChatMessageRole.Assistant, finishReason: ChatFinishReason.Length),
        ];

#pragma warning restore OPENAI001

        Mock<ChatClient> mockClient = new();
        mockClient.Setup(c => c.CompleteChatStreamingAsync(It.IsAny<IEnumerable<ChatMessage>>(), null, It.IsAny<CancellationToken>()))
                  .Returns(AsyncCollectionResult<StreamingChatCompletionUpdate>.FromPages([streamingChatCompletionUpdates]));

        var provider = new OpenAIProvider(mockClient.Object);

        // Act.
        var result = provider.StreamPromptAsync(_fixture.Create<string>(), CancellationToken.None);

        // Assert.
        var messages = await result.ToListAsync();

        Assert.Equal(streamingChatCompletionUpdates.Sum(items => items.ContentUpdate.Count), messages.Count);

        Assert.IsType<TextChunkReceivedMessage>(messages[0]);
        Assert.Equal(streamingChatCompletionUpdates[0].ContentUpdate[0].Text, ((TextChunkReceivedMessage)messages[0]).Content);

        Assert.IsType<TextChunkReceivedMessage>(messages[1]);
        Assert.Equal(streamingChatCompletionUpdates[1].ContentUpdate[0].Text, ((TextChunkReceivedMessage)messages[1]).Content);

        Assert.IsType<LengthLimitReachedMessage>(messages[2]);
        Assert.Equal(streamingChatCompletionUpdates[1].ContentUpdate[1].Text, ((LengthLimitReachedMessage)messages[2]).Content);
    }
}
