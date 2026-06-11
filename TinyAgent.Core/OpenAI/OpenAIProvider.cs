using System.Runtime.CompilerServices;
using System.Text;
using OpenAI.Chat;

namespace TinyAgent.Core.OpenAI;

public interface IOpenAIProvider
{
    IAsyncEnumerable<IMessage> StreamPromptAsync(string? prompt, CancellationToken cancellationToken);
}

internal sealed class OpenAIProvider(ChatClient client, ISessionStore sessionStore, IToolCatalog toolCatalog, ISystemPromptService systemPromptService) : IOpenAIProvider
{
    public async IAsyncEnumerable<IMessage> StreamPromptAsync(string? prompt, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ChatCompletionOptions options = new()
        {
            AllowParallelToolCalls = false
        };

        foreach (ITool tool in toolCatalog.GetTools())
        {
            options.Tools.Add(ChatTool.CreateFunctionTool(tool.Name, tool.Description));
        }

        Dictionary<int, ToolCallState> toolCalls = [];
        IEnumerable<ChatMessage> chatMessages = MessageBuilder.Build(sessionStore.GetEntries(), prompt, systemPromptService.GetSystemPrompt());

        await foreach (StreamingChatCompletionUpdate update in client.CompleteChatStreamingAsync(chatMessages, options, cancellationToken: cancellationToken))
        {
            foreach (StreamingChatToolCallUpdate toolUpdate in update.ToolCallUpdates)
            {
                UpdateToolCalls(toolCalls, toolUpdate);
            }

            for (int i = 0; i < update.ContentUpdate.Count; i++)
            {
                if (ShouldSkipFinalContentPart(update, i))
                {
                    continue;
                }

                yield return new OpenAITextYielded(update.ContentUpdate[i].Text);
            }

            foreach (IMessage message in BuildFinishMessages(update, toolCalls))
            {
                yield return message;
            }
        }
    }

    private static void UpdateToolCalls(Dictionary<int, ToolCallState> toolCalls, StreamingChatToolCallUpdate toolUpdate)
    {
        if (!toolCalls.TryGetValue(toolUpdate.Index, out ToolCallState? toolCall))
        {
            toolCall = new ToolCallState { ToolId = toolUpdate.ToolCallId };
            toolCalls[toolUpdate.Index] = toolCall;
        }

        toolCall.EnsureName(toolUpdate.FunctionName);
        toolCall.Args.Append(toolUpdate.FunctionArgumentsUpdate);
    }

    private static bool ShouldSkipFinalContentPart(StreamingChatCompletionUpdate update, int partIndex)
    {
        return (update.FinishReason is ChatFinishReason.Length or ChatFinishReason.Stop or ChatFinishReason.ToolCalls) && partIndex == update.ContentUpdate.Count - 1;
    }

    private static IEnumerable<IMessage> BuildFinishMessages(StreamingChatCompletionUpdate update, Dictionary<int, ToolCallState> toolCalls)
    {
        return update.FinishReason switch
        {
            ChatFinishReason.ToolCalls => toolCalls.Values.Select(toolCall => (IMessage)toolCall.ToEvent()).Append(new OpenAIGenerationCompleted(GetFinalText(update), "tool_calls")),
            ChatFinishReason.Length => [new OpenAIGenerationCompleted(GetFinalText(update), "length")],
            ChatFinishReason.Stop => [new OpenAIGenerationCompleted(GetFinalText(update), "stop")],
            _ => []
        };
    }

    private static string GetFinalText(StreamingChatCompletionUpdate update)
    {
        return update.ContentUpdate.Count == 0 ? string.Empty : update.ContentUpdate[^1].Text;
    }

    private sealed class ToolCallState
    {
        public required string ToolId { get; init; }
        public StringBuilder Name { get; } = new();
        public StringBuilder Args { get; } = new();

        public void EnsureName(string functionName)
        {
            if (!string.IsNullOrEmpty(functionName) && Name.Length == 0)
            {
                Name.Append(functionName);
            }
        }

        public OpenAIToolCallRequested ToEvent()
        {
            return new(ToolId, Name.ToString(), Args.ToString(), string.Empty);
        }
    }
}

