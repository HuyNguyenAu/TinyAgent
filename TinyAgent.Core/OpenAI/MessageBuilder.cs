using OpenAI.Chat;

namespace TinyAgent.Core.OpenAI;

internal static class MessageBuilder
{
    public static IEnumerable<ChatMessage> Build(SessionEntry[] entries, string? prompt, string systemPrompt)
    {
        List<ChatMessage> messages = [];

        if (!string.IsNullOrWhiteSpace(systemPrompt))
        {
            messages.Add(new SystemChatMessage(systemPrompt));
        }

        messages.AddRange(entries.Select(BuildMessage));

        TryAppendPrompt(messages, prompt);

        return messages;
    }

    private static ChatMessage BuildMessage(SessionEntry entry)
    {
        return entry.Role switch
        {
            SessionEntryRole.System => new SystemChatMessage(entry.Content),
            SessionEntryRole.User => new UserChatMessage(entry.Content),
            SessionEntryRole.Assistant => new AssistantChatMessage(entry.Content),
            SessionEntryRole.Developer => new SystemChatMessage(entry.Content),
            SessionEntryRole.ToolCall => BuildToolCallMessage(entry),
            SessionEntryRole.ToolResult => BuildToolResultMessage(entry),
            SessionEntryRole.ToolError => BuildToolResultMessage(entry),
            _ => throw new NotImplementedException($"Unexpected history entry role: {entry.Role}")
        };
    }

    private static AssistantChatMessage BuildToolCallMessage(SessionEntry entry)
    {
        ChatToolCall toolCall = ChatToolCall.CreateFunctionToolCall(
            entry.ToolId ?? string.Empty,
            entry.ToolName ?? string.Empty,
            BinaryData.FromString(entry.ToolArguments ?? string.Empty)
        );

        AssistantChatMessage message = new([toolCall]);
        if (!string.IsNullOrWhiteSpace(entry.Content))
        {
            message.Content.Add(ChatMessageContentPart.CreateTextPart(entry.Content));
        }

        return message;
    }

    private static ToolChatMessage BuildToolResultMessage(SessionEntry entry)
    {
        return new(entry.ToolId ?? string.Empty, entry.Content);
    }

    private static void TryAppendPrompt(List<ChatMessage> messages, string? prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
        {
            return;
        }

        if (messages.LastOrDefault() is not UserChatMessage)
        {
            messages.Add(new UserChatMessage(prompt));
        }
    }
}

