using OpenAI.Chat;

namespace TinyAgent.Core.OpenAI;

internal static class ChatHistoryBuilder
{
    public static ChatMessage[] Build(HistoryEntry[] history, string? prompt, string systemPrompt)
    {
        List<ChatMessage> messages = [];

        if (!string.IsNullOrWhiteSpace(systemPrompt))
        {
            messages.Add(new SystemChatMessage(systemPrompt));
        }

        messages.AddRange(history.Select<HistoryEntry, ChatMessage?>(entry => entry.Role switch
            {
                HistoryEntryRole.User => new UserChatMessage(entry.Content),
                HistoryEntryRole.Assistant => new AssistantChatMessage(entry.Content),
                HistoryEntryRole.ToolCall => new ToolChatMessage(entry.ToolId, entry.ToolName, entry.ToolArguments),
                HistoryEntryRole.ToolResult => new ToolChatMessage(entry.ToolId, entry.Content),
                HistoryEntryRole.ToolError => new ToolChatMessage(entry.ToolId, entry.Content),
                _ => null
            })
            .Where(chatMessage => chatMessage is not null)
            .Cast<ChatMessage>());

        if (!string.IsNullOrWhiteSpace(prompt) &&
            !(messages.LastOrDefault() is UserChatMessage lastUserMessage && string.Concat(lastUserMessage.Content.Select(part => part.Text)) == prompt))
        {
            messages.Add(new UserChatMessage(prompt));
        }

        return [.. messages];
    }
}
