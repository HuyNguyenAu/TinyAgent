using OpenAI.Chat;
using System.ClientModel;
using System.Runtime.CompilerServices;
using TinyAgent.Core.Tools;

namespace TinyAgent.Core.OpenAI;

public sealed record AssistantTextChunkMessage(string Content) : IMessage;
public sealed record TextLengthLimitReachedMessage(string Content) : IMessage;
public sealed record FinalAssistantOutputMessage(string Content) : IMessage;
public sealed record OpenAIToolCallMessage(string ToolId, string ToolName, string Arguments) : IMessage;

public interface IOpenAIProvider
{
    IAsyncEnumerable<IMessage> StreamPromptAsync(string? prompt, CancellationToken cancellationToken);
}

internal sealed class OpenAIProvider(ChatClient client, IHistoryConsumer historyConsumer, IToolCatalog toolCatalog, ISystemPromptService systemPromptService) : IOpenAIProvider
{
    public async IAsyncEnumerable<IMessage> StreamPromptAsync(string? prompt, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ChatCompletionOptions options = new();

        foreach (ITool tool in toolCatalog.GetTools())
        {
            options.Tools.Add(ChatTool.CreateFunctionTool(tool.Name, tool.Description));
        }

        Dictionary<int, ToolCallState> toolCalls = [];
        ChatMessage[] chatMessages = ChatHistoryBuilder.Build(historyConsumer.GetHistory(), prompt, systemPromptService.GetSystemPrompt());
        AsyncCollectionResult<StreamingChatCompletionUpdate> updates = client.CompleteChatStreamingAsync(chatMessages, options, cancellationToken: cancellationToken);

        await foreach (StreamingChatCompletionUpdate update in updates)
        {
            foreach (StreamingChatToolCallUpdate toolUpdate in update.ToolCallUpdates)
            {
                toolCalls = OpenAIResponseMapper.UpdateToolCalls(toolCalls, toolUpdate);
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
