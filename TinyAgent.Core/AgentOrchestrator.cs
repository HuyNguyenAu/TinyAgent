using Microsoft.Extensions.Logging;

namespace TinyAgent.Core;

#region Messages

public sealed record EmptyMessage() : IMessage;

#endregion

public interface IAgentOrchestrator
{
    Task RunAsync(CancellationToken cancellationToken);
}

internal class AgentOrchestrator(IAgent agent, IHandler handler, ILogger<AgentOrchestrator> logger) : IAgentOrchestrator
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        IMessage previousMessage = new EmptyMessage();

        while (!cancellationToken.IsCancellationRequested)
        {
            State currentState = agent.CurrentState;
            
            if (currentState == State.Terminated)
            {
                break;
            }

            await foreach (IMessage message in handler.HandleAsync(currentState, previousMessage, cancellationToken).WithCancellation(cancellationToken))
            {
                if (logger.IsEnabled(LogLevel.Debug))
                {
                    logger.LogDebug(
                        "Received message of type {MessageType} in state {State}",
                        message.GetType().Name,
                        currentState
                    );
                }

                agent.Trigger(message);
                previousMessage = message;
            }
        }
    }
}