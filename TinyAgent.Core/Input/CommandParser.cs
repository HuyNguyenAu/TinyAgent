namespace TinyAgent.Core.Input;

public static class Command
{
    public const string New = "new";
    public const string Quit = "quit";
}

internal sealed class CommandParser
{
    public static bool TryParseCommand(string value, out string commandName)
    {
        commandName = string.Empty;

        if (string.IsNullOrWhiteSpace(value) || !value.StartsWith('/'))
        {
            return false;
        }

        string candidate = value[1..].Trim().ToLowerInvariant();

        if (candidate is Command.New or Command.Quit)
        {
            commandName = candidate;
            return true;
        }

        return false;
    }
}
