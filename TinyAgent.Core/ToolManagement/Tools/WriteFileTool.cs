namespace TinyAgent.Core.ToolManagement.Tools;

internal sealed class WriteFileTool(IToolHelpers toolHelpers) : BaseTool<WriteFileTool.WriteFileArguments>(toolHelpers)
{
    public override string Name => "write_file";
    public override string Description => "Write content to a file, creating it if it does not exist or overwriting it if it does. Use this only for new files or full rewrites. To make targeted edits to an existing file, use replace instead. Parameters: path (string, required), content (string, required - the full content to write).";

    public override string DisplayName => "Write File";

    public override string GetInvocationMessage(WriteFileArguments args)
    {
        return $"[{DisplayName}] [{args.Path}]";
    }

    public override async Task<ToolResult> ExecuteAsync(WriteFileArguments args, CancellationToken cancellationToken)
    {
        if (!ToolHelpers.TryGetRequiredPath(args.Path, out string? resolvedPath, out string? errorMessage))
        {
            return new ToolResult(false, string.Empty, errorMessage ?? "Failed writing file: Invalid path provided.");
        }

        ToolHelpers.EnsureDirectoryExists(resolvedPath);

        await File.WriteAllTextAsync(resolvedPath, args.Content ?? string.Empty, cancellationToken);

        return new ToolResult(true, $"Wrote \"{args.Path}\".", null, DisplayMessage: $"[{DisplayName}] [{args.Path}] [wrote file]");
    }

    internal record WriteFileArguments(string Path, string Content);
}

