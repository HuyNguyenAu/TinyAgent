using System.Runtime.CompilerServices;

namespace TinyAgent.Core;

public interface IHandler
{
    IAsyncEnumerable<IMessage> OnIdleAsync(CancellationToken cancellationToken);
    IAsyncEnumerable<IMessage> OnParseInputAsync(IMessage message, CancellationToken cancellationToken);
    IAsyncEnumerable<IMessage> OnExecuteCommandAsync(CancellationToken cancellationToken);
    IAsyncEnumerable<IMessage> OnGenerateAsync(IMessage message, CancellationToken cancellationToken);
    IAsyncEnumerable<IMessage> OnInvokeExtensionAsync(CancellationToken cancellationToken);
    IAsyncEnumerable<IMessage> OnHandleErrorAsync(CancellationToken cancellationToken);
    IAsyncEnumerable<IMessage> OnCleanUpAsync(CancellationToken cancellationToken);
    IAsyncEnumerable<IMessage> OnPanicAsync(CancellationToken cancellationToken);
}

internal sealed class Handler(IInputProvider inputProvider, IOpenAIProvider openAIProvider) : IHandler
{
    public async IAsyncEnumerable<IMessage> OnIdleAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string userInput = await inputProvider.GetUserInputAsync(cancellationToken);

        yield return new InputReceivedMessage(userInput);
    }

    public async IAsyncEnumerable<IMessage> OnParseInputAsync(IMessage message, [EnumeratorCancellation] CancellationToken cancellationToken)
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

    public IAsyncEnumerable<IMessage> OnExecuteCommandAsync(CancellationToken cancellationToken) => throw new NotImplementedException();

    public async IAsyncEnumerable<IMessage> OnGenerateAsync(IMessage message, [EnumeratorCancellation] CancellationToken cancellationToken)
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

    public IAsyncEnumerable<IMessage> OnInvokeExtensionAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
    public IAsyncEnumerable<IMessage> OnHandleErrorAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
    public IAsyncEnumerable<IMessage> OnCleanUpAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
    public IAsyncEnumerable<IMessage> OnPanicAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
}
