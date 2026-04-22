using AutoFixture;
using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class HistorySubscriberTests
{
    private readonly Fixture _fixture = new();
    
    [Fact]
    public void OnEvent_PromptMessage_AddsUserHistoryEntry()
    {
        // Arrange.
        string promptContent = _fixture.Create<string>();

        HistorySubscriber subscriber = new();
        
        // Act.
        subscriber.OnEvent(new PromptMessage(promptContent));
        
        // Assert.
        Assert.Single(subscriber.History);
        
        HistoryEntry entry = Assert.Single(subscriber.History);

        Assert.Equal(HistoryEntryRole.User, entry.Role);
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

        HistorySubscriber subscriber = new();

        // Act.
        subscriber.OnEvent(new TextChunkReceivedMessage(first));
        subscriber.OnEvent(new TextChunkReceivedMessage(second));
        subscriber.OnEvent(new FinalOutputMessageReceived(final));

        // Assert.
        Assert.Single(subscriber.History);
        
        HistoryEntry entry = Assert.Single(subscriber.History);

        Assert.Equal(HistoryEntryRole.Assistant, entry.Role);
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

        HistorySubscriber subscriber = new();
        
        // Act.
        subscriber.OnEvent(new ToolCallReceivedMessage(toolName, toolArguments));
        subscriber.OnEvent(new ToolResultMessage(toolResult));

        // Assert.
        Assert.Equal(2, subscriber.History.Count);

        HistoryEntry requestEntry = subscriber.History[0];

        Assert.Equal(HistoryEntryRole.ToolRequest, requestEntry.Role);
        Assert.Equal(toolArguments, requestEntry.Content);
        Assert.Equal(toolName, requestEntry.ToolName);
        Assert.Equal(toolArguments, requestEntry.ToolArguments);
        
        HistoryEntry resultEntry = subscriber.History[1];

        Assert.Equal(HistoryEntryRole.ToolResult, resultEntry.Role);
        Assert.Equal(toolResult, resultEntry.Content);
        Assert.Null(resultEntry.ToolName);
        Assert.Null(resultEntry.ToolArguments);
    }

    [Fact]
    public void OnEvent_NonCapturedMessage_DoesNotAffectHistory()
    {
        // Arrange.
        HistorySubscriber subscriber = new();

        // Act.
        subscriber.OnEvent(new CommandMessage(_fixture.Create<string>(), _fixture.Create<string>()));

        // Assert.
        Assert.Empty(subscriber.History);
    }
}
