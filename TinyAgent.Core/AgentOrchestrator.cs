namespace TinyAgent.Core;

public interface IHandler
{
    IMessage OnIdle();
    IMessage OnParseInput();
    IMessage OnExecuteCommand();
    IMessage OnGenerate();
    IMessage OnInvokeExtension();
    IMessage OnHandleError();
    IMessage OnCleanUp();
    IMessage OnPanic();
}

public sealed class UnhandledStateException(State state) : Exception($"Failed to dispatch state for unhandled state: {state}");

public interface IDispatcher
{
    IMessage Dispatch(State state);
}

public sealed class Dispatcher(IHandler handler) : IDispatcher
{
    public IMessage Dispatch(State state) => state switch
    {
        State.Idle => handler.OnIdle(),
        State.ParseInput => handler.OnParseInput(),
        State.ExecuteCommand => handler.OnExecuteCommand(),
        State.Generate => handler.OnGenerate(),
        State.InvokeExtension => handler.OnInvokeExtension(),
        State.HandleError => handler.OnHandleError(),
        State.CleanUp => handler.OnCleanUp(),
        State.Panic => handler.OnPanic(),
        _ => throw new UnhandledStateException(state)
    };
}

internal class AgentOrchestrator(IAgent agent, IDispatcher dispatcher)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var currentState = agent.CurrentState.Identity;
            var nextMessage = dispatcher.Dispatch(agent.CurrentState.Identity);

            if (currentState == State.Panic)
            {
                break;
            }

            agent.Trigger(nextMessage);

            await Task.Yield();
        }
    }
}