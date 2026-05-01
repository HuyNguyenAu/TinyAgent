using System.Runtime.CompilerServices;

namespace TinyAgent.Core.Runtime.Processors;

internal class ParseInputStateProcessor(IInputService inputService, IPublisher messagePublisher) : IStateProcessor
{
    public async IAsyncEnumerable<IMessage> ProcessAsync(IMessage incomingMessage, [EnumeratorCancellation] CancellationToken cancellationToken)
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
}
