using OpenAI.Chat;
using System.Text;

namespace TinyAgent.Core.OpenAI;

internal sealed class ToolCallState
{
    public string ToolId { get; set; } = string.Empty;
    public StringBuilder Name { get; } = new();
    public StringBuilder Args { get; } = new();

    public void EnsureName(string functionName)
    {
        if (!string.IsNullOrEmpty(functionName) && Name.Length == 0)
        {
            _ = Name.Append(functionName);
        }
    }

    public OpenAIToolCallMessage ToMessage() => new(ToolId, Name.ToString(), Args.ToString());
}

internal static class OpenAIResponseMapper
{
    public static void UpdateToolCalls(Dictionary<int, ToolCallState> toolCalls, StreamingChatToolCallUpdate toolUpdate)
    {
        if (!toolCalls.TryGetValue(toolUpdate.Index, out ToolCallState? toolCall))
        {
            toolCall = new ToolCallState();
            toolCalls[toolUpdate.Index] = toolCall;
        }

        if (!string.IsNullOrEmpty(toolUpdate.ToolCallId))
        {
            toolCall.ToolId = toolUpdate.ToolCallId;
        }

        toolCall.EnsureName(toolUpdate.FunctionName);
        _ = toolCall.Args.Append(toolUpdate.FunctionArgumentsUpdate);
    }

    public static bool ShouldSkipFinalContentPart(StreamingChatCompletionUpdate update, ChatMessageContentPart part)
    {
        return (update.FinishReason is ChatFinishReason.Length or ChatFinishReason.Stop)
            && part == update.ContentUpdate[^1];
    }

    public static IMessage[] BuildFinishMessages(StreamingChatCompletionUpdate update, Dictionary<int, ToolCallState> toolCalls)
    {
        return update.FinishReason switch
        {
            ChatFinishReason.ToolCalls => [.. toolCalls.Values.Select(toolCall => toolCall.ToMessage())],
            ChatFinishReason.Length => [new TextLengthLimitReachedMessage(GetFinalText(update))],
            ChatFinishReason.Stop => [new FinalAssistantOutputMessage(GetFinalText(update))],
            _ => []
        };
    }

    private static string GetFinalText(StreamingChatCompletionUpdate update)
    {
        return update.ContentUpdate[^1].Text;
    }
}
