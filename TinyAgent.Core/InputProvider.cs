namespace TinyAgent.Core;

public interface IInputProvider
{
    Task<string> GetUserInputAsync(CancellationToken cancellationToken);
    bool TryParseCommand(string value, out Command command);
}

internal sealed class InputProvider : IInputProvider
{
    public Task<string> GetUserInputAsync(CancellationToken cancellationToken)
    {
        return Task.Run(() => Console.ReadLine() ?? string.Empty, cancellationToken);
    }

    public bool TryParseCommand(string value, out Command command)
    {
        if (value.StartsWith('/') && value[1..] is string commandValue && Enum.TryParse(commandValue, true, out Command parsedCommand))
        {
            command = parsedCommand;

            return true;
        }

        command = Command.Unknown;

        return false;
    }
}