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
        IReadOnlyList<ChatMessage> chatMessages = ChatHistoryBuilder.Build(historyConsumer.GetHistory(), prompt, systemPrompt);

        AsyncCollectionResult<StreamingChatCompletionUpdate> updates = client.CompleteChatStreamingAsync(chatMessages, cancellationToken: cancellationToken);
        Dictionary<int, (StringBuilder Name, StringBuilder Args)> toolCalls = [];

        await foreach (StreamingChatCompletionUpdate update in updates)
        {
            foreach (StreamingChatToolCallUpdate toolUpdate in update.ToolCallUpdates)
            {
                OpenAIResponseMapper.UpdateToolCalls(toolCalls, toolUpdate);
            }

            foreach (ChatMessageContentPart part in update.ContentUpdate)
            {
                if (OpenAIResponseMapper.ShouldSkipFinalContentPart(update, part))
                {
                    continue;
                }

                yield return new AssistantTextChunkMessage(part.Text);
            }

            foreach (IMessage finishMessage in OpenAIResponseMapper.BuildFinishMessages(update, toolCalls))
            {
                yield return finishMessage;
            }
        }
    }
}
