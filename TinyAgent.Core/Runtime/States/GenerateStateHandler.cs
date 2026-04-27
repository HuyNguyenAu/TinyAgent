using System.Runtime.CompilerServices;

namespace TinyAgent.Core;

internal sealed class GenerateStateHandler : IStateProcessor
{
    private readonly IOpenAIProvider _openAIProvider;
    private readonly IPublisher _messagePublisher;

    public GenerateStateHandler(IOpenAIProvider openAIProvider, IPublisher messagePublisher)
    {
        _openAIProvider = openAIProvider;
        _messagePublisher = messagePublisher;
    }

    public State State => State.Generate;

    public async IAsyncEnumerable<IMessage> HandleAsync(IMessage incomingMessage, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (incomingMessage is not PromptRequestMessage promptMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(PromptRequestMessage)} but received {incomingMessage.GetType().Name}");
        }

        await foreach (IMessage streamMessage in _openAIProvider.StreamPromptAsync(promptMessage.Content, cancellationToken))
        {
            IMessage? nextMessage = BuildGenerateResponse(streamMessage);

            if (nextMessage is not null)
            {
                yield return nextMessage;
            }
        }
    }

    private IMessage? BuildGenerateResponse(IMessage streamMessage)
    {
        return streamMessage switch
        {
            AssistantTextChunkMessage textChunk => HandleAssistantTextChunk(textChunk),
            TextLengthLimitReachedMessage lengthLimit => HandleGenerateCompletion(lengthLimit),
            FinalAssistantOutputMessage finalOutput => HandleGenerateCompletion(finalOutput),
            OpenAIToolCallMessage toolCall => new ToolInvocationMessage(toolCall.ToolName, toolCall.Arguments),
            _ => throw new UnsupportedStreamMessageException(
                streamMessage.GetType().Name,
                [nameof(AssistantTextChunkMessage), nameof(OpenAIToolCallMessage), nameof(TextLengthLimitReachedMessage), nameof(FinalAssistantOutputMessage)]
            )
        };
    }

    private IMessage? HandleAssistantTextChunk(AssistantTextChunkMessage textChunk)
    {
        _messagePublisher.Publish(textChunk);
        return null;
    }

    private IMessage HandleGenerateCompletion(IMessage completionMessage)
    {
        _messagePublisher.Publish(completionMessage);
        return new GenerationCompletedMessage();
    }
}
