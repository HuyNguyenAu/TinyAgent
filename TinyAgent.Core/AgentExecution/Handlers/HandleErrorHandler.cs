namespace TinyAgent.Core.AgentExecution.Handlers;

internal sealed class HandleErrorHandler(IToolRetryTracker retryTracker) : IHandler
{
    public AgentState State => AgentState.HandleError;

    public Task<IMessage> HandleAsync(IMessage @event, CancellationToken cancellationToken)
    {
        try
        {
            if (@event is not ToolExecutionFailed toolExecutionFailed)
            {
                throw new ArgumentException($"Expected {nameof(ToolExecutionFailed)} but got {@event.GetType().Name}");
            }

            if (retryTracker.ShouldRetry(toolExecutionFailed.ToolName))
            {
                retryTracker.RecordFailure(toolExecutionFailed.ToolName);

                return Task.FromResult<IMessage>(new RetryRequested(toolExecutionFailed.ToolId, $"Tool '{toolExecutionFailed.ToolName}' allowed to retry."));
            }

            retryTracker.Reset(toolExecutionFailed.ToolName);

            return Task.FromResult<IMessage>(new AbortRequested($"Tool '{toolExecutionFailed.ToolName}' failed. Maximum retry limit reached."));
        }
        catch (Exception ex)
        {
            return Task.FromResult<IMessage>(new ErrorOccurred("An error occurred in handle error handler.", false, ex));
        }
    }
}

