using System.Runtime.CompilerServices;

namespace TinyAgent.Core.Runtime.States;

internal sealed class HandleErrorStateHandler(IPublisher messagePublisher, int retryLimit = 3) : IStateProcessor
{
    private readonly IPublisher _messagePublisher = messagePublisher;
    private readonly int _retryLimit = retryLimit;
    private int _retryCount;

    public async IAsyncEnumerable<IMessage> HandleAsync(IMessage incomingMessage, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (incomingMessage is not ToolInvocationErrorMessage errorMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(ToolInvocationErrorMessage)} but received {incomingMessage.GetType().Name}");
        }

        if (_retryCount < _retryLimit)
        {
            _retryCount++;
            _messagePublisher.Publish(new ToolInvocationErrorMessage(errorMessage.ToolId, $"Retrying after error: {errorMessage.Reason}"));
            yield return new RetryMessage(errorMessage.Reason);
            yield break;
        }

        _messagePublisher.Publish(new ToolInvocationErrorMessage(errorMessage.ToolId, $"Aborting after error: {errorMessage.Reason}"));
        yield return new AbortMessage(errorMessage.Reason);
        _retryCount = 0;
    }

    public void Reset()
    {
        _retryCount = 0;
    }
}
