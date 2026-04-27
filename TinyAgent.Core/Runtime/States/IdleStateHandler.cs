using System.Runtime.CompilerServices;

namespace TinyAgent.Core;

internal sealed class IdleStateHandler(IInputService inputService) : IStateProcessor
{
    private readonly IInputService _inputService = inputService;

    public State State => State.Idle;

    public async IAsyncEnumerable<IMessage> HandleAsync(IMessage incomingMessage, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        yield return new UserInputMessage(await _inputService.GetUserInputAsync(cancellationToken));
    }
}
