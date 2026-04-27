using OpenAI.Chat;
using System.ClientModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace TinyAgent.Core;

#region Messages

public sealed record AssistantTextChunkMessage(string Content) : IMessage;
public sealed record TextLengthLimitReachedMessage(string Content) : IMessage;
public sealed record FinalAssistantOutputMessage(string Content) : IMessage;
public sealed record OpenAIToolCallMessage(string ToolName, string Arguments) : IMessage;

#endregion

public interface IOpenAIProvider
{
    IAsyncEnumerable<IMessage> StreamPromptAsync(string prompt, CancellationToken cancellationToken);
}

internal sealed class OpenAIProvider(ChatClient client, IHistoryConsumer historyConsumer, ISystemPromptService systemPromptService) : IOpenAIProvider
{
    public async IAsyncEnumerable<IMessage> StreamPromptAsync(
        string prompt,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string systemPrompt = systemPromptService.GetSystemPrompt();
        IReadOnlyList<ChatMessage> chatMessages = BuildChatMessages(historyConsumer.GetHistory(), prompt, systemPrompt);

        AsyncCollectionResult<StreamingChatCompletionUpdate> updates = client.CompleteChatStreamingAsync(chatMessages, cancellationToken: cancellationToken);
        Dictionary<int, (StringBuilder Name, StringBuilder Args)> toolCalls = [];

        await foreach (StreamingChatCompletionUpdate update in updates)
        {
            foreach (StreamingChatToolCallUpdate toolUpdate in update.ToolCallUpdates)
            {
                UpdateToolCalls(toolCalls, toolUpdate);
            }

            foreach (ChatMessageContentPart part in update.ContentUpdate)
            {
                if (ShouldSkipFinalContentPart(update, part))
                {
                    continue;
                }

                yield return new AssistantTextChunkMessage(part.Text);
            }

            foreach (IMessage finishMessage in BuildFinishMessages(update, toolCalls))
            {
                yield return finishMessage;
            }
        }
    }

    private static void UpdateToolCalls(Dictionary<int, (StringBuilder Name, StringBuilder Args)> toolCalls, StreamingChatToolCallUpdate toolUpdate)
    {
        if (!toolCalls.TryGetValue(toolUpdate.Index, out var toolCall))
        {
            toolCall = (new StringBuilder(), new StringBuilder());
            toolCalls[toolUpdate.Index] = toolCall;
        }

        if (!string.IsNullOrEmpty(toolUpdate.FunctionName) && toolCall.Name.Length == 0)
        {
            toolCall.Name.Append(toolUpdate.FunctionName);
        }

        toolCall.Args.Append(toolUpdate.FunctionArgumentsUpdate);
    }

    private static bool ShouldSkipFinalContentPart(StreamingChatCompletionUpdate update, ChatMessageContentPart part)
        => (update.FinishReason is ChatFinishReason.Length or ChatFinishReason.Stop)
            && part == update.ContentUpdate.LastOrDefault();

    private static IEnumerable<IMessage> BuildFinishMessages(StreamingChatCompletionUpdate update, Dictionary<int, (StringBuilder Name, StringBuilder Args)> toolCalls)
    {
        string finalContentPart = update.ContentUpdate.LastOrDefault()?.Text ?? string.Empty;

        return update.FinishReason switch
        {
            ChatFinishReason.ToolCalls => toolCalls.Values.Select(toolCall =>
                new OpenAIToolCallMessage(toolCall.Name.ToString(), toolCall.Args.ToString()) as IMessage),
            ChatFinishReason.Length => [new TextLengthLimitReachedMessage(finalContentPart)],
            ChatFinishReason.Stop => [new FinalAssistantOutputMessage(finalContentPart)],
            _ => []
        };
    }

    private static IReadOnlyList<ChatMessage> BuildChatMessages(IReadOnlyList<HistoryEntry> history, string prompt, string systemPrompt)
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
