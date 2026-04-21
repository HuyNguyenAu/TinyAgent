using OpenAI.Chat;
using System.ClientModel;
using System.Runtime.CompilerServices;
using System.Text;

namespace TinyAgent.Core;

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

            for (int i = 0; i < update.ContentUpdate.Count; i++)
            {
                ChatMessageContentPart part = update.ContentUpdate[i];
                bool isLastPart = i >= update.ContentUpdate.Count - 1;

                if (update.FinishReason is null || !isLastPart)
                {
                    yield return new TextChunkReceivedMessage(part.Text);
                }
                else if (update.FinishReason == ChatFinishReason.ToolCalls)
                {
                    foreach (int index in toolCalls.Keys)
                    {
                        (StringBuilder name, StringBuilder args) = toolCalls[index];

                        yield return new ExtensionCallMessage(name.ToString(), args.ToString());
                    }
                }
                else if (update.FinishReason == ChatFinishReason.Length)
                {
                    yield return new LengthLimitReachedMessage(part.Text);
                }
                else if (update.FinishReason == ChatFinishReason.Stop)
                {
                    yield return new FinalOutputMessageReceived(part.Text);
                }
            }
        }
    }
}
