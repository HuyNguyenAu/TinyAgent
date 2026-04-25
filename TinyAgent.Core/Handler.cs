using Microsoft.Extensions.Logging;
using System.Runtime.CompilerServices;

namespace TinyAgent.Core;

#region Exceptions

public sealed class UnhandledStreamMessageException(string type, IReadOnlyList<string> expectedTypes)
    : Exception($"Expected stream message of type {string.Join(" or ", expectedTypes)} but received {type}.");
public sealed class UnhandledStateException(State state) : Exception($"No handler implemented for state {state}.");

#endregion

public interface IHandler
{
    IAsyncEnumerable<IMessage> HandleAsync(State state, IMessage message, CancellationToken cancellationToken);
}

internal sealed class Handler(IInputService inputService, IOpenAIProvider openAIProvider, ISkillService skillService, IPublisher messagePublisher, ILogger<Handler> logger) : IHandler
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
            State.InvokeExtension => OnInvokeExtensionAsync(message, cancellationToken),
            _ => throw new UnhandledStateException(state)
        };
    }

    private async IAsyncEnumerable<IMessage> OnIdleAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        yield return new InputMessage(await inputService.GetUserInputAsync(cancellationToken));
    }

    private async IAsyncEnumerable<IMessage> OnParseInputAsync(IMessage message, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (message is not InputMessage inputMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(InputMessage)} but received {message.GetType().Name}");
        }

        if (inputService.TryParseCommand(inputMessage.Content, out string commandName))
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
                    yield return new ExtensionCallMessage(toolCall.ToolName, toolCall.Arguments);
                    break;
                default:
                    throw new UnhandledStreamMessageException(
                        streamMessage.GetType().Name,
                        [nameof(TextChunkReceivedMessage), nameof(ToolCallReceivedMessage), nameof(LengthLimitReachedMessage), nameof(FinalOutputMessageReceived)]
                    );
            }
        }
    }

    private async IAsyncEnumerable<IMessage> OnInvokeExtensionAsync(IMessage message, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (message is not ExtensionCallMessage extensionCallMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(ExtensionCallMessage)} but received {message.GetType().Name}");
        }

        string result = string.Empty;
        string? error = null;

        try
        {
            result = await skillService.ExecuteSkillAsync(extensionCallMessage.FileName, extensionCallMessage.Arguments, cancellationToken);
        }
        catch (Exception e)
        {
            error = e.Message;
        }

        if (error is null)
        {
            yield return new ExtensionResultMessage(result);
        }
        else
        {
            yield return new ExtensionErrorMessage($"Error executing skill: {error}");
        }
    }
}
