namespace TinyAgent.Core.AgentExecution.Handlers;

internal sealed class IdleHandler(ITerminal terminal) : IHandler
{
    public AgentState State => AgentState.Idle;

    public async Task<IMessage> HandleAsync(IMessage @event, CancellationToken cancellationToken)
    {
        try
        {
            string input = await terminal.GetUserInputAsync(cancellationToken);

            return new UserInputReceived(input);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new ErrorOccurred("An error occurred in idle state handler.", false, ex);
        }
    }
}

