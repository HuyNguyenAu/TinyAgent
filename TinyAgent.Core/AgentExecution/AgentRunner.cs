using Microsoft.Extensions.Logging;

namespace TinyAgent.Core.AgentExecution;

public interface IAgentRunner
{
    Task RunAsync(CancellationToken cancellationToken);
}

internal sealed class AgentRunner(IAgent agent, IPublisher publisher, ILogger<AgentRunner> logger) : IAgentRunner
{
    private IMessage @event = new Initial();

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        using CancellationTokenSource cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        while (agent.CurrentState != AgentState.Terminated)
        {
            try
            {
                publisher.Publish(@event);

                @event = await agent.HandleAsync(@event, cancellationTokenSource.Token);
            }
            catch (OperationCanceledException ex)
            {
                HandleCancellationException(ex, agent.CurrentState);
            }
            catch (Exception ex)
            {
                HandleException(ex, agent.CurrentState);
            }
        }

        if (!cancellationTokenSource.IsCancellationRequested)
        {
            cancellationTokenSource.Cancel();
        }
    }

    private void HandleCancellationException(OperationCanceledException ex, AgentState currentState)
    {
        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug(ex, "Agent was cancelled in state {State}.", currentState);
        }
    }

    private void HandleException(Exception ex, AgentState currentState)
    {
        logger.LogError(ex, "An error occurred while handling event {Event} in state {State}.", @event.GetType().Name, currentState);
    }
}

