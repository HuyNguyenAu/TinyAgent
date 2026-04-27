using OpenAI.Chat;

namespace TinyAgent.Core;

internal static class ChatHistoryBuilder
{
    public static IReadOnlyList<ChatMessage> Build(IReadOnlyList<HistoryEntry> history, string prompt, string systemPrompt)
    {
        var messages = new List<ChatMessage>();

        if (!string.IsNullOrWhiteSpace(systemPrompt))
        {
            messages.Add(new SystemChatMessage(systemPrompt));
        }

        messages.AddRange(history
            .Select<HistoryEntry, ChatMessage?>(entry => entry.Role switch
            {
                HistoryEntryRole.User => new UserChatMessage(entry.Content),
                HistoryEntryRole.Assistant => new AssistantChatMessage(entry.Content),
                HistoryEntryRole.ToolCall when entry.ToolName is not null => new ToolChatMessage(entry.ToolName, entry.ToolArguments ?? entry.Content),
                HistoryEntryRole.ToolResult => new AssistantChatMessage(entry.Content),
                HistoryEntryRole.ToolError => new AssistantChatMessage(entry.Content),
                _ => null
            })
            .Where(chatMessage => chatMessage is not null)
            .Cast<ChatMessage>());

        if (!string.IsNullOrWhiteSpace(prompt) &&
            !(messages.LastOrDefault() is UserChatMessage lastUserMessage &&
              string.Concat(lastUserMessage.Content.Select(part => part.Text)) == prompt))
        {
            messages.Add(new UserChatMessage(prompt));
        }

        return messages;
    }
}
