using OpenAI.Chat;
using System.ClientModel;
using System.Runtime.CompilerServices;
using System.Text;

namespace TinyAgent.Core.OpenAI;

public sealed record AssistantTextChunkMessage(string Content) : IMessage;
public sealed record TextLengthLimitReachedMessage(string Content) : IMessage;
public sealed record FinalAssistantOutputMessage(string Content) : IMessage;
public sealed record OpenAIToolCallMessage(string ToolId, string ToolName, string Arguments) : IMessage;

public interface IOpenAIProvider
{
    IAsyncEnumerable<IMessage> StreamPromptAsync(string? prompt, CancellationToken cancellationToken);
}

internal sealed class OpenAIProvider(ChatClient client, IHistoryConsumer historyConsumer, ISystemPromptService systemPromptService) : IOpenAIProvider
{
    public async IAsyncEnumerable<IMessage> StreamPromptAsync(string? prompt, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ChatMessage[] chatMessages = ChatHistoryBuilder.Build(historyConsumer.GetHistory(), prompt, systemPromptService.GetSystemPrompt());
        ChatTool[] tools = SkillToolMapper.BuildTools(systemPromptService.GetAvailableSkills());
        ChatCompletionOptions options = new();

        foreach (ChatTool tool in tools)
        {
            options.Tools.Add(tool);
        }

        AsyncCollectionResult<StreamingChatCompletionUpdate> updates = client.CompleteChatStreamingAsync(chatMessages, options, cancellationToken: cancellationToken);
        Dictionary<int, (string ToolId, StringBuilder Name, StringBuilder Args)> toolCalls = [];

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
