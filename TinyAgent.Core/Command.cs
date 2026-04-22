namespace TinyAgent.Core;

public static class Command
{
    public const string New = "new";
    public const string Quit = "quit";

    public static bool TryParse(string value, out string commandName)
    {
        commandName = string.Empty;

        if (string.IsNullOrWhiteSpace(value) || !value.StartsWith('/'))
        {
            return false;
        }

        string candidate = value[1..].Trim();

        if (candidate.Equals(New, StringComparison.OrdinalIgnoreCase) ||
            candidate.Equals(Quit, StringComparison.OrdinalIgnoreCase))
        {
            commandName = candidate.ToLowerInvariant();
            return true;
        }

        return false;
    }
}
