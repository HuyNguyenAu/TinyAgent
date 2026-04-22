namespace TinyAgent.Core;

public interface IInputProvider
{
    Task<string> GetUserInputAsync(CancellationToken cancellationToken);
    bool TryParseCommand(string value, out string commandName);
}

internal sealed class InputProvider : IInputProvider
{
    public Task<string> GetUserInputAsync(CancellationToken cancellationToken)
    {
        Console.Write("You: ");
        return Task.Run(() => Console.ReadLine() ?? string.Empty, cancellationToken);
    }

    public bool TryParseCommand(string value, out string commandName)
    {
        return Command.TryParse(value, out commandName);
    }
}