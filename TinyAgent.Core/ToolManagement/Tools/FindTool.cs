namespace TinyAgent.Core.ToolManagement.Tools;

internal sealed class FindTool(IToolHelpers toolHelpers) : BaseTool<FindTool.FindArguments>(toolHelpers)
{
    public override string Name => "find";
    public override string Description => "Search for files and directories whose name contains 'pattern' (case-insensitive substring match). Returns matching paths, one per line. Parameters: pattern path (string, optional - directory to search in, defaults to current directory), (string, required - the text to search for in file/directory names)";

    public override string DisplayName => "Find";

    public override string GetInvocationMessage(FindArguments args)
    {
        string searchPath = string.IsNullOrWhiteSpace(args.Path) ? "." : args.Path;
        return $"[{DisplayName}] [{searchPath}] [pattern: \"{args.Pattern}\"]";
    }

    public override Task<ToolResult> ExecuteAsync(FindArguments args, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(args.Pattern))
        {
            return Task.FromResult(new ToolResult(false, string.Empty, "Failed to execute find: 'pattern' parameter is required."));
        }

        string searchPath = string.IsNullOrWhiteSpace(args.Path) ? "." : args.Path;

        if (!ToolHelpers.TryGetRequiredPath(searchPath, out string? resolvedPath, out string? errorMessage))
        {
            return Task.FromResult(new ToolResult(false, string.Empty, $"Failed to execute find: {errorMessage ?? "'path' is invalid."}"));
        }

        if (!Directory.Exists(resolvedPath))
        {
            return Task.FromResult(new ToolResult(false, string.Empty, $"Failed to execute find: Directory not found: '{searchPath}'."));
        }

        try
        {
            List<string> matches = [];

            foreach (string entry in Directory.EnumerateFileSystemEntries(resolvedPath, "*", SearchOption.AllDirectories))
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (Path.GetFileName(entry).Contains(args.Pattern, StringComparison.OrdinalIgnoreCase))
                {
                    matches.Add(Path.GetRelativePath(Directory.GetCurrentDirectory(), entry));
                }
            }

            string result = string.Join(Environment.NewLine, matches);
            string displayMessage = $"[{DisplayName}] [{searchPath}] [found {matches.Count} matches]";

            return string.IsNullOrEmpty(result)
                ? Task.FromResult(new ToolResult(true, "No matches found.", DisplayMessage: displayMessage))
                : Task.FromResult(new ToolResult(true, result, null, DisplayMessage: displayMessage));
        }
        catch (Exception ex)
        {
            return Task.FromResult(new ToolResult(false, string.Empty, $"Failed to execute find: {ex.Message}"));
        }
    }

    internal record FindArguments(string? Path, string Pattern);
}
