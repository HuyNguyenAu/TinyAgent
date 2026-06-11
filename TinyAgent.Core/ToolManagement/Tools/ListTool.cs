namespace TinyAgent.Core.ToolManagement.Tools;

internal sealed class ListTool(IToolHelpers toolHelpers) : BaseTool<ListTool.ListFilesArguments>(toolHelpers)
{
    public override string Name => "list";
    public override string Description => "List the files and directories inside a directory. Directory names end with a path separator. Parameters: path (string, required - the directory to list)";

    public override string DisplayName => "List";

    public override string GetInvocationMessage(ListFilesArguments args)
    {
        return $"[{DisplayName}] [{args.Path}]";
    }

    public override Task<ToolResult> ExecuteAsync(ListFilesArguments args, CancellationToken cancellationToken)
    {
        if (!ToolHelpers.TryGetRequiredPath(args.Path, out string? resolvedPath, out string? errorMessage))
        {
            return Task.FromResult(new ToolResult(false, string.Empty, errorMessage ?? "Failed to execute list: 'path' is invalid."));
        }

        if (!Directory.Exists(resolvedPath))
        {
            return Task.FromResult(new ToolResult(false, string.Empty, $"Failed to execute list: Directory not found: '{args.Path}'."));
        }

        try
        {
            IEnumerable<string> entries = Directory.EnumerateFileSystemEntries(resolvedPath);
            IEnumerable<string> names = entries.Select(entry =>
            {
                string name = Path.GetFileName(entry);
                return Directory.Exists(entry) ? name + Path.DirectorySeparatorChar : name;
            });

            return Task.FromResult(new ToolResult(true, string.Join(Environment.NewLine, names), null, DisplayMessage: $"[{DisplayName}] [{args.Path}] [found {names.Count()} items]"));
        }
        catch (Exception ex)
        {
            return Task.FromResult(new ToolResult(false, string.Empty, $"Failed to execute list: {ex.Message}"));
        }
    }

    internal record ListFilesArguments(string Path);
}

