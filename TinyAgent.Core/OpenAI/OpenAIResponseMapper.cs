using OpenAI.Chat;
using System.Text;

namespace TinyAgent.Core;

internal static class OpenAIResponseMapper
{
    public static void UpdateToolCalls(Dictionary<int, (StringBuilder Name, StringBuilder Args)> toolCalls, StreamingChatToolCallUpdate toolUpdate)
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

    public static bool ShouldSkipFinalContentPart(StreamingChatCompletionUpdate update, ChatMessageContentPart part)
        => (update.FinishReason is ChatFinishReason.Length or ChatFinishReason.Stop)
            && part == update.ContentUpdate.LastOrDefault();

    public static IEnumerable<IMessage> BuildFinishMessages(StreamingChatCompletionUpdate update, Dictionary<int, (StringBuilder Name, StringBuilder Args)> toolCalls)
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
}
