namespace TinyAgent.Core;

#region Messages

public sealed record EmptyMessage() : Message;

#endregion

public interface IAgentOrchestrator
{
    Task RunAsync(CancellationToken cancellationToken);
}

internal class AgentOrchestrator(IAgent agent, IHandler handler, ILogger logger) : IAgentOrchestrator
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        IMessage previousMessage = new EmptyMessage();

        while (!cancellationToken.IsCancellationRequested)
        {
            State currentState = agent.CurrentState.Identity;
            IAsyncEnumerable<IMessage> messages = handler.HandleAsync(currentState, previousMessage, cancellationToken);

            await foreach (IMessage message in messages.WithCancellation(cancellationToken))
            {
                logger.LogDebug(
                    "Received message of type {MessageType} in state {State}",
                    message.GetType().Name,
                    currentState
                );

                if (message is TextChunkReceivedMessage textChunkReceivedMessage)
                {
                    Console.Write(textChunkReceivedMessage.Content);
                    continue;
                }

                if (message is FinalOutputMessageReceived finalOutputMessage)
                {
                    Console.WriteLine(finalOutputMessage.Content);
                }

                agent.Trigger(message);

                previousMessage = message;
            }

            if (currentState == State.Panic)
            {
                break;
            }
        }
    }
}