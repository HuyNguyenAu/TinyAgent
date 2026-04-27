using System.Runtime.CompilerServices;

namespace TinyAgent.Core.Runtime.States;

internal sealed class IdleStateHandler(IInputService inputService) : IStateProcessor
{
    private readonly IInputService _inputService = inputService;

    public async IAsyncEnumerable<IMessage> HandleAsync(IMessage incomingMessage, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        yield return new UserInputMessage(await _inputService.GetUserInputAsync(cancellationToken));
    }
}
