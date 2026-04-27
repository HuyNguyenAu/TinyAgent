using Microsoft.Extensions.Logging;
using System.Runtime.CompilerServices;

namespace TinyAgent.Core;

#region Exceptions

public sealed class UnsupportedStreamMessageException(string type, IReadOnlyList<string> expectedTypes)
    : Exception($"Expected stream message of type {string.Join(" or ", expectedTypes)} but received {type}.");
public sealed class UnsupportedStateException(State state) : Exception($"No handler implemented for state {state}.");

#endregion

public interface IStateHandler
{
    IAsyncEnumerable<IMessage> HandleAsync(State state, IMessage incomingMessage, CancellationToken cancellationToken);
}

internal sealed class StateHandler(IInputService inputService, IOpenAIProvider openAIProvider, ISkillService skillService, IPublisher messagePublisher, ILogger<StateHandler> logger) : IStateHandler
{
    public IAsyncEnumerable<IMessage> HandleAsync(State state, IMessage incomingMessage, CancellationToken cancellationToken)
    {
        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug("Handling state: {State}", state);
        }

        return state switch
        {
            State.Idle => OnIdleAsync(cancellationToken),
            State.ParseInput => OnParseInputAsync(incomingMessage, cancellationToken),
            State.Generate => OnGenerateAsync(incomingMessage, cancellationToken),
            State.InvokeTool => OnInvokeToolAsync(incomingMessage, cancellationToken),
            _ => throw new UnsupportedStateException(state)
        };
    }

    private async IAsyncEnumerable<IMessage> OnIdleAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        yield return new UserInputMessage(await inputService.GetUserInputAsync(cancellationToken));
    }

    private async IAsyncEnumerable<IMessage> OnParseInputAsync(IMessage incomingMessage, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (incomingMessage is not UserInputMessage inputMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(UserInputMessage)} but received {incomingMessage.GetType().Name}");
        }

        if (inputService.TryParseCommand(inputMessage.Content, out string commandName))
        {
            yield return new CommandRequestMessage(commandName, string.Empty);
            yield break;
        }

        PromptRequestMessage promptMessage = new(inputMessage.Content);
        messagePublisher.Publish(promptMessage);

        yield return promptMessage;
    }

    private async IAsyncEnumerable<IMessage> OnGenerateAsync(IMessage incomingMessage, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (incomingMessage is not PromptRequestMessage promptMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(PromptRequestMessage)} but received {incomingMessage.GetType().Name}");
        }

        await foreach (IMessage streamMessage in openAIProvider.StreamPromptAsync(promptMessage.Content, cancellationToken))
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
        messagePublisher.Publish(textChunk);
        return null;
    }

    private IMessage HandleGenerateCompletion(IMessage completionMessage)
    {
        messagePublisher.Publish(completionMessage);
        return new GenerationCompletedMessage();
    }

    private async IAsyncEnumerable<IMessage> OnInvokeToolAsync(IMessage incomingMessage, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (incomingMessage is not ToolInvocationMessage toolInvocationMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(ToolInvocationMessage)} but received {incomingMessage.GetType().Name}");
        }

        (string result, string? error) = await ExecuteToolInvocationAsync(toolInvocationMessage, cancellationToken);

        yield return CreateToolInvocationResponse(result, error);
    }

    private async Task<(string Result, string? Error)> ExecuteToolInvocationAsync(ToolInvocationMessage toolInvocationMessage, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(toolInvocationMessage.Arguments))
            {
                SkillMessage? skill = skillService.GetSkill(toolInvocationMessage.Name);

                if (skill is null)
                {
                    return ($"Skill '{toolInvocationMessage.Name}' not found.", null);
                }

                return (skill.Body ?? string.Empty, null);
            }

            string result = await skillService.ExecuteSkillAsync(toolInvocationMessage.Name, toolInvocationMessage.Arguments, cancellationToken);
            return (result, null);
        }
        catch (Exception e)
        {
            return (string.Empty, e.Message);
        }
    }

    private static IMessage CreateToolInvocationResponse(string result, string? error)
    {
        return error is null
            ? new ToolInvocationResultMessage(result)
            : new ToolInvocationErrorMessage($"Error executing skill: {error}");
    }
}
