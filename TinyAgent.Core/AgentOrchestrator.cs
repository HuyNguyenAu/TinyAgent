namespace TinyAgent.Core;

public interface IAgentOrchestrator
{
    Task RunAsync(CancellationToken cancellationToken);
}

internal class AgentOrchestrator(IAgent agent, IHandler handler) : IAgentOrchestrator
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        IMessage previousMessage = new EmptyMessage();

        while (!cancellationToken.IsCancellationRequested)
        {
            State currentState = agent.CurrentState.Identity;

            await foreach (IMessage message in handler.HandleAsync(currentState, previousMessage, cancellationToken))
            {
                if (message is TextChunkReceivedMessage)
                {
                    continue;
                }

                agent.Trigger(message);

                previousMessage = message;
            }

            if (currentState == State.Panic)
            {
                break;
            }

            await Task.Yield();
        }
    }
}