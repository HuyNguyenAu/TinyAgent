using Microsoft.Extensions.Logging;
using System.Runtime.CompilerServices;

namespace TinyAgent.Core;

#region Exceptions

public sealed class UnhandledStreamMessageException(string type, IReadOnlyList<string> expectedTypes)
    : Exception($"Expected stream message of type {string.Join(" or ", expectedTypes)} but received {type}.");

#endregion

public interface IHandler
{
    IAsyncEnumerable<IMessage> HandleAsync(State state, IMessage message, CancellationToken cancellationToken);
}

internal sealed class Handler(IInputProvider inputProvider, IOpenAIProvider openAIProvider, IPublisher messagePublisher, ILogger<Handler> logger) : IHandler
{
    public IAsyncEnumerable<IMessage> HandleAsync(State state, IMessage message, CancellationToken cancellationToken)
    {
        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug("Handling state: {State}", state);
        }
        return state switch
        {
            State.Idle => OnIdleAsync(cancellationToken),
            State.ParseInput => OnParseInputAsync(message, cancellationToken),
            State.Generate => OnGenerateAsync(message, cancellationToken),
            _ => AsyncEnumerable.Empty<IMessage>()
        };
    }

    private async IAsyncEnumerable<IMessage> OnIdleAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        yield return new InputMessage(await inputProvider.GetUserInputAsync(cancellationToken));
    }

    private async IAsyncEnumerable<IMessage> OnParseInputAsync(IMessage message, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (message is not InputMessage inputMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(InputMessage)} but received {message.GetType().Name}");
        }

        if (inputProvider.TryParseCommand(inputMessage.Content, out string commandName))
        {
            yield return new CommandMessage(commandName, string.Empty);
            yield break;
        }

        PromptMessage promptMessage = new(inputMessage.Content);
        messagePublisher.Publish(promptMessage);

        yield return promptMessage;
    }

    private async IAsyncEnumerable<IMessage> OnGenerateAsync(IMessage message, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (message is not PromptMessage promptMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(PromptMessage)} but received {message.GetType().Name}");
        }

        await foreach (IMessage streamMessage in openAIProvider.StreamPromptAsync(promptMessage.Content, cancellationToken))
        {
            switch (streamMessage)
            {
                case TextChunkReceivedMessage textChunk:
                    messagePublisher.Publish(textChunk);
                    break;
                case LengthLimitReachedMessage lengthLimit:
                    messagePublisher.Publish(lengthLimit);
                    yield return new GenerationCompletedMessage();
                    break;
                case FinalOutputMessageReceived finalOutput:
                    messagePublisher.Publish(finalOutput);
                    yield return new GenerationCompletedMessage();
                    break;
                case ToolCallReceivedMessage toolCall:
                    yield return new ToolCallMessage(toolCall.ToolName, toolCall.Arguments);
                    break;
                default:
                    throw new UnhandledStreamMessageException(
                        streamMessage.GetType().Name,
                        [nameof(TextChunkReceivedMessage), nameof(ToolCallReceivedMessage), nameof(LengthLimitReachedMessage), nameof(FinalOutputMessageReceived)]
                    );
            }
        }
    }
}
