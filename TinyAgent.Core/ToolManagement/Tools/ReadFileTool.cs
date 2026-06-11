namespace TinyAgent.Core.ToolManagement.Tools;

internal sealed class ReadFileTool(IToolHelpers toolHelpers) : BaseTool<ReadFileTool.ReadFileArguments>(toolHelpers)
{
    public override string Name => "read_file";
    public override string Description => "Read lines from a file and return them as text. Parameters: path (string, required), offset (int, optional - first line to return, 0-based, default 0), limit (int, optional - maximum number of lines to return, default 2000). If the file has more lines than limit, call again with a higher offset to read the rest.";

    public override string DisplayName => "Read File";

    public override string GetInvocationMessage(ReadFileArguments args)
    {
        return $"[{DisplayName}] [{args.Path}] [offset: {args.Offset}, limit: {args.Limit}]";
    }

    public override async Task<ToolResult> ExecuteAsync(ReadFileArguments args, CancellationToken cancellationToken)
    {
        if (!ToolHelpers.TryGetRequiredPath(args.Path, out string? resolvedPath, out string? errorMessage))
        {
            return new ToolResult(false, string.Empty, errorMessage ?? "Failed reading file: Invalid path provided.");
        }

        if (!File.Exists(resolvedPath))
        {
            return new ToolResult(false, string.Empty, $"Failed to read file: File does not exist at path '{args.Path}'.");
        }

        string[] lines = await File.ReadAllLinesAsync(resolvedPath, cancellationToken);
        string[] slice = [.. lines.Skip(args.Offset).Take(args.Limit)];

        return new ToolResult(true, string.Join(Environment.NewLine, slice), null, DisplayMessage: $"[{DisplayName}] [{args.Path}] [read {slice.Length} lines]");
    }

    internal record ReadFileArguments(string Path, int Offset = 0, int Limit = 2000);
}

