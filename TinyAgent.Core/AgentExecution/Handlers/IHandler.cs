namespace TinyAgent.Core.AgentExecution.Handlers;

public interface IHandler
{
    AgentState State { get; }
    Task<IMessage> HandleAsync(IMessage @event, CancellationToken cancellationToken);
}

