using System.Runtime.CompilerServices;

namespace TinyAgent.Core;

public interface IHandler
{
    IAsyncEnumerable<IMessage> HandleAsync(State state, IMessage message, CancellationToken cancellationToken);
}

internal sealed class Handler(IInputProvider inputProvider, IOpenAIProvider openAIProvider, ILogger logger) : IHandler
{
    public IAsyncEnumerable<IMessage> HandleAsync(State state, IMessage message, CancellationToken cancellationToken)
    {
        logger.LogInformation("Handling state: {State}", state);

        return state switch
        {
            State.Idle => OnIdleAsync(cancellationToken),
            State.ParseInput => OnParseInputAsync(message, cancellationToken),
            State.ExecuteCommand => OnExecuteCommandAsync(cancellationToken),
            State.Generate => OnGenerateAsync(message, cancellationToken),
            State.InvokeExtension => OnInvokeExtensionAsync(cancellationToken),
            State.HandleError => OnHandleErrorAsync(cancellationToken),
            State.CleanUp => OnCleanUpAsync(message, cancellationToken),
            State.Panic => OnPanicAsync(cancellationToken),
            _ => throw new InvalidOperationException($"Unhandled state: {state}")
        };
    }

    private async IAsyncEnumerable<IMessage> OnIdleAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string userInput = await inputProvider.GetUserInputAsync(cancellationToken);
       
        yield return new InputReceivedMessage(userInput);
    }

    private async IAsyncEnumerable<IMessage> OnParseInputAsync(IMessage message, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (message is not InputReceivedMessage inputReceivedMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(InputReceivedMessage)} but received {message.GetType().Name}");
        }

        if (inputProvider.TryParseCommand(inputReceivedMessage.Content, out Command? command))
        {
            throw new NotImplementedException();
        }

        yield return new PromptReceivedMessage(inputReceivedMessage.Content);
    }

    private IAsyncEnumerable<IMessage> OnExecuteCommandAsync(CancellationToken cancellationToken) => throw new NotImplementedException();

    private async IAsyncEnumerable<IMessage> OnGenerateAsync(IMessage message, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (message is not PromptReceivedMessage promptReceivedMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(PromptReceivedMessage)} but received {message.GetType().Name}");
        }

        await foreach (IMessage streamMessage in openAIProvider.StreamPromptAsync(promptReceivedMessage.Content, cancellationToken))
        {
            yield return streamMessage;
        }
    }

    private IAsyncEnumerable<IMessage> OnInvokeExtensionAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
    private IAsyncEnumerable<IMessage> OnHandleErrorAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
    
    private async IAsyncEnumerable<IMessage> OnCleanUpAsync(IMessage message, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (message is not OperationSucceededMessage operationSucceededMessage && message is not AbortRequestedMessage abortRequestedMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(OperationSucceededMessage)} or {nameof(AbortRequestedMessage)} but received {message.GetType().Name}");
        }

        yield return new ResetRequestedMessage();
    }
    
    private IAsyncEnumerable<IMessage> OnPanicAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
}
