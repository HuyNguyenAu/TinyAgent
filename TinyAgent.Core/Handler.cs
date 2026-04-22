using Microsoft.Extensions.Logging;
using System.Runtime.CompilerServices;

namespace TinyAgent.Core;

#region Exceptions

public sealed class UnhandledStreamMessageException(string type, string[] expectedTypes)
    : Exception($"Expected stream message of type {string.Join(" or ", expectedTypes)} but received {type}.");

#endregion

public interface IHandler
{
    IAsyncEnumerable<IMessage> HandleAsync(State state, IMessage message, CancellationToken cancellationToken);
}

internal sealed class Handler(IInputProvider inputProvider, IOpenAIProvider openAIProvider, IMessagePublisher messagePublisher, HistorySubscriber historySubscriber, ILogger<Handler> logger) : IHandler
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
            State.ExecuteCommand => OnExecuteCommandAsync(cancellationToken),
            State.Generate => OnGenerateAsync(message, cancellationToken),
            State.InvokeExtension => OnInvokeExtensionAsync(cancellationToken),
            State.HandleError => OnHandleErrorAsync(cancellationToken),
            State.Panic => OnPanicAsync(cancellationToken),
            State.Terminated => OnTerminatedAsync(cancellationToken),
            _ => throw new InvalidOperationException($"Unhandled state: {state}")
        };
    }

    private async IAsyncEnumerable<IMessage> OnIdleAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string userInput = await inputProvider.GetUserInputAsync(cancellationToken);

        yield return new InputMessage(userInput);
    }

    private async IAsyncEnumerable<IMessage> OnParseInputAsync(IMessage message, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (message is not InputMessage inputReceivedMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(InputMessage)} but received {message.GetType().Name}");
        }

        if (inputProvider.TryParseCommand(inputReceivedMessage.Content, out string commandName))
        {
            yield return new CommandMessage(commandName, string.Empty);
        }
        else
        {
            PromptMessage promptMessage = new(inputReceivedMessage.Content);
            
            messagePublisher.Publish(promptMessage);
            
            yield return promptMessage;
        }
    }

    private static IAsyncEnumerable<IMessage> OnExecuteCommandAsync(CancellationToken cancellationToken)
        => AsyncEnumerable.Empty<IMessage>();

    private async IAsyncEnumerable<IMessage> OnGenerateAsync(IMessage message, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (message is not PromptMessage promptMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(PromptMessage)} but received {message.GetType().Name}");
        }

        await foreach (IMessage streamMessage in openAIProvider.StreamPromptAsync(promptMessage.Content, historySubscriber.History, cancellationToken))
        {
            switch (streamMessage)
            {
                case TextChunkReceivedMessage textChunkReceivedMessage:
                    messagePublisher.Publish(textChunkReceivedMessage);
                    break;
                case LengthLimitReachedMessage lengthLimitReachedMessage:
                    messagePublisher.Publish(lengthLimitReachedMessage);
                    yield return new GenerationCompletedMessage();
                    break;
                case FinalOutputMessageReceived finalOutputMessageReceived:
                    messagePublisher.Publish(finalOutputMessageReceived);
                    yield return new GenerationCompletedMessage();
                    break;
                case ToolCallReceivedMessage toolCallReceivedMessage:
                    yield return new ToolCallMessage(toolCallReceivedMessage.ToolName, toolCallReceivedMessage.Arguments);
                    break;
                default:
                    throw new UnhandledStreamMessageException(streamMessage.GetType().Name, [nameof(TextChunkReceivedMessage), nameof(ToolCallReceivedMessage), nameof(LengthLimitReachedMessage), nameof(FinalOutputMessageReceived)]);
            }
        }
    }

    private static IAsyncEnumerable<IMessage> OnInvokeExtensionAsync(CancellationToken cancellationToken)
        => AsyncEnumerable.Empty<IMessage>();

    private static IAsyncEnumerable<IMessage> OnHandleErrorAsync(CancellationToken cancellationToken)
        => AsyncEnumerable.Empty<IMessage>();

    private static IAsyncEnumerable<IMessage> OnPanicAsync(CancellationToken cancellationToken)
        => AsyncEnumerable.Empty<IMessage>();

    private static IAsyncEnumerable<IMessage> OnTerminatedAsync(CancellationToken cancellationToken)
        => AsyncEnumerable.Empty<IMessage>();
}
