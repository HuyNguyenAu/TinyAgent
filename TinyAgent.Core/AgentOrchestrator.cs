namespace TinyAgent.Core;

public sealed class UnhandledStateException(State state) : Exception($"Failed to dispatch state for unhandled state: {state}");

public interface IDispatcher
{
    IAsyncEnumerable<IMessage> DispatchAsync(State state, IMessage message, CancellationToken cancellationToken);
}

internal sealed class Dispatcher(IHandler handler) : IDispatcher
{
    public IAsyncEnumerable<IMessage> DispatchAsync(State state, IMessage message, CancellationToken cancellationToken) => state switch
    {
        State.Idle => handler.OnIdleAsync(cancellationToken),
        State.ParseInput => handler.OnParseInputAsync(message, cancellationToken),
        State.ExecuteCommand => handler.OnExecuteCommandAsync(cancellationToken),
        State.Generate => handler.OnGenerateAsync(message, cancellationToken),
        State.InvokeExtension => handler.OnInvokeExtensionAsync(cancellationToken),
        State.HandleError => handler.OnHandleErrorAsync(cancellationToken),
        State.CleanUp => handler.OnCleanUpAsync(cancellationToken),
        State.Panic => handler.OnPanicAsync(cancellationToken),
        _ => throw new UnhandledStateException(state)
    };
}

public interface IAgentOrchestrator
{
    Task RunAsync(CancellationToken cancellationToken);
}

internal class AgentOrchestrator(IAgent agent, IDispatcher dispatcher): IAgentOrchestrator
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        IMessage previousMessage = new EmptyMessage();

        while (!cancellationToken.IsCancellationRequested)
        {
            State currentState = agent.CurrentState.Identity;

            await foreach (IMessage message in dispatcher.DispatchAsync(currentState, previousMessage, cancellationToken))
            {
                if (message is TextChunkReceivedMessage textChunkReceivedMessage)
                {
                    // Update UI.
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