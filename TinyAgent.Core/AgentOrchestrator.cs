namespace TinyAgent.Core;

public interface IInputProvider
{
    Task<string> GetUserInputAsync(CancellationToken cancellationToken);
}

internal sealed class InputProvider: IInputProvider
{
    public Task<string> GetUserInputAsync(CancellationToken cancellationToken)
    {
        return Task.Run(() => Console.ReadLine() ?? string.Empty, cancellationToken);
    }
}

public interface IHandler
{
    Task<IMessage> OnIdleAsync(CancellationToken cancellationToken);
    Task<IMessage> OnParseInputAsync(CancellationToken cancellationToken);
    Task<IMessage> OnExecuteCommandAsync(CancellationToken cancellationToken);
    Task<IMessage> OnGenerateAsync(CancellationToken cancellationToken);
    Task<IMessage> OnInvokeExtensionAsync(CancellationToken cancellationToken);
    Task<IMessage> OnHandleErrorAsync(CancellationToken cancellationToken);
    Task<IMessage> OnCleanUpAsync(CancellationToken cancellationToken);
    Task<IMessage> OnPanicAsync(CancellationToken cancellationToken);
}

internal sealed class Handler(IInputProvider inputProvider) : IHandler
{
    public async Task<IMessage> OnIdleAsync(CancellationToken cancellationToken)
    {
        var userInput = await inputProvider.GetUserInputAsync(cancellationToken);

        return new InputReceivedMessage(userInput);
    }

    public Task<IMessage> OnParseInputAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
    public Task<IMessage> OnExecuteCommandAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
    public Task<IMessage> OnGenerateAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
    public Task<IMessage> OnInvokeExtensionAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
    public Task<IMessage> OnHandleErrorAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
    public Task<IMessage> OnCleanUpAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
    public Task<IMessage> OnPanicAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
}

public sealed class UnhandledStateException(State state) : Exception($"Failed to dispatch state for unhandled state: {state}");

public interface IDispatcher
{
    Task<IMessage> DispatchAsync(State state, CancellationToken cancellationToken);
}

internal sealed class Dispatcher(IHandler handler) : IDispatcher
{
    public async Task<IMessage> DispatchAsync(State state, CancellationToken cancellationToken) => state switch
    {
        State.Idle => await handler.OnIdleAsync(cancellationToken),
        State.ParseInput => await handler.OnParseInputAsync(cancellationToken),
        State.ExecuteCommand => await handler.OnExecuteCommandAsync(cancellationToken),
        State.Generate => await handler.OnGenerateAsync(cancellationToken),
        State.InvokeExtension => await handler.OnInvokeExtensionAsync(cancellationToken),
        State.HandleError => await handler.OnHandleErrorAsync(cancellationToken),
        State.CleanUp => await handler.OnCleanUpAsync(cancellationToken),
        State.Panic => await handler.OnPanicAsync(cancellationToken),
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
            var nextMessage = await dispatcher.DispatchAsync(currentState, cancellationToken);

            if (currentState == State.Panic)
            {
                break;
            }

            agent.Trigger(nextMessage);

            await Task.Yield();
        }
    }
}