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
            switch (streamMessage)
            {
                case AssistantTextChunkMessage textChunk:
                    messagePublisher.Publish(textChunk);
                    break;
                case TextLengthLimitReachedMessage lengthLimit:
                    messagePublisher.Publish(lengthLimit);
                    yield return new GenerationCompletedMessage();
                    break;
                case FinalAssistantOutputMessage finalOutput:
                    messagePublisher.Publish(finalOutput);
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

    private async IAsyncEnumerable<IMessage> OnInvokeToolAsync(IMessage incomingMessage, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (incomingMessage is not ToolInvocationMessage toolInvocationMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(ToolInvocationMessage)} but received {incomingMessage.GetType().Name}");
        }

        string result = string.Empty;
        string? error = null;

        try
        {
            if (string.IsNullOrWhiteSpace(toolInvocationMessage.Arguments))
            {
                SkillMessage? skill = skillService.GetSkill(toolInvocationMessage.Name);

                if (skill is null)
                {
                    result = $"Skill '{toolInvocationMessage.Name}' not found.";
                }
                else
                {
                    result = skill.Body ?? string.Empty;
                }

            }
            else
            {
                result = await skillService.ExecuteSkillAsync(toolInvocationMessage.Name, toolInvocationMessage.Arguments, cancellationToken);
            }
        }
        catch (Exception e)
        {
            error = e.Message;
        }

        if (error is null)
        {
            yield return new ToolInvocationResultMessage(result);
        }
        else
        {
            yield return new ToolInvocationErrorMessage($"Error executing skill: {error}");
        }
    }
}
