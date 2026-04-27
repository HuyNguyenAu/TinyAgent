namespace TinyAgent.Core.Input;

public static class Command
{
    public const string New = "new";
    public const string Quit = "quit";
}

public interface IInputService
{
    Task<string> GetUserInputAsync(CancellationToken cancellationToken);
    bool TryParseCommand(string value, out string commandName);
}

internal sealed class InputService : IInputService
{
    public Task<string> GetUserInputAsync(CancellationToken cancellationToken)
    {
        Console.Write("You: ");
        return Task.Run(() => Console.ReadLine() ?? string.Empty, cancellationToken);
    }

    public bool TryParseCommand(string value, out string commandName)
    {
        return CommandParser.TryParseCommand(value, out commandName);
    }
}