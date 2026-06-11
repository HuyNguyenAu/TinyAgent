using OpenAI.Chat;

namespace TinyAgent.Tests.OpenAI;

public class MessageBuilderTests
{
    [Fact]
    public void Build_When_ToolCallEntryHasContent_Should_RetainContent()
    {
        // Arrange.
        string assistantContent = "I will call a tool.";
        string toolId = "call_123";
        string toolName = "test_tool";
        string toolArgs = "{}";

        SessionEntry[] entries = [
            new SessionEntry(SessionEntryRole.ToolCall, assistantContent, toolId, toolName, toolArgs)
        ];

        // Act.
        var result = MessageBuilder.Build(entries, null, "system prompt");

        // Assert.
        var assistantMessage = result.OfType<AssistantChatMessage>().Single();
        Assert.Single(assistantMessage.Content);
        Assert.Equal(assistantContent, assistantMessage.Content[0].Text);
        Assert.Single(assistantMessage.ToolCalls);
        Assert.Equal(toolId, assistantMessage.ToolCalls[0].Id);
    }
}
