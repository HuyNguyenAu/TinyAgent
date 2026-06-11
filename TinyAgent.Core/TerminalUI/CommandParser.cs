using System.Diagnostics.CodeAnalysis;

namespace TinyAgent.Core.TerminalUI;

public interface ICommandParser
{
    bool TryParseCommand(string value, [NotNullWhen(true)] out string? commandName);
}

internal sealed class CommandParser : ICommandParser
{
    public bool TryParseCommand(string value, [NotNullWhen(true)] out string? commandName)
    {
        if (string.IsNullOrWhiteSpace(value) || !value.StartsWith('/'))
        {
            commandName = null;
            return false;
        }

        commandName = value[1..].Trim().ToLowerInvariant();
        return true;
    }
}

