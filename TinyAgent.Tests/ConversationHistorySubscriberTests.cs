using AutoFixture;
using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class ConversationHistorySubscriberTests
{
    private readonly Fixture _fixture = new();
    
    [Fact]
    public void OnEvent_PromptMessage_AddsUserHistoryEntry()
    {
        // Arrange,
        string promptContent = _fixture.Create<string>();

        ConversationHistorySubscriber subscriber = new();
        
        // Act.
        subscriber.OnEvent(new PromptMessage(promptContent));
        
        // Assert.
        Assert.Single(subscriber.History);
        
        ConversationHistoryEntry entry = Assert.Single(subscriber.History);

        Assert.Equal(ConversationRole.User, entry.Role);
        Assert.Equal(promptContent, entry.Content);
        Assert.Null(entry.ToolName);
        Assert.Null(entry.ToolArguments);
    }

    [Fact]
    public void OnEvent_TextChunksAndFinalOutput_CombinesAssistantHistoryEntry()
    {
        // Arrange.
        string first = _fixture.Create<string>();
        string second = _fixture.Create<string>();
        string final = _fixture.Create<string>();

        ConversationHistorySubscriber subscriber = new();

        // Act.
        subscriber.OnEvent(new TextChunkReceivedMessage(first));
        subscriber.OnEvent(new TextChunkReceivedMessage(second));
        subscriber.OnEvent(new FinalOutputMessageReceived(final));

        // Assert.
        Assert.Single(subscriber.History);
        
        ConversationHistoryEntry entry = Assert.Single(subscriber.History);

        Assert.Equal(ConversationRole.Assistant, entry.Role);
        Assert.Equal($"{first}{second}{final}", entry.Content);
        Assert.Null(entry.ToolName);
        Assert.Null(entry.ToolArguments);
    }

    [Fact]
    public void OnEvent_ToolCallAndToolResult_AddsToolRequestAndToolResultEntries()
    {
         // Arrange.
        string toolName = _fixture.Create<string>();
        string toolArguments = _fixture.Create<string>();
        string toolResult = _fixture.Create<string>();

        ConversationHistorySubscriber subscriber = new();
        
        // Act.
        subscriber.OnEvent(new ToolCallReceivedMessage(toolName, toolArguments));
        subscriber.OnEvent(new ToolResultMessage(toolResult));

        // Assert.
        Assert.Equal(2, subscriber.History.Count);

        ConversationHistoryEntry requestEntry = subscriber.History[0];

        Assert.Equal(ConversationRole.ToolRequest, requestEntry.Role);
        Assert.Equal(toolArguments, requestEntry.Content);
        Assert.Equal(toolName, requestEntry.ToolName);
        Assert.Equal(toolArguments, requestEntry.ToolArguments);
        
        ConversationHistoryEntry resultEntry = subscriber.History[1];

        Assert.Equal(ConversationRole.ToolResult, resultEntry.Role);
        Assert.Equal(toolResult, resultEntry.Content);
        Assert.Null(resultEntry.ToolName);
        Assert.Null(resultEntry.ToolArguments);
    }

    [Fact]
    public void OnEvent_NonCapturedMessage_DoesNotAffectHistory()
    {
        // Arrange.
        ConversationHistorySubscriber subscriber = new();

        // Act.
        subscriber.OnEvent(new CommandMessage(_fixture.Create<string>(), _fixture.Create<string>()));

        // Assert.
        Assert.Empty(subscriber.History);
    }
}
