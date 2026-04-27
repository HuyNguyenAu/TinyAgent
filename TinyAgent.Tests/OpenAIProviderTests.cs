using AutoFixture;
using Moq;
using OpenAI.Chat;
using System.ClientModel;
using Xunit;

namespace TinyAgent.Tests;

public class OpenAIProviderTests
{
    private readonly Fixture _fixture = new();

#pragma warning disable OPENAI001

    private List<StreamingChatCompletionUpdate> CreateChatMessageContentParts(ChatFinishReason finishReason)
    {
        return [
            OpenAIChatModelFactory.StreamingChatCompletionUpdate(
                contentUpdate: [
                    ChatMessageContentPart.CreateTextPart(_fixture.Create<string>())
                ]
            ),
            OpenAIChatModelFactory.StreamingChatCompletionUpdate(
                contentUpdate: [
                    ChatMessageContentPart.CreateTextPart(_fixture.Create<string>()),
                    ChatMessageContentPart.CreateTextPart(_fixture.Create<string>())
                ],
                finishReason: finishReason
            ),
        ];
    }

    private List<StreamingChatCompletionUpdate> CreateStreamingChatToolCallUpdates(ChatFinishReason finishReason)
    {
        return [
            OpenAIChatModelFactory.StreamingChatCompletionUpdate(
                toolCallUpdates: [
                    OpenAIChatModelFactory.StreamingChatToolCallUpdate(
                        index: 0,
                        functionName: _fixture.Create<string>(),
                        functionArgumentsUpdate: BinaryData.FromString(_fixture.Create<string>())),
                    OpenAIChatModelFactory.StreamingChatToolCallUpdate(
                        index: 1,
                        functionName: _fixture.Create<string>(),
                        functionArgumentsUpdate: BinaryData.FromString(_fixture.Create<string>()))
                ]
            ),
            OpenAIChatModelFactory.StreamingChatCompletionUpdate(
                toolCallUpdates: [
                    OpenAIChatModelFactory.StreamingChatToolCallUpdate(
                        index: 0,
                        functionName: _fixture.Create<string>(),
                        functionArgumentsUpdate: BinaryData.FromString(_fixture.Create<string>())),
                    OpenAIChatModelFactory.StreamingChatToolCallUpdate(
                        index: 1,
                        functionName: _fixture.Create<string>(),
                        functionArgumentsUpdate: BinaryData.FromString(_fixture.Create<string>()))
                ],
                finishReason: finishReason
            ),
        ];
    }

    private static List<StreamingChatCompletionUpdate> CreateEmptyContentUpdateWithFinishReason(ChatFinishReason finishReason)
    {
        return [
            OpenAIChatModelFactory.StreamingChatCompletionUpdate(
                finishReason: finishReason
            )
        ];
    }

    private List<StreamingChatCompletionUpdate> CreateToolCallUpdatesWithEmptyContent()
    {
        return [
            OpenAIChatModelFactory.StreamingChatCompletionUpdate(
                toolCallUpdates: [
                    OpenAIChatModelFactory.StreamingChatToolCallUpdate(
                        index: 0,
                        functionName: _fixture.Create<string>(),
                        functionArgumentsUpdate: BinaryData.FromString(_fixture.Create<string>()))
                ]
            ),
            OpenAIChatModelFactory.StreamingChatCompletionUpdate(
                toolCallUpdates: [
                    OpenAIChatModelFactory.StreamingChatToolCallUpdate(
                        index: 0,
                        functionName: string.Empty,
                        functionArgumentsUpdate: BinaryData.FromString(_fixture.Create<string>()))
                ],
                finishReason: ChatFinishReason.ToolCalls
            )
        ];
    }

#pragma warning restore OPENAI001

    private static Mock<ChatClient> CreateChatClientMock(List<StreamingChatCompletionUpdate> updates)
    {
        Mock<ChatClient> mockClient = new();
        _ = mockClient.Setup(c => c.CompleteChatStreamingAsync(It.IsAny<IEnumerable<ChatMessage>>(), null, It.IsAny<CancellationToken>()))
                  .Returns(AsyncCollectionResult<StreamingChatCompletionUpdate>.FromPages([updates]));

        return mockClient;
    }

    private async Task<List<IMessage>> CollectProviderMessagesAsync(List<StreamingChatCompletionUpdate> updates, IHistoryConsumer historyConsumer, string systemPrompt = "system prompt")
    {
        Mock<ISystemPromptService> systemPromptServiceMock = new();
        _ = systemPromptServiceMock.Setup(service => service.GetSystemPrompt())
            .Returns(systemPrompt);

        OpenAIProvider provider = new(CreateChatClientMock(updates).Object, historyConsumer, systemPromptServiceMock.Object);

        return await provider.StreamPromptAsync(_fixture.Create<string>(), CancellationToken.None).ToListAsync();
    }

    [Fact]
    public async Task StreamPromptAsync_When_Receiving_TextChunks_Should_Yield_TextChunks_And_FinalOutputMessage()
    {
        // Arrange.
        Mock<IHistoryConsumer> historyConsumerMock = new();
        _ = historyConsumerMock.Setup(consumer => consumer.GetHistory()).Returns([]);

        List<StreamingChatCompletionUpdate> updates = CreateChatMessageContentParts(ChatFinishReason.Stop);

        // Act.
        List<IMessage> messages = await CollectProviderMessagesAsync(updates, historyConsumerMock.Object);

        // Assert.
        Assert.Equal(updates.Sum(item => item.ContentUpdate.Count), messages.Count);

        _ = Assert.IsType<AssistantTextChunkMessage>(messages[0]);
        Assert.Equal(updates[0].ContentUpdate[0].Text, ((AssistantTextChunkMessage)messages[0]).Content);

        _ = Assert.IsType<AssistantTextChunkMessage>(messages[1]);
        Assert.Equal(updates[1].ContentUpdate[0].Text, ((AssistantTextChunkMessage)messages[1]).Content);

        FinalAssistantOutputMessage finalOutputMessage = Assert.IsType<FinalAssistantOutputMessage>(messages[2]);
        Assert.Equal(updates[1].ContentUpdate[1].Text, finalOutputMessage.Content);
    }

    [Fact]
    public async Task StreamPromptAsync_When_Receiving_Text_Chunks_With_LengthLimitReached_Should_Yield_TextChunks_And_LengthLimitReachedMessage()
    {
        // Arrange.
        Mock<IHistoryConsumer> historyConsumerMock = new();
        _ = historyConsumerMock.Setup(consumer => consumer.GetHistory()).Returns([]);

        List<StreamingChatCompletionUpdate> updates = CreateChatMessageContentParts(ChatFinishReason.Length);

        // Act.
        List<IMessage> messages = await CollectProviderMessagesAsync(updates, historyConsumerMock.Object);

        // Assert.
        Assert.Equal(updates.Sum(item => item.ContentUpdate.Count), messages.Count);

        _ = Assert.IsType<AssistantTextChunkMessage>(messages[0]);
        Assert.Equal(updates[0].ContentUpdate[0].Text, ((AssistantTextChunkMessage)messages[0]).Content);

        _ = Assert.IsType<AssistantTextChunkMessage>(messages[1]);
        Assert.Equal(updates[1].ContentUpdate[0].Text, ((AssistantTextChunkMessage)messages[1]).Content);

        TextLengthLimitReachedMessage lengthLimitReachedMessage = Assert.IsType<TextLengthLimitReachedMessage>(messages[2]);
        Assert.Equal(updates[1].ContentUpdate[1].Text, lengthLimitReachedMessage.Content);
    }

    [Fact]
    public async Task StreamPromptAsync_When_History_Is_Provided_Should_Send_History_As_ChatMessages()
    {
        // Arrange.
        IReadOnlyList<HistoryEntry> history = [
            new HistoryEntry(HistoryEntryRole.User, "hello"),
            new HistoryEntry(HistoryEntryRole.Assistant, "hi there")
        ];

        Mock<IHistoryConsumer> historyConsumerMock = new();
        _ = historyConsumerMock.Setup(consumer => consumer.GetHistory()).Returns(history);

        List<StreamingChatCompletionUpdate> updates = CreateEmptyContentUpdateWithFinishReason(ChatFinishReason.Stop);
        List<ChatMessage>? capturedMessages = null;

        Mock<ChatClient> mockClient = new();
        _ = mockClient.Setup(c => c.CompleteChatStreamingAsync(It.IsAny<IEnumerable<ChatMessage>>(), null, It.IsAny<CancellationToken>()))
                  .Callback<IEnumerable<ChatMessage>, ChatCompletionOptions?, CancellationToken>((messages, _, _) => capturedMessages = messages.ToList())
                  .Returns(AsyncCollectionResult<StreamingChatCompletionUpdate>.FromPages([updates]));

        Mock<ISystemPromptService> systemPromptServiceMock = new();
        _ = systemPromptServiceMock.Setup(service => service.GetSystemPrompt())
            .Returns("system prompt");

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        OpenAIProvider provider = new(mockClient.Object, historyConsumerMock.Object, systemPromptServiceMock.Object);

        // Act.
        _ = await provider.StreamPromptAsync("what's next?", cancellationToken).ToListAsync(cancellationToken);

        // Assert.
        Assert.NotNull(capturedMessages);
        Assert.Equal(4, capturedMessages.Count);
        _ = Assert.IsType<SystemChatMessage>(capturedMessages[0]);
        _ = Assert.IsType<UserChatMessage>(capturedMessages[1]);
        _ = Assert.IsType<AssistantChatMessage>(capturedMessages[2]);
        _ = Assert.IsType<UserChatMessage>(capturedMessages[3]);
        Assert.Equal("system prompt", ((SystemChatMessage)capturedMessages[0]).Content[0].Text);
        Assert.Equal("hello", ((UserChatMessage)capturedMessages[1]).Content[0].Text);
        Assert.Equal("hi there", ((AssistantChatMessage)capturedMessages[2]).Content[0].Text);
        Assert.Equal("what's next?", ((UserChatMessage)capturedMessages[3]).Content[0].Text);
    }

    [Fact]
    public async Task StreamPromptAsync_When_DeveloperAndToolHistoryIsProvided_Should_Map_Roles_Correctly()
    {
        // Arrange.
        IReadOnlyList<HistoryEntry> history = [
            new HistoryEntry(HistoryEntryRole.Developer, "developer instructions"),
            new HistoryEntry(HistoryEntryRole.ToolResult, "tool result text"),
            new HistoryEntry(HistoryEntryRole.ToolError, "tool error text")
        ];

        List<StreamingChatCompletionUpdate> updates = CreateEmptyContentUpdateWithFinishReason(ChatFinishReason.Stop);
        List<ChatMessage>? capturedMessages = null;

        Mock<ChatClient> mockClient = new();
        _ = mockClient.Setup(c => c.CompleteChatStreamingAsync(It.IsAny<IEnumerable<ChatMessage>>(), null, It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<ChatMessage>, ChatCompletionOptions?, CancellationToken>((messages, _, _) => capturedMessages = messages.ToList())
            .Returns(AsyncCollectionResult<StreamingChatCompletionUpdate>.FromPages([updates]));

        Mock<IHistoryConsumer> historyConsumerMock = new();
        _ = historyConsumerMock.Setup(consumer => consumer.GetHistory()).Returns(history);

        Mock<ISystemPromptService> systemPromptServiceMock = new();
        _ = systemPromptServiceMock.Setup(service => service.GetSystemPrompt()).Returns("system prompt");

        string prompt = "what's next?";
        OpenAIProvider provider = new(mockClient.Object, historyConsumerMock.Object, systemPromptServiceMock.Object);

        // Act.
        _ = await provider.StreamPromptAsync(prompt, CancellationToken.None).ToListAsync(CancellationToken.None);

        // Assert.
        Assert.NotNull(capturedMessages);
        Assert.Equal(4, capturedMessages.Count);
        _ = Assert.IsType<SystemChatMessage>(capturedMessages[0]);
        _ = Assert.IsType<AssistantChatMessage>(capturedMessages[1]);
        _ = Assert.IsType<AssistantChatMessage>(capturedMessages[2]);
        _ = Assert.IsType<UserChatMessage>(capturedMessages[3]);
        Assert.Equal("system prompt", ((SystemChatMessage)capturedMessages[0]).Content[0].Text);
        Assert.Equal("tool result text", ((AssistantChatMessage)capturedMessages[1]).Content[0].Text);
        Assert.Equal("tool error text", ((AssistantChatMessage)capturedMessages[2]).Content[0].Text);
        Assert.Equal(prompt, ((UserChatMessage)capturedMessages[3]).Content[0].Text);

        historyConsumerMock.Verify(consumer => consumer.GetHistory(), Times.Once);
    }

    [Fact]
    public async Task StreamPromptAsync_When_SkillsAreDetected_Should_Register_Skills_As_OpenAI_Tools()
    {
        // Arrange.
        IReadOnlyList<HistoryEntry> history = [];

        Mock<IHistoryConsumer> historyConsumerMock = new();
        _ = historyConsumerMock.Setup(consumer => consumer.GetHistory()).Returns(history);

        ChatCompletionOptions? capturedOptions = null;

        Mock<ChatClient> mockClient = new();
        _ = mockClient.Setup(c => c.CompleteChatStreamingAsync(It.IsAny<IEnumerable<ChatMessage>>(), It.IsAny<ChatCompletionOptions?>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<ChatMessage>, ChatCompletionOptions?, CancellationToken>((_, options, _) => capturedOptions = options)
            .Returns(AsyncCollectionResult<StreamingChatCompletionUpdate>.FromPages([CreateEmptyContentUpdateWithFinishReason(ChatFinishReason.Stop)]));

        Mock<ISystemPromptService> systemPromptServiceMock = new();
        _ = systemPromptServiceMock.Setup(service => service.GetSystemPrompt()).Returns("system prompt");
        _ = systemPromptServiceMock.Setup(service => service.GetAvailableSkills()).Returns([
            new SkillMessage("read-file", "Read a file.", "path/to/skill", null, null, null, null),
            new SkillMessage("search", "Search files.", "path/to/skill", null, null, null, null)
        ]);

        OpenAIProvider provider = new(mockClient.Object, historyConsumerMock.Object, systemPromptServiceMock.Object);

        // Act.
        _ = await provider.StreamPromptAsync("what's next?", CancellationToken.None).ToListAsync(CancellationToken.None);

        // Assert.
        Assert.NotNull(capturedOptions);
        Assert.NotNull(capturedOptions!.Tools);
        Assert.Collection(capturedOptions.Tools,
            tool =>
            {
                Assert.Equal("read-file", tool.FunctionName);
                Assert.Equal("Read a file.", tool.FunctionDescription);
            },
            tool =>
            {
                Assert.Equal("search", tool.FunctionName);
                Assert.Equal("Search files.", tool.FunctionDescription);
            });
    }

    [Fact]
    public async Task StreamPromptAsync_When_SystemHistoryIsProvided_Should_Ignore_SystemHistoryEntries()
    {
        // Arrange.
        IReadOnlyList<HistoryEntry> history = [
            new HistoryEntry(HistoryEntryRole.System, "hidden instructions"),
            new HistoryEntry(HistoryEntryRole.User, "hello")
        ];

        List<StreamingChatCompletionUpdate> updates = CreateEmptyContentUpdateWithFinishReason(ChatFinishReason.Stop);
        List<ChatMessage>? capturedMessages = null;

        Mock<ChatClient> mockClient = new();
        _ = mockClient.Setup(c => c.CompleteChatStreamingAsync(It.IsAny<IEnumerable<ChatMessage>>(), null, It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<ChatMessage>, ChatCompletionOptions?, CancellationToken>((messages, _, _) => capturedMessages = messages.ToList())
            .Returns(AsyncCollectionResult<StreamingChatCompletionUpdate>.FromPages([updates]));

        Mock<IHistoryConsumer> historyConsumerMock = new();
        _ = historyConsumerMock.Setup(consumer => consumer.GetHistory()).Returns(history);

        Mock<ISystemPromptService> systemPromptServiceMock = new();
        _ = systemPromptServiceMock.Setup(service => service.GetSystemPrompt()).Returns("system prompt");

        OpenAIProvider provider = new(mockClient.Object, historyConsumerMock.Object, systemPromptServiceMock.Object);

        // Act.
        _ = await provider.StreamPromptAsync("what's next?", CancellationToken.None).ToListAsync(CancellationToken.None);

        // Assert.
        Assert.NotNull(capturedMessages);
        Assert.Equal(3, capturedMessages.Count);
        _ = Assert.IsType<SystemChatMessage>(capturedMessages[0]);
        _ = Assert.IsType<UserChatMessage>(capturedMessages[1]);
        _ = Assert.IsType<UserChatMessage>(capturedMessages[2]);
        Assert.Equal("system prompt", ((SystemChatMessage)capturedMessages[0]).Content[0].Text);
        Assert.Equal("hello", ((UserChatMessage)capturedMessages[1]).Content[0].Text);
        Assert.Equal("what's next?", ((UserChatMessage)capturedMessages[2]).Content[0].Text);

        historyConsumerMock.Verify(consumer => consumer.GetHistory(), Times.Once);
    }

    [Fact]
    public async Task StreamPromptAsync_When_LastHistoryUserPromptMatchesPrompt_Should_Not_Duplicate_Prompt()
    {
        // Arrange.
        IReadOnlyList<HistoryEntry> history = [
            new HistoryEntry(HistoryEntryRole.User, "same prompt")
        ];

        List<StreamingChatCompletionUpdate> updates = CreateEmptyContentUpdateWithFinishReason(ChatFinishReason.Stop);
        List<ChatMessage>? capturedMessages = null;

        Mock<ChatClient> mockClient = new();
        _ = mockClient.Setup(c => c.CompleteChatStreamingAsync(It.IsAny<IEnumerable<ChatMessage>>(), null, It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<ChatMessage>, ChatCompletionOptions?, CancellationToken>((messages, _, _) => capturedMessages = messages.ToList())
            .Returns(AsyncCollectionResult<StreamingChatCompletionUpdate>.FromPages([updates]));

        Mock<IHistoryConsumer> historyConsumerMock = new();
        _ = historyConsumerMock.Setup(consumer => consumer.GetHistory()).Returns(history);

        Mock<ISystemPromptService> systemPromptServiceMock = new();
        _ = systemPromptServiceMock.Setup(service => service.GetSystemPrompt()).Returns("system prompt");

        OpenAIProvider provider = new(mockClient.Object, historyConsumerMock.Object, systemPromptServiceMock.Object);

        // Act.
        _ = await provider.StreamPromptAsync("same prompt", CancellationToken.None).ToListAsync(CancellationToken.None);

        // Assert.
        Assert.NotNull(capturedMessages);
        Assert.Equal(2, capturedMessages!.Count);
        _ = Assert.IsType<SystemChatMessage>(capturedMessages[0]);
        _ = Assert.IsType<UserChatMessage>(capturedMessages[1]);
        Assert.Equal("system prompt", ((SystemChatMessage)capturedMessages[0]).Content[0].Text);
        Assert.Equal("same prompt", ((UserChatMessage)capturedMessages[1]).Content[0].Text);

        historyConsumerMock.Verify(consumer => consumer.GetHistory(), Times.Once);
    }

    [Fact]
    public async Task StreamPromptAsync_When_Called_Twice_Should_Invoke_GetSystemPrompt_For_Each_Call()
    {
        // Arrange.
        Mock<IHistoryConsumer> historyConsumerMock = new();
        _ = historyConsumerMock.Setup(consumer => consumer.GetHistory()).Returns([]);

        Mock<ISystemPromptService> systemPromptServiceMock = new();
        _ = systemPromptServiceMock.SetupSequence(service => service.GetSystemPrompt())
            .Returns("prompt one")
            .Returns("prompt two");

        List<StreamingChatCompletionUpdate> updates = CreateEmptyContentUpdateWithFinishReason(ChatFinishReason.Stop);
        Mock<ChatClient> mockClient = CreateChatClientMock(updates);

        OpenAIProvider provider = new(mockClient.Object, historyConsumerMock.Object, systemPromptServiceMock.Object);

        // Act.
        _ = await provider.StreamPromptAsync("first call", CancellationToken.None).ToListAsync(CancellationToken.None);
        _ = await provider.StreamPromptAsync("second call", CancellationToken.None).ToListAsync(CancellationToken.None);

        // Assert.
        systemPromptServiceMock.Verify(service => service.GetSystemPrompt(), Times.Exactly(2));
    }

    [Fact]
    public async Task StreamPromptAsync_When_ToolCallName_Is_Omitted_In_Subsequent_Chunks_Should_Assemble_Once()
    {
        // Arrange.
        Mock<IHistoryConsumer> historyConsumerMock = new();
        _ = historyConsumerMock.Setup(consumer => consumer.GetHistory()).Returns([]);

        List<StreamingChatCompletionUpdate> updates = CreateToolCallUpdatesWithEmptyContent();

        // Act.
        List<IMessage> messages = await CollectProviderMessagesAsync(updates, historyConsumerMock.Object);

        // Assert.
        _ = Assert.Single(messages);
        OpenAIToolCallMessage toolCallMessage = Assert.IsType<OpenAIToolCallMessage>(messages[0]);
        Assert.NotEmpty(toolCallMessage.ToolName);
        Assert.NotEmpty(toolCallMessage.Arguments);
    }

    [Fact]
    public async Task StreamPromptAsync_When_Receiving_Tool_Calls_Should_Yield_ToolCallReceivedMessage()
    {
        // Arrange.
        Mock<IHistoryConsumer> historyConsumerMock = new();
        _ = historyConsumerMock.Setup(consumer => consumer.GetHistory()).Returns([]);

        List<StreamingChatCompletionUpdate> updates = CreateStreamingChatToolCallUpdates(ChatFinishReason.ToolCalls);

        // Act.
        List<IMessage> messages = await CollectProviderMessagesAsync(updates, historyConsumerMock.Object);

        // Assert.
        Assert.Equal(updates.SelectMany(item => item.ToolCallUpdates.Select(update => update.Index)).Distinct().Count(), messages.Count);

        OpenAIToolCallMessage firstToolCallReceivedMessage = Assert.IsType<OpenAIToolCallMessage>(messages[0]);
        Assert.Equal(updates[0].ToolCallUpdates[0].FunctionName, firstToolCallReceivedMessage.ToolName);
        Assert.Equal($"{updates[0].ToolCallUpdates[0].FunctionArgumentsUpdate}{updates[1].ToolCallUpdates[0].FunctionArgumentsUpdate}", firstToolCallReceivedMessage.Arguments);

        OpenAIToolCallMessage secondToolCallReceivedMessage = Assert.IsType<OpenAIToolCallMessage>(messages[1]);
        Assert.Equal(updates[0].ToolCallUpdates[1].FunctionName, secondToolCallReceivedMessage.ToolName);
        Assert.Equal($"{updates[0].ToolCallUpdates[1].FunctionArgumentsUpdate}{updates[1].ToolCallUpdates[1].FunctionArgumentsUpdate}", secondToolCallReceivedMessage.Arguments);
    }

    [Fact]
    public async Task StreamPromptAsync_When_Empty_Content_Update_Is_Received_Should_Yield_FinalOutputMessage()
    {
        // Arrange.
        Mock<IHistoryConsumer> historyConsumerMock = new();
        _ = historyConsumerMock.Setup(consumer => consumer.GetHistory()).Returns([]);

        List<StreamingChatCompletionUpdate> updates = CreateEmptyContentUpdateWithFinishReason(ChatFinishReason.Stop);

        // Act.
        List<IMessage> messages = await CollectProviderMessagesAsync(updates, historyConsumerMock.Object);

        // Assert.
        Assert.Equal(updates.Count, messages.Count);
        _ = Assert.IsType<FinalAssistantOutputMessage>(messages[0]);
    }
}
