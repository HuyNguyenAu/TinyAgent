using Microsoft.Extensions.Logging;

namespace TinyAgent.Core;

#region Messages

public sealed record InitialMessage() : IMessage;

#endregion

public interface IAgentRunner
{
    Task RunAsync(CancellationToken cancellationToken);
}

internal class AgentRunner(IAgent agent, IStateHandler handler, ILogger<AgentRunner> logger) : IAgentRunner
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        IMessage lastMessage = new InitialMessage();

        while (!cancellationToken.IsCancellationRequested)
        {
            State currentState = agent.CurrentState;
            
            if (currentState == State.Terminated)
            {
                break;
            }

            try
            {
                await foreach (IMessage nextMessage in handler.HandleAsync(currentState, lastMessage, cancellationToken).WithCancellation(cancellationToken))
                {
                    if (logger.IsEnabled(LogLevel.Debug))
                    {
                        logger.LogDebug(
                            "Received message of type {MessageType} in state {State}",
                            nextMessage.GetType().Name,
                            currentState
                        );
                    }

                    agent.Trigger(nextMessage);
                    lastMessage = nextMessage;
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}