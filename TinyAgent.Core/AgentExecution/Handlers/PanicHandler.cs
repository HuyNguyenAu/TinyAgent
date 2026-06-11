using Microsoft.Extensions.Logging;

namespace TinyAgent.Core.AgentExecution.Handlers;

internal sealed class PanicHandler(ILogger<PanicHandler> logger) : IHandler
{
    public AgentState State => AgentState.Panic;

    public Task<IMessage> HandleAsync(IMessage @event, CancellationToken cancellationToken)
    {
        try
        {
            if (@event is not ErrorOccurred errorOccurred)
            {
                throw new ArgumentException($"Expected {nameof(ErrorOccurred)} but got {@event.GetType().Name}");
            }

            if (errorOccurred.IsRecoverable)
            {
                logger.LogWarning(errorOccurred.Exception, "A recoverable error occurred: {Reason}. Rebooting agent.", errorOccurred.Reason);
              
                return Task.FromResult<IMessage>(new RebootRequested());
            }

            logger.LogError(errorOccurred.Exception, "An unrecoverable error occurred: {Reason}. Shutting down agent.", errorOccurred.Reason);
          
            return Task.FromResult<IMessage>(new ShutdownRequested());
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while handling event {Event} in state {State}.", @event.GetType().Name, State);
         
            return Task.FromResult<IMessage>(new ErrorOccurred("An error occurred in panic handler.", false, ex));
        }
    }
}

