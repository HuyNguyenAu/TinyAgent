using System.Runtime.CompilerServices;

namespace TinyAgent.Core.Runtime.Processors;

public sealed class UnsupportedStreamMessageException(string type, string[] expectedTypes)
    : Exception($"Expected stream message of type {string.Join(" or ", expectedTypes)} but received {type}.");

internal sealed class GenerateStateProcessor(IOpenAIProvider openAIProvider, IPublisher messagePublisher) : IStateProcessor
{
    public async IAsyncEnumerable<IMessage> ProcessAsync(IMessage incomingMessage, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string? prompt = incomingMessage switch
        {
            PromptRequestMessage promptMessage => promptMessage.Content,
            RetryMessage retryMessage => null,
            _ => throw new ArgumentException($"Expected message of type {nameof(PromptRequestMessage)} or {nameof(RetryMessage)} but received {incomingMessage.GetType().Name}")
        };

        await foreach (IMessage streamMessage in openAIProvider.StreamPromptAsync(prompt, cancellationToken))
        {
            switch (streamMessage)
            {
                case AssistantTextChunkMessage textChunk:
                    Publish(textChunk);
                    break;
                case TextLengthLimitReachedMessage:
                case FinalAssistantOutputMessage:
                    yield return HandleCompletion(streamMessage);
                    break;
                case OpenAIToolCallMessage toolCall:
                    yield return new ToolInvocationMessage(toolCall.ToolId, toolCall.ToolName, toolCall.Arguments);
                    break;
                default:
                    throw new UnsupportedStreamMessageException(
                        streamMessage.GetType().Name,
                        [nameof(AssistantTextChunkMessage), nameof(OpenAIToolCallMessage), nameof(TextLengthLimitReachedMessage), nameof(FinalAssistantOutputMessage)]
                    );
            }
        }
    }

    private void Publish(IMessage message) => messagePublisher.Publish(message);

    private GenerationCompletedMessage HandleCompletion(IMessage streamMessage)
    {
        Publish(streamMessage);
        return new GenerationCompletedMessage();
    }
}
