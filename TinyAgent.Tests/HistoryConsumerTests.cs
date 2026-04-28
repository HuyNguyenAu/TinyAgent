using AutoFixture;
using Xunit;

namespace TinyAgent.Tests;

public class HistoryConsumerTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public void OnMessage_When_Prompt_Message_Is_Received_Should_Add_UserHistoryEntry()
    {
        // Arrange.
        string promptContent = _fixture.Create<string>();

        HistoryConsumer historyConsumer = new();

        // Act.
        historyConsumer.OnMessage(new PromptRequestMessage(promptContent));

        // Assert.
        _ = Assert.Single(historyConsumer.GetHistory());

        HistoryEntry entry = Assert.Single(historyConsumer.GetHistory());

        Assert.Equal(HistoryEntryRole.User, entry.Role);
        Assert.Equal(promptContent, entry.Content);
        Assert.Null(entry.ToolName);
        Assert.Null(entry.ToolArguments);
    }

    [Fact]
    public void OnMessage_When_Text_Chunks_And_Final_Output_Are_Received_Should_Combine_AssistantHistoryEntry()
    {
        // Arrange.
        string first = _fixture.Create<string>();
        string second = _fixture.Create<string>();
        string final = _fixture.Create<string>();

        HistoryConsumer historyConsumer = new();

        // Act.
        historyConsumer.OnMessage(new AssistantTextChunkMessage(first));
        historyConsumer.OnMessage(new AssistantTextChunkMessage(second));
        historyConsumer.OnMessage(new FinalAssistantOutputMessage(final));

        // Assert.
        _ = Assert.Single(historyConsumer.GetHistory());

        HistoryEntry entry = Assert.Single(historyConsumer.GetHistory());

        Assert.Equal(HistoryEntryRole.Assistant, entry.Role);
        Assert.Equal($"{first}{second}{final}", entry.Content);
        Assert.Null(entry.ToolName);
        Assert.Null(entry.ToolArguments);
    }

    [Fact]
    public void OnMessage_When_Tool_Call_And_Result_And_Error_Are_Received_Should_Add_ToolRequest_ToolResult_And_ToolErrorEntries()
    {
        // Arrange.
        string toolId = _fixture.Create<string>();
        string toolName = _fixture.Create<string>();
        string toolArguments = _fixture.Create<string>();
        string toolResult = _fixture.Create<string>();
        string toolError = _fixture.Create<string>();

        HistoryConsumer historyConsumer = new();

        // Act.
        historyConsumer.OnMessage(new OpenAIToolCallMessage(toolId, toolName, toolArguments));
        historyConsumer.OnMessage(new ToolInvocationResultMessage(toolId, toolResult));
        historyConsumer.OnMessage(new ToolInvocationErrorMessage(toolId, toolError));

        // Assert.
        Assert.Equal(3, historyConsumer.GetHistory().Length);

        HistoryEntry requestEntry = historyConsumer.GetHistory()[0];

        Assert.Equal(HistoryEntryRole.ToolCall, requestEntry.Role);
        Assert.Equal(toolArguments, requestEntry.Content);
        Assert.Equal(toolId, requestEntry.ToolId);
        Assert.Equal(toolName, requestEntry.ToolName);
        Assert.Equal(toolArguments, requestEntry.ToolArguments);

        HistoryEntry resultEntry = historyConsumer.GetHistory()[1];

        Assert.Equal(HistoryEntryRole.ToolResult, resultEntry.Role);
        Assert.Equal(toolResult, resultEntry.Content);
        Assert.Equal(toolId, resultEntry.ToolId);
        Assert.Null(resultEntry.ToolName);
        Assert.Null(resultEntry.ToolArguments);

        HistoryEntry errorEntry = historyConsumer.GetHistory()[2];
        Assert.Equal(HistoryEntryRole.ToolError, errorEntry.Role);
        Assert.Equal(toolError, errorEntry.Content);
        Assert.Equal(toolId, errorEntry.ToolId);
        Assert.Null(errorEntry.ToolName);
        Assert.Null(errorEntry.ToolArguments);
    }

    [Fact]
    public void OnMessage_When_Non_Captured_Message_Is_Received_Should_NotAffect_History()
    {
        // Arrange.
        HistoryConsumer historyConsumer = new();

        // Act.
        historyConsumer.OnMessage(new CommandRequestMessage(_fixture.Create<string>(), _fixture.Create<string>()));

        // Assert.
        Assert.Empty(historyConsumer.GetHistory());
    }
}
