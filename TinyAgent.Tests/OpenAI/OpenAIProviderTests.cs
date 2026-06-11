using OpenAI.Chat;
using System.ClientModel;

namespace TinyAgent.Tests.OpenAI;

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
                        functionArgumentsUpdate: BinaryData.FromString(_fixture.Create<string>()))
                ]
            ),
            OpenAIChatModelFactory.StreamingChatCompletionUpdate(
                toolCallUpdates: [
                    OpenAIChatModelFactory.StreamingChatToolCallUpdate(
                        index: 0,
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
        mockClient.Setup(client => client.CompleteChatStreamingAsync(It.IsAny<IEnumerable<ChatMessage>>(), It.IsAny<ChatCompletionOptions>(), It.IsAny<CancellationToken>()))
                  .Returns(AsyncCollectionResult<StreamingChatCompletionUpdate>.FromPages([updates]));

        return mockClient;
    }

    private async Task<List<IMessage>> CollectProviderMessagesAsync(List<StreamingChatCompletionUpdate> updates, ISessionStore historyConsumer, string systemPrompt = "system prompt")
    {
        Mock<IToolCatalog> toolCatalogMock = new();
        Mock<ISystemPromptService> systemPromptServiceMock = new();
        systemPromptServiceMock.Setup(service => service.GetSystemPrompt())
            .Returns(systemPrompt);

        OpenAIProvider provider = new(CreateChatClientMock(updates).Object, historyConsumer, toolCatalogMock.Object, systemPromptServiceMock.Object);

        return await provider.StreamPromptAsync(_fixture.Create<string>(), TestContext.Current.CancellationToken).ToListAsync();
    }

    [Fact]
    public async Task StreamPromptAsync_When_Receiving_TextChunks_Should_Yield_TextChunks_And_OpenAIGenerationCompleted()
    {
        // Arrange.
        Mock<ISessionStore> historyConsumerMock = new();
        historyConsumerMock.Setup(consumer => consumer.GetEntries()).Returns([]);

        List<StreamingChatCompletionUpdate> updates = CreateChatMessageContentParts(ChatFinishReason.Stop);

        // Act.
        List<IMessage> messages = await CollectProviderMessagesAsync(updates, historyConsumerMock.Object);

        // Assert.
        // messages will contain OpenAITextYielded and OpenAIGenerationCompleted
        // Total text parts is 3. One is skipped because of finish reason.
        // 1 from first chunk + 1 from second chunk + 1 finish message = 3
        Assert.Equal(3, messages.Count);

        Assert.IsType<OpenAITextYielded>(messages[0]);
        Assert.Equal(updates[0].ContentUpdate[0].Text, ((OpenAITextYielded)messages[0]).PartialContent);

        Assert.IsType<OpenAITextYielded>(messages[1]);
        Assert.Equal(updates[1].ContentUpdate[0].Text, ((OpenAITextYielded)messages[1]).PartialContent);

        OpenAIGenerationCompleted finalOutputMessage = Assert.IsType<OpenAIGenerationCompleted>(messages[2]);
        Assert.Equal(updates[1].ContentUpdate[1].Text, finalOutputMessage.FinalContent);
        Assert.Equal("stop", finalOutputMessage.FinishReason);
    }

    [Fact]
    public async Task StreamPromptAsync_When_Receiving_Text_Chunks_With_LengthLimitReached_Should_Yield_TextChunks_And_OpenAIGenerationCompleted_With_Length_Reason()
    {
        // Arrange.
        Mock<ISessionStore> historyConsumerMock = new();
        historyConsumerMock.Setup(consumer => consumer.GetEntries()).Returns([]);

        List<StreamingChatCompletionUpdate> updates = CreateChatMessageContentParts(ChatFinishReason.Length);

        // Act.
        List<IMessage> messages = await CollectProviderMessagesAsync(updates, historyConsumerMock.Object);

        // Assert.
        Assert.Equal(3, messages.Count);

        Assert.IsType<OpenAITextYielded>(messages[0]);
        Assert.Equal(updates[0].ContentUpdate[0].Text, ((OpenAITextYielded)messages[0]).PartialContent);

        Assert.IsType<OpenAITextYielded>(messages[1]);
        Assert.Equal(updates[1].ContentUpdate[0].Text, ((OpenAITextYielded)messages[1]).PartialContent);

        OpenAIGenerationCompleted lengthLimitReachedMessage = Assert.IsType<OpenAIGenerationCompleted>(messages[2]);
        Assert.Equal(updates[1].ContentUpdate[1].Text, lengthLimitReachedMessage.FinalContent);
        Assert.Equal("length", lengthLimitReachedMessage.FinishReason);
    }

    [Fact]
    public async Task StreamPromptAsync_When_History_Is_Provided_Should_Send_History_As_ChatMessages()
    {
        // Arrange.
        SessionEntry[] history = [
            new SessionEntry(SessionEntryRole.User, "hello"),
            new SessionEntry(SessionEntryRole.Assistant, "hi there")
        ];

        Mock<ISessionStore> historyConsumerMock = new();
        historyConsumerMock.Setup(consumer => consumer.GetEntries()).Returns(history);

        List<StreamingChatCompletionUpdate> updates = CreateEmptyContentUpdateWithFinishReason(ChatFinishReason.Stop);
        List<ChatMessage>? capturedMessages = null;

        Mock<ChatClient> mockClient = new();
        mockClient.Setup(client => client.CompleteChatStreamingAsync(It.IsAny<IEnumerable<ChatMessage>>(), It.IsAny<ChatCompletionOptions>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<ChatMessage>, ChatCompletionOptions?, CancellationToken>((messages, _, _) => capturedMessages = [.. messages])
            .Returns(AsyncCollectionResult<StreamingChatCompletionUpdate>.FromPages([updates]));

        Mock<IToolCatalog> toolCatalogMock = new();
        Mock<ISystemPromptService> systemPromptServiceMock = new();
        systemPromptServiceMock.Setup(service => service.GetSystemPrompt())
            .Returns("system prompt");

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        OpenAIProvider provider = new(mockClient.Object, historyConsumerMock.Object, toolCatalogMock.Object, systemPromptServiceMock.Object);

        // Act.
        await provider.StreamPromptAsync("what's next?", cancellationToken).ToListAsync(cancellationToken);

        // Assert.
        Assert.NotNull(capturedMessages);
        Assert.Equal(4, capturedMessages.Count);
        Assert.IsType<SystemChatMessage>(capturedMessages[0]);
        Assert.IsType<UserChatMessage>(capturedMessages[1]);
        Assert.IsType<AssistantChatMessage>(capturedMessages[2]);
        Assert.IsType<UserChatMessage>(capturedMessages[3]);
        Assert.Equal("system prompt", ((SystemChatMessage)capturedMessages[0]).Content[0].Text);
        Assert.Equal("hello", ((UserChatMessage)capturedMessages[1]).Content[0].Text);
        Assert.Equal("hi there", ((AssistantChatMessage)capturedMessages[2]).Content[0].Text);
        Assert.Equal("what's next?", ((UserChatMessage)capturedMessages[3]).Content[0].Text);
    }

    [Fact]
    public async Task StreamPromptAsync_When_ToolCallHistoryIsProvided_Should_Send_AssistantToolCallMessage()
    {
        // Arrange.
        string toolId = _fixture.Create<string>();
        string toolName = _fixture.Create<string>();
        string toolArguments = "{\"foo\":\"bar\"}";

        SessionEntry[] history = [
            new SessionEntry(SessionEntryRole.User, "hello"),
            new SessionEntry(SessionEntryRole.ToolCall, toolArguments, toolId, toolName, toolArguments)
        ];

        List<StreamingChatCompletionUpdate> updates = CreateEmptyContentUpdateWithFinishReason(ChatFinishReason.Stop);
        List<ChatMessage>? capturedMessages = null;

        Mock<ChatClient> mockClient = new();
        mockClient.Setup(client => client.CompleteChatStreamingAsync(It.IsAny<IEnumerable<ChatMessage>>(), It.IsAny<ChatCompletionOptions>(), It.IsAny<CancellationToken>()))
                  .Callback<IEnumerable<ChatMessage>, ChatCompletionOptions?, CancellationToken>((messages, _, _) => capturedMessages = [.. messages])
                  .Returns(AsyncCollectionResult<StreamingChatCompletionUpdate>.FromPages([updates]));

        Mock<ISessionStore> historyConsumerMock = new();
        historyConsumerMock.Setup(consumer => consumer.GetEntries()).Returns(history);

        Mock<IToolCatalog> toolCatalogMock = new();
        Mock<ISystemPromptService> systemPromptServiceMock = new();
        systemPromptServiceMock.Setup(service => service.GetSystemPrompt())
            .Returns("system prompt");

        OpenAIProvider provider = new(mockClient.Object, historyConsumerMock.Object, toolCatalogMock.Object, systemPromptServiceMock.Object);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act.
        await provider.StreamPromptAsync("what's next?", cancellationToken).ToListAsync(cancellationToken);

        // Assert.
        Assert.NotNull(capturedMessages);
        Assert.Equal(4, capturedMessages.Count);
        Assert.IsType<SystemChatMessage>(capturedMessages[0]);
        Assert.IsType<UserChatMessage>(capturedMessages[1]);
        Assert.IsType<AssistantChatMessage>(capturedMessages[2]);
        Assert.IsNotType<ToolChatMessage>(capturedMessages[2]);
        Assert.IsType<UserChatMessage>(capturedMessages[3]);
        Assert.Equal("hello", ((UserChatMessage)capturedMessages[1]).Content[0].Text);
        Assert.Equal("what's next?", ((UserChatMessage)capturedMessages[3]).Content[0].Text);

        historyConsumerMock.Verify(consumer => consumer.GetEntries(), Times.Once);
    }

    [Fact]
    public async Task StreamPromptAsync_When_DeveloperHistoryIsProvided_Should_Map_To_SystemChatMessage()
    {
        // Arrange.
        SessionEntry[] history = [
            new SessionEntry(SessionEntryRole.Developer, "developer instructions"),
            new SessionEntry(SessionEntryRole.ToolResult, "tool result text"),
            new SessionEntry(SessionEntryRole.ToolError, "tool error text")
        ];

        List<StreamingChatCompletionUpdate> updates = CreateEmptyContentUpdateWithFinishReason(ChatFinishReason.Stop);
        List<ChatMessage>? capturedMessages = null;

        Mock<ChatClient> mockClient = new();
        mockClient.Setup(client => client.CompleteChatStreamingAsync(It.IsAny<IEnumerable<ChatMessage>>(), It.IsAny<ChatCompletionOptions>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<ChatMessage>, ChatCompletionOptions, CancellationToken>((messages, _, _) => capturedMessages = [.. messages])
            .Returns(AsyncCollectionResult<StreamingChatCompletionUpdate>.FromPages([updates]));

        Mock<ISessionStore> historyConsumerMock = new();
        historyConsumerMock.Setup(consumer => consumer.GetEntries()).Returns(history);

        Mock<IToolCatalog> toolCatalogMock = new();
        Mock<ISystemPromptService> systemPromptServiceMock = new();
        systemPromptServiceMock.Setup(service => service.GetSystemPrompt()).Returns("system prompt");

        OpenAIProvider provider = new(mockClient.Object, historyConsumerMock.Object, toolCatalogMock.Object, systemPromptServiceMock.Object);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act.
        await provider.StreamPromptAsync(_fixture.Create<string>(), cancellationToken).ToListAsync(cancellationToken);

        // Assert.
        Assert.NotNull(capturedMessages);
        Assert.IsType<SystemChatMessage>(capturedMessages[1]);

        historyConsumerMock.Verify(consumer => consumer.GetEntries(), Times.Once);
    }

    [Fact]
    public async Task StreamPromptAsync_When_SystemHistoryIsProvided_Should_Preserve_SystemHistoryEntries()
    {
        // Arrange.
        SessionEntry[] history = [
            new SessionEntry(SessionEntryRole.System, "hidden instructions"),
            new SessionEntry(SessionEntryRole.Assistant, "hello")
        ];

        List<StreamingChatCompletionUpdate> updates = CreateEmptyContentUpdateWithFinishReason(ChatFinishReason.Stop);
        List<ChatMessage>? capturedMessages = null;

        Mock<ChatClient> mockClient = new();
        mockClient.Setup(client => client.CompleteChatStreamingAsync(It.IsAny<IEnumerable<ChatMessage>>(), It.IsAny<ChatCompletionOptions>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<ChatMessage>, ChatCompletionOptions?, CancellationToken>((messages, _, _) => capturedMessages = [.. messages])
            .Returns(AsyncCollectionResult<StreamingChatCompletionUpdate>.FromPages([updates]));

        Mock<ISessionStore> historyConsumerMock = new();
        historyConsumerMock.Setup(consumer => consumer.GetEntries()).Returns(history);

        Mock<IToolCatalog> toolCatalogMock = new();
        Mock<ISystemPromptService> systemPromptServiceMock = new();
        systemPromptServiceMock.Setup(service => service.GetSystemPrompt()).Returns("system prompt");

        OpenAIProvider provider = new(mockClient.Object, historyConsumerMock.Object, toolCatalogMock.Object, systemPromptServiceMock.Object);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act.
        await provider.StreamPromptAsync("what's next?", cancellationToken).ToListAsync(cancellationToken);

        // Assert.
        Assert.NotNull(capturedMessages);
        Assert.Equal(4, capturedMessages.Count);
        Assert.IsType<SystemChatMessage>(capturedMessages[0]);
        Assert.IsType<SystemChatMessage>(capturedMessages[1]);
        Assert.IsType<AssistantChatMessage>(capturedMessages[2]);
        Assert.IsType<UserChatMessage>(capturedMessages[3]);
        Assert.Equal("system prompt", ((SystemChatMessage)capturedMessages[0]).Content[0].Text);
        Assert.Equal("hidden instructions", ((SystemChatMessage)capturedMessages[1]).Content[0].Text);
        Assert.Equal("hello", ((AssistantChatMessage)capturedMessages[2]).Content[0].Text);
        Assert.Equal("what's next?", ((UserChatMessage)capturedMessages[3]).Content[0].Text);

        historyConsumerMock.Verify(consumer => consumer.GetEntries(), Times.Once);
    }

    [Fact]
    public async Task StreamPromptAsync_When_LastHistoryUserPromptMatchesPrompt_Should_Not_Duplicate_Prompt()
    {
        // Arrange.
        SessionEntry[] history = [
            new SessionEntry(SessionEntryRole.User, "same prompt")
        ];

        List<StreamingChatCompletionUpdate> updates = CreateEmptyContentUpdateWithFinishReason(ChatFinishReason.Stop);
        List<ChatMessage>? capturedMessages = null;

        Mock<ChatClient> mockClient = new();
        mockClient.Setup(client => client.CompleteChatStreamingAsync(It.IsAny<IEnumerable<ChatMessage>>(), It.IsAny<ChatCompletionOptions>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<ChatMessage>, ChatCompletionOptions?, CancellationToken>((messages, _, _) => capturedMessages = [.. messages])
            .Returns(AsyncCollectionResult<StreamingChatCompletionUpdate>.FromPages([updates]));

        Mock<ISessionStore> historyConsumerMock = new();
        historyConsumerMock.Setup(consumer => consumer.GetEntries()).Returns(history);

        Mock<IToolCatalog> toolCatalogMock = new();
        Mock<ISystemPromptService> systemPromptServiceMock = new();
        systemPromptServiceMock.Setup(service => service.GetSystemPrompt()).Returns("system prompt");

        OpenAIProvider provider = new(mockClient.Object, historyConsumerMock.Object, toolCatalogMock.Object, systemPromptServiceMock.Object);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act.
        await provider.StreamPromptAsync("same prompt", cancellationToken).ToListAsync(cancellationToken);

        // Assert.
        Assert.NotNull(capturedMessages);
        Assert.Equal(2, capturedMessages!.Count);
        Assert.IsType<SystemChatMessage>(capturedMessages[0]);
        Assert.IsType<UserChatMessage>(capturedMessages[1]);
        Assert.Equal("system prompt", ((SystemChatMessage)capturedMessages[0]).Content[0].Text);
        Assert.Equal("same prompt", ((UserChatMessage)capturedMessages[1]).Content[0].Text);

        historyConsumerMock.Verify(consumer => consumer.GetEntries(), Times.Once);
    }

    [Fact]
    public async Task StreamPromptAsync_When_Called_Twice_Should_Invoke_GetSystemPrompt_For_Each_Call()
    {
        // Arrange.
        Mock<ISessionStore> historyConsumerMock = new();
        historyConsumerMock.Setup(consumer => consumer.GetEntries()).Returns([]);

        Mock<ISystemPromptService> systemPromptServiceMock = new();
        systemPromptServiceMock.SetupSequence(service => service.GetSystemPrompt())
            .Returns("prompt one")
            .Returns("prompt two");

        List<StreamingChatCompletionUpdate> updates = CreateEmptyContentUpdateWithFinishReason(ChatFinishReason.Stop);
        Mock<ChatClient> mockClient = CreateChatClientMock(updates);
        Mock<IToolCatalog> toolCatalogMock = new();

        OpenAIProvider provider = new(mockClient.Object, historyConsumerMock.Object, toolCatalogMock.Object, systemPromptServiceMock.Object);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act.
        await provider.StreamPromptAsync("first call", cancellationToken).ToListAsync(cancellationToken);
        await provider.StreamPromptAsync("second call", cancellationToken).ToListAsync(cancellationToken);

        // Assert.
        systemPromptServiceMock.Verify(service => service.GetSystemPrompt(), Times.Exactly(2));
    }

    [Fact]
    public async Task StreamPromptAsync_When_ToolCallName_Is_Omitted_In_Subsequent_Chunks_Should_Assemble_Once()
    {
        // Arrange.
        Mock<ISessionStore> historyConsumerMock = new();
        historyConsumerMock.Setup(consumer => consumer.GetEntries()).Returns([]);

        List<StreamingChatCompletionUpdate> updates = CreateToolCallUpdatesWithEmptyContent();

        // Act.
        List<IMessage> messages = await CollectProviderMessagesAsync(updates, historyConsumerMock.Object);

        // Assert.
        Assert.Single(messages);
        OpenAIToolCallRequested toolCallMessage = Assert.IsType<OpenAIToolCallRequested>(messages[0]);
        Assert.NotEmpty(toolCallMessage.ToolName);
        Assert.NotEmpty(toolCallMessage.Arguments);
    }

    [Fact]
    public async Task StreamPromptAsync_When_Receiving_Tool_Calls_Should_Yield_OpenAIToolCallRequested()
    {
        // Arrange.
        Mock<ISessionStore> historyConsumerMock = new();
        historyConsumerMock.Setup(consumer => consumer.GetEntries()).Returns([]);

        List<StreamingChatCompletionUpdate> updates = CreateStreamingChatToolCallUpdates(ChatFinishReason.ToolCalls);

        // Act.
        List<IMessage> messages = await CollectProviderMessagesAsync(updates, historyConsumerMock.Object);

        // Assert.
        OpenAIToolCallRequested toolCallReceivedMessage = Assert.IsType<OpenAIToolCallRequested>(Assert.Single(messages));
        Assert.Equal(updates[0].ToolCallUpdates[0].FunctionName, toolCallReceivedMessage.ToolName);
        Assert.Equal($"{updates[0].ToolCallUpdates[0].FunctionArgumentsUpdate}{updates[1].ToolCallUpdates[0].FunctionArgumentsUpdate}", toolCallReceivedMessage.Arguments);
    }

    [Fact]
    public async Task StreamPromptAsync_When_Empty_Content_Update_Is_Received_Should_Yield_OpenAIGenerationCompleted()
    {
        // Arrange.
        Mock<ISessionStore> historyConsumerMock = new();
        historyConsumerMock.Setup(consumer => consumer.GetEntries()).Returns([]);

        List<StreamingChatCompletionUpdate> updates = CreateEmptyContentUpdateWithFinishReason(ChatFinishReason.Stop);

        // Act.
        List<IMessage> messages = await CollectProviderMessagesAsync(updates, historyConsumerMock.Object);

        // Assert.
        // messages will only contain OpenAIGenerationCompleted
        Assert.Single(messages);
        Assert.IsType<OpenAIGenerationCompleted>(messages[0]);
    }
}

