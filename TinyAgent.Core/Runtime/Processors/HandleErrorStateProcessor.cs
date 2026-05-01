using System.Runtime.CompilerServices;

namespace TinyAgent.Core.Runtime.Processors;

internal sealed class HandleErrorStateProcessor(IPublisher messagePublisher, int retryLimit = 3) : IStateProcessor
{
    private readonly int _retryLimit = retryLimit;
    private int _retryCount;

    public async IAsyncEnumerable<IMessage> ProcessAsync(IMessage incomingMessage, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (incomingMessage is not ToolInvocationErrorMessage errorMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(ToolInvocationErrorMessage)} but received {incomingMessage.GetType().Name}");
        }

        bool shouldRetry = _retryCount < _retryLimit;

        if (shouldRetry)
        {
            _retryCount++;
        }
        else
        {
            _retryCount = 0;
        }

        PublishDecision(shouldRetry, errorMessage);
        yield return CreateDecisionMessage(shouldRetry, errorMessage);
    }

    private void PublishDecision(bool shouldRetry, ToolInvocationErrorMessage errorMessage)
    {
        string action = shouldRetry ? "Retrying" : "Aborting";
        messagePublisher.Publish(new ToolInvocationErrorMessage(errorMessage.ToolId, $"{action} after error: {errorMessage.Reason}"));
    }

    private static IMessage CreateDecisionMessage(bool shouldRetry, ToolInvocationErrorMessage errorMessage)
        => shouldRetry
            ? new RetryMessage(errorMessage.Reason)
            : new AbortMessage(errorMessage.Reason);

    public void Reset()
    {
        _retryCount = 0;
    }
}
