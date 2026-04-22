using OpenAI.Chat;
using System.ClientModel;
using System.Runtime.CompilerServices;
using System.Text;

namespace TinyAgent.Core;

#region Messages

public sealed record TextChunkReceivedMessage(string Content): IMessage;
public sealed record LengthLimitReachedMessage(string Content): IMessage;
public sealed record FinalOutputMessageReceived(string Content): IMessage;
public sealed record ToolCallReceivedMessage(string ToolName, string Arguments): IMessage;

#endregion

public interface IOpenAIProvider
{
    IAsyncEnumerable<IMessage> StreamPromptAsync(string prompt, CancellationToken cancellationToken);
}

internal sealed class OpenAIProvider(ChatClient client) : IOpenAIProvider
{
    public async IAsyncEnumerable<IMessage> StreamPromptAsync(string prompt, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        AsyncCollectionResult<StreamingChatCompletionUpdate> updates =
            client.CompleteChatStreamingAsync([new UserChatMessage(prompt)], cancellationToken: cancellationToken);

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
}
