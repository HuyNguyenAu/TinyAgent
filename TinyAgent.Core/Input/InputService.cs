namespace TinyAgent.Core.Input;

public class InputServiceException(string message, Exception? innerException = null) : Exception(message, innerException);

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
        return Task.FromResult(Console.ReadLine() ?? string.Empty);
    }

    public bool TryParseCommand(string value, out string commandName)
    {
        return CommandParser.TryParseCommand(value, out commandName);
    }
}