using OpenAI.Chat;
using System.ClientModel;
using System.Runtime.CompilerServices;
using System.Text;

namespace TinyAgent.Core;

#region Messages

public sealed record TextChunkReceivedMessage(string Content) : IMessage;
public sealed record LengthLimitReachedMessage(string Content) : IMessage;
public sealed record FinalOutputMessageReceived(string Content) : IMessage;
public sealed record ToolCallReceivedMessage(string ToolName, string Arguments) : IMessage;

#endregion

public interface IOpenAIProvider
{
    IAsyncEnumerable<IMessage> StreamPromptAsync(string prompt, IReadOnlyList<HistoryEntry> history, CancellationToken cancellationToken);
}

internal sealed class OpenAIProvider(ChatClient client) : IOpenAIProvider
{
    public async IAsyncEnumerable<IMessage> StreamPromptAsync(
        string prompt,
        IReadOnlyList<HistoryEntry> history,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        IReadOnlyList<ChatMessage> chatMessages = BuildChatMessages(history, prompt);

        AsyncCollectionResult<StreamingChatCompletionUpdate> updates =
            client.CompleteChatStreamingAsync(chatMessages, cancellationToken: cancellationToken);

        Dictionary<int, (StringBuilder Name, StringBuilder Args)> toolCalls = [];

        await foreach (StreamingChatCompletionUpdate update in updates)
        {
            foreach (StreamingChatToolCallUpdate toolUpdate in update.ToolCallUpdates)
            {
                if (!toolCalls.TryGetValue(toolUpdate.Index, out (StringBuilder Name, StringBuilder Args) toolCall))
                {
                    toolCall = (new StringBuilder(), new StringBuilder());
                    toolCalls[toolUpdate.Index] = toolCall;
                }

                toolCall.Name.Append(toolUpdate.FunctionName);
                toolCall.Args.Append(toolUpdate.FunctionArgumentsUpdate);
            }

            bool isFinishReasonStopOrLength = update.FinishReason == ChatFinishReason.Length || update.FinishReason == ChatFinishReason.Stop;

            foreach (ChatMessageContentPart part in update.ContentUpdate)
            {
                if (isFinishReasonStopOrLength && part == update.ContentUpdate.LastOrDefault())
                {
                    continue;
                }

                yield return new TextChunkReceivedMessage(part.Text);
            }

            string finalContentPart = update.ContentUpdate.LastOrDefault()?.Text ?? string.Empty;

            if (update.FinishReason == ChatFinishReason.ToolCalls)
            {
                foreach (int index in toolCalls.Keys)
                {
                    (StringBuilder name, StringBuilder args) = toolCalls[index];

                    yield return new ToolCallReceivedMessage(name.ToString(), args.ToString());
                }
            }
            else if (update.FinishReason == ChatFinishReason.Length)
            {
                yield return new LengthLimitReachedMessage(finalContentPart);
            }
            else if (update.FinishReason == ChatFinishReason.Stop)
            {
                yield return new FinalOutputMessageReceived(finalContentPart);
            }
        }
    }

    private static IReadOnlyList<ChatMessage> BuildChatMessages(IReadOnlyList<HistoryEntry> history, string prompt)
    {
        List<ChatMessage> messages = [];

        foreach (HistoryEntry entry in history)
        {
            ChatMessage? message = entry.Role switch
            {
                HistoryEntryRole.System => new SystemChatMessage(entry.Content),
                HistoryEntryRole.Developer => new SystemChatMessage(entry.Content),
                HistoryEntryRole.User => new UserChatMessage(entry.Content),
                HistoryEntryRole.Assistant => new AssistantChatMessage(entry.Content),
                HistoryEntryRole.ToolCall when entry.ToolName is not null => new ToolChatMessage(entry.ToolName, entry.ToolArguments ?? entry.Content),
                HistoryEntryRole.ToolResult => new AssistantChatMessage(entry.Content),
                HistoryEntryRole.ToolError => new AssistantChatMessage(entry.Content),
                _ => null
            };

            if (message is not null)
            {
                messages.Add(message);
            }
        }

        bool hasPromptInHistory = messages.LastOrDefault() is UserChatMessage lastUserMessage && string.Join("", lastUserMessage.Content.Select(part => part.Text)) == prompt;

        if (!string.IsNullOrWhiteSpace(prompt) && !hasPromptInHistory)
        {
            messages.Add(new UserChatMessage(prompt));
        }

        return messages;
    }
}
