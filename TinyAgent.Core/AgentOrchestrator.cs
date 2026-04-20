namespace TinyAgent.Core;

public enum Command
{
    New,
    Quit,
}

public interface IInputProvider
{
    Task<string> GetUserInputAsync(CancellationToken cancellationToken);
    bool TryParseCommand(string value, out Command? command);
}

internal sealed class InputProvider : IInputProvider
{
    public Task<string> GetUserInputAsync(CancellationToken cancellationToken)
    {
        return Task.Run(() => Console.ReadLine() ?? string.Empty, cancellationToken);
    }

    public bool TryParseCommand(string value, out Command? command)
    {
        if (value.StartsWith('/') && value[1..] is string commandValue && Enum.TryParse(commandValue, true, out Command parsedCommand))
        {
            command = parsedCommand;

            return true;
        }

        command = null;

        return false;
    }
}

public interface IHandler
{
    Task<IMessage> OnIdleAsync(CancellationToken cancellationToken);
    Task<IMessage> OnParseInputAsync(IMessage inputReceivedMessage, CancellationToken cancellationToken);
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
        string userInput = await inputProvider.GetUserInputAsync(cancellationToken);

        return new InputReceivedMessage(userInput);
    }

    public Task<IMessage> OnParseInputAsync(IMessage message, CancellationToken cancellationToken)
    {
        if (message is not InputReceivedMessage inputReceivedMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(InputReceivedMessage)} but received {message.GetType().Name}");
        }

        if (inputProvider.TryParseCommand(inputReceivedMessage.Content, out Command? command))
        {
            throw new NotImplementedException();
        }

        return Task.FromResult<IMessage>(new PromptReceivedMessage(inputReceivedMessage.Content));
    }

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
    Task<IMessage> DispatchAsync(State state, IMessage message, CancellationToken cancellationToken);
}

internal sealed class Dispatcher(IHandler handler) : IDispatcher
{
    public async Task<IMessage> DispatchAsync(State state, IMessage message, CancellationToken cancellationToken) => state switch
    {
        State.Idle => await handler.OnIdleAsync(cancellationToken),
        State.ParseInput => await handler.OnParseInputAsync(message, cancellationToken),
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
        IMessage previousMessage = new EmptyMessage();

        while (!cancellationToken.IsCancellationRequested)
        {
            State currentState = agent.CurrentState.Identity;
            IMessage nextMessage = await dispatcher.DispatchAsync(currentState, previousMessage, cancellationToken);

            if (currentState == State.Panic)
            {
                break;
            }

            agent.Trigger(nextMessage);

            previousMessage = nextMessage;

            await Task.Yield();
        }
    }
}