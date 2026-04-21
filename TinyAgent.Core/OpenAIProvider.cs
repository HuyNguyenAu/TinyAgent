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

        StringBuilder content = new();

        var toolNames = new Dictionary<int, string>();
        var toolArguments = new Dictionary<int, StringBuilder>();

        await foreach (StreamingChatCompletionUpdate update in updates)
        {
            foreach (ChatMessageContentPart part in update.ContentUpdate)
            {
                content.Append(part.Text);

                yield return new TextChunkReceivedMessage(part.Text);
            }

            foreach (StreamingChatToolCallUpdate toolUpdate in update.ToolCallUpdates)
            {
                if (toolUpdate.FunctionName is not null)
                {
                    toolNames[toolUpdate.Index] = toolUpdate.FunctionName;
                }

                if (!toolArguments.ContainsKey(toolUpdate.Index))
                {
                    toolArguments[toolUpdate.Index] = new StringBuilder();
                }

                toolArguments[toolUpdate.Index].Append(toolUpdate.FunctionArgumentsUpdate);
            }

            if (update.FinishReason == ChatFinishReason.Stop)
            {
                yield return new FinalOutputMessageReceived(content.ToString());
            }
            else if (update.FinishReason == ChatFinishReason.ToolCalls)
            {
                foreach (var index in toolNames.Keys)
                {
                    yield return new ExtensionCallMessage(toolNames[index], toolArguments[index].ToString());
                }
            }
        }
    }
}
