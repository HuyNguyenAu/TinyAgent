using System.Runtime.CompilerServices;

namespace TinyAgent.Core.Runtime.Processors;

internal sealed class IdleStateProcessor(IInputService inputService) : IStateProcessor
{
    private readonly IInputService _inputService = inputService;

    public async IAsyncEnumerable<IMessage> ProcessAsync(IMessage incomingMessage, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        yield return new UserInputMessage(await _inputService.GetUserInputAsync(cancellationToken));
    }
}
