using System.Runtime.CompilerServices;

namespace TinyAgent.Core;

internal sealed class ParseInputStateHandler : IStateProcessor
{
    private readonly IInputService _inputService;
    private readonly IPublisher _messagePublisher;

    public ParseInputStateHandler(IInputService inputService, IPublisher messagePublisher)
    {
        _inputService = inputService;
        _messagePublisher = messagePublisher;
    }

    public State State => State.ParseInput;

    public async IAsyncEnumerable<IMessage> HandleAsync(IMessage incomingMessage, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (incomingMessage is not UserInputMessage inputMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(UserInputMessage)} but received {incomingMessage.GetType().Name}");
        }

        if (_inputService.TryParseCommand(inputMessage.Content, out string commandName))
        {
            yield return new CommandRequestMessage(commandName, string.Empty);
            yield break;
        }

        PromptRequestMessage promptMessage = new(inputMessage.Content);
        _messagePublisher.Publish(promptMessage);
        yield return promptMessage;
    }
}
