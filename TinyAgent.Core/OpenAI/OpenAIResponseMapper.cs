using OpenAI.Chat;
using System.Text;

namespace TinyAgent.Core.OpenAI;

internal static class OpenAIResponseMapper
{
    public static void UpdateToolCalls(Dictionary<int, (string ToolId, StringBuilder Name, StringBuilder Args)> toolCalls, StreamingChatToolCallUpdate toolUpdate)
    {
        if (!toolCalls.TryGetValue(toolUpdate.Index, out (string ToolId, StringBuilder Name, StringBuilder Args) toolCall))
        {
            toolCall = (string.Empty, new StringBuilder(), new StringBuilder());
            toolCalls[toolUpdate.Index] = toolCall;
        }

        if (!string.IsNullOrEmpty(toolUpdate.ToolCallId))
        {
            toolCall.ToolId = toolUpdate.ToolCallId;
        }

        if (!string.IsNullOrEmpty(toolUpdate.FunctionName) && toolCall.Name.Length == 0)
        {
            _ = toolCall.Name.Append(toolUpdate.FunctionName);
        }

        _ = toolCall.Args.Append(toolUpdate.FunctionArgumentsUpdate);
    }

    public static bool ShouldSkipFinalContentPart(StreamingChatCompletionUpdate update, ChatMessageContentPart part)
    {
        return (update.FinishReason is ChatFinishReason.Length or ChatFinishReason.Stop)
                && part == update.ContentUpdate.LastOrDefault();
    }

    public static IMessage[] BuildFinishMessages(StreamingChatCompletionUpdate update, Dictionary<int, (string ToolId, StringBuilder Name, StringBuilder Args)> toolCalls)
    {
        return update.FinishReason switch
        {
            ChatFinishReason.ToolCalls => [.. toolCalls.Values.Select(toolCall => new OpenAIToolCallMessage(toolCall.ToolId, toolCall.Name.ToString(), toolCall.Args.ToString()) as IMessage)],
            ChatFinishReason.Length => [new TextLengthLimitReachedMessage(update.ContentUpdate.LastOrDefault()?.Text ?? string.Empty)],
            ChatFinishReason.Stop => [new FinalAssistantOutputMessage(update.ContentUpdate.LastOrDefault()?.Text ?? string.Empty)],
            _ => []
        };
    }
}
