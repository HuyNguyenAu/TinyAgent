namespace TinyAgent.Core.Runtime;

internal interface IStateProcessor
{
    IAsyncEnumerable<IMessage> ProcessAsync(IMessage incomingMessage, CancellationToken cancellationToken);
}
