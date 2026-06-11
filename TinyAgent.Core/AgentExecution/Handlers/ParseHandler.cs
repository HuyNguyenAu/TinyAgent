namespace TinyAgent.Core.AgentExecution.Handlers;

internal sealed class ParseHandler(ICommandParser commandParser) : IHandler
{
    public AgentState State => AgentState.Parse;

    public Task<IMessage> HandleAsync(IMessage @event, CancellationToken cancellationToken)
    {
        try
        {
            if (@event is not UserInputReceived userInputReceived)
            {
                throw new ArgumentException($"Expected {nameof(UserInputReceived)} but got {@event.GetType().Name}");
            }

            if (commandParser.TryParseCommand(userInputReceived.Content, out string? commandName))
            {
                return Task.FromResult<IMessage>(new CommandRequested(commandName, string.Empty));
            }

            return Task.FromResult<IMessage>(new PromptRequested(userInputReceived.Content));
        }
        catch (Exception ex)
        {
            return Task.FromResult<IMessage>(new ErrorOccurred("An error occurred in parse state handler.", false, ex));
        }
    }
}

