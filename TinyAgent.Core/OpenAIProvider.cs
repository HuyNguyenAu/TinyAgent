using OpenAI.Chat;
using System.ClientModel;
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
                if (!toolCalls.TryGetValue(toolUpdate.Index, out (StringBuilder Name, StringBuilder Args) toolCall))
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

            bool isFinishReasonStopOrLength = update.FinishReason == ChatFinishReason.Length || update.FinishReason == ChatFinishReason.Stop;
        
            foreach (ChatMessageContentPart part in update.ContentUpdate)
            {
                if (isFinishReasonStopOrLength && part == update.ContentUpdate.LastOrDefault())
                {
                    continue;
                }

                yield return new AssistantTextChunkMessage(part.Text);
            }

            string finalContentPart = update.ContentUpdate.LastOrDefault()?.Text ?? string.Empty;

            if (update.FinishReason == ChatFinishReason.ToolCalls)
            {
                foreach ((StringBuilder Name, StringBuilder Args) in toolCalls.Values)
                {
                    yield return new OpenAIToolCallMessage(Name.ToString(), Args.ToString());
                }
            }
            else if (update.FinishReason == ChatFinishReason.Length)
            {
                yield return new TextLengthLimitReachedMessage(finalContentPart);
            }
            else if (update.FinishReason == ChatFinishReason.Stop)
            {
                yield return new FinalAssistantOutputMessage(finalContentPart);
            }
        }
    }

    private static IReadOnlyList<ChatMessage> BuildChatMessages(IReadOnlyList<HistoryEntry> history, string prompt, string systemPrompt)
    {
        List<ChatMessage> messages = [];

        if (!string.IsNullOrWhiteSpace(systemPrompt))
        {
            messages.Add(new SystemChatMessage(systemPrompt));
        }

        foreach (HistoryEntry entry in history)
        {
            ChatMessage? chatMessage = entry.Role switch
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

            if (chatMessage is not null)
            {
                messages.Add(chatMessage);
            }
        }

        bool hasPromptInHistory = messages.LastOrDefault() is UserChatMessage lastUserMessage && string.Concat(lastUserMessage.Content.Select(part => part.Text)) == prompt;

        if (!string.IsNullOrWhiteSpace(prompt) && !hasPromptInHistory)
        {
            messages.Add(new UserChatMessage(prompt));
        }

        return messages;
    }
}
