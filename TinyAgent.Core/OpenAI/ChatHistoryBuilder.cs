using System.Text;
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

        messages.AddRange(Array.ConvertAll(history, BuildChatMessage));

        if (ShouldAppendPrompt(messages, prompt))
        {
            messages.Add(new UserChatMessage(prompt!));
        }

        return [.. messages];
    }

    private static ChatMessage BuildChatMessage(HistoryEntry entry) => entry.Role switch
    {
        HistoryEntryRole.System => new SystemChatMessage(entry.Content),
        HistoryEntryRole.User => new UserChatMessage(entry.Content),
        HistoryEntryRole.Assistant => new AssistantChatMessage(entry.Content),
        HistoryEntryRole.ToolCall => new ToolChatMessage(entry.ToolId, entry.ToolName, entry.ToolArguments),
        HistoryEntryRole.ToolResult => BuildToolResultMessage(entry),
        HistoryEntryRole.ToolError => BuildToolResultMessage(entry),
        _ => throw new NotImplementedException($"Unexpected history entry role: {entry.Role}")
    };

    private static ToolChatMessage BuildToolResultMessage(HistoryEntry entry)
        => new(entry.ToolId ?? string.Empty, entry.Content);

    private static bool ShouldAppendPrompt(IReadOnlyList<ChatMessage> messages, string? prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
        {
            return false;
        }

        if (messages.Count == 0)
        {
            return true;
        }

        ChatMessage lastMessage = messages[messages.Count - 1];

        if (lastMessage is not UserChatMessage lastUserMessage)
        {
            return true;
        }

        StringBuilder lastUserText = new();

        for (int i = 0; i < lastUserMessage.Content.Count; i++)
        {
            lastUserText.Append(lastUserMessage.Content[i].Text);
        }

        return lastUserText.ToString() != prompt;
    }
}
