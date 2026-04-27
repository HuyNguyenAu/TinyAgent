using System.Runtime.CompilerServices;

namespace TinyAgent.Core.Runtime.States;

internal sealed class GenerateStateHandler : IStateProcessor
{
    private readonly IOpenAIProvider _openAIProvider;
    private readonly IPublisher _messagePublisher;

    public GenerateStateHandler(IOpenAIProvider openAIProvider, IPublisher messagePublisher)
    {
        (_openAIProvider, _messagePublisher) = (openAIProvider, messagePublisher);
    }

    public async IAsyncEnumerable<IMessage> HandleAsync(IMessage incomingMessage, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (incomingMessage is not PromptRequestMessage promptMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(PromptRequestMessage)} but received {incomingMessage.GetType().Name}");
        }

        await foreach (IMessage streamMessage in _openAIProvider.StreamPromptAsync(promptMessage.Content, cancellationToken))
        {
            switch (streamMessage)
            {
                case AssistantTextChunkMessage textChunk:
                    _messagePublisher.Publish(textChunk);
                    break;
                case TextLengthLimitReachedMessage:
                case FinalAssistantOutputMessage:
                    _messagePublisher.Publish(streamMessage);
                    yield return new GenerationCompletedMessage();
                    break;
                case OpenAIToolCallMessage toolCall:
                    yield return new ToolInvocationMessage(toolCall.ToolName, toolCall.Arguments);
                    break;
                default:
                    throw new UnsupportedStreamMessageException(
                        streamMessage.GetType().Name,
                        [nameof(AssistantTextChunkMessage), nameof(OpenAIToolCallMessage), nameof(TextLengthLimitReachedMessage), nameof(FinalAssistantOutputMessage)]
                    );
            }
        }
    }
}
