namespace TinyAgent.Core.Messaging;

internal sealed class ConsoleConsumer : IConsumer
{
    private bool isFirstAssistantChunk = true;

    public void OnMessage(IMessage message)
    {
        switch (message)
        {
            case AssistantTextChunkMessage textChunkReceivedMessage:
                if (isFirstAssistantChunk)
                {
                    Console.Write("Assistant: ");
                    isFirstAssistantChunk = false;
                }

                Console.Write(textChunkReceivedMessage.Content);
                break;
            case TextLengthLimitReachedMessage lengthLimitReachedMessage:
                isFirstAssistantChunk = true;
                Console.WriteLine(lengthLimitReachedMessage.Content);
                break;
            case FinalAssistantOutputMessage finalOutputMessageReceived:
                isFirstAssistantChunk = true;
                Console.WriteLine(finalOutputMessageReceived.Content);
                break;
        }
    }
}
