namespace TinyAgent.Core.Runtime.Processors;

internal interface IStateProcessor
{
    IAsyncEnumerable<IMessage> ProcessAsync(IMessage incomingMessage, CancellationToken cancellationToken);
}
