namespace TinyAgent.Core.AgentExecution.Handlers;

internal sealed class ExecuteCommandHandler : IHandler
{
    public AgentState State => AgentState.ExecuteCommand;

    public Task<IMessage> HandleAsync(IMessage @event, CancellationToken cancellationToken)
    {
        try
        {
            if (@event is not CommandRequested commandRequested)
            {
                throw new ArgumentException($"Expected {nameof(CommandRequested)} but got {@event.GetType().Name}");
            }

            return commandRequested.Name switch
            {
                Command.New => Task.FromResult<IMessage>(new SessionClearRequested()),
                Command.Quit => Task.FromResult<IMessage>(new ShutdownRequested()),
                _ => Task.FromResult<IMessage>(new ErrorOccurred($"Unknown command: {commandRequested.Name}", IsRecoverable: true))
            };
        }
        catch (Exception ex)
        {
            return Task.FromResult<IMessage>(new ErrorOccurred("An error occurred in execute command handler.", false, ex));
        }
    }
}

