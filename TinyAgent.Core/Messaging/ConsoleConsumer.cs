namespace TinyAgent.Core.Messaging;

internal sealed class ConsoleConsumer : IConsumer
{
    private bool isFirstAssistantMessage = true;

    public void OnMessage(IMessage message)
    {
        switch (message)
        {
            case AssistantTextChunkMessage textChunkReceivedMessage:
                WriteAssistantText(textChunkReceivedMessage.Content);
                break;
            case TextLengthLimitReachedMessage lengthLimitReachedMessage:
                WriteLineAndReset(lengthLimitReachedMessage.Content);
                break;
            case FinalAssistantOutputMessage finalOutputMessageReceived:
                WriteLineAndReset(finalOutputMessageReceived.Content);
                break;
        }
    }

    private void WriteAssistantText(string content)
    {
        if (isFirstAssistantMessage)
        {
            Console.Write("Assistant: ");
            isFirstAssistantMessage = false;
        }

        Console.Write(content);
    }

    private void WriteLineAndReset(string content)
    {
        isFirstAssistantMessage = true;
        Console.WriteLine(content);
    }
}
