namespace TinyAgent.Core.ToolManagement.Tools;

internal sealed class ReplaceTool(IToolHelpers toolHelpers) : BaseTool<ReplaceTool.ReplaceArguments>(toolHelpers)
{
    public override string Name => "replace";
    public override string Description => "Replace a block of text in a file. 'oldText' must match the file exactly (including whitespace and line endings) and must appear exactly once. If it appears more than once, include more surrounding lines to make it unique. Parameters: path (string, required), oldText (string, required - the exact text to find), newText (string, required - the text to replace it with).";

    public override string DisplayName => "Replace";

    public override string GetInvocationMessage(ReplaceArguments args)
    {
        return $"[{DisplayName}] [{args.Path}]";
    }

    public override async Task<ToolResult> ExecuteAsync(ReplaceArguments args, CancellationToken cancellationToken)
    {
        if (!ToolHelpers.TryGetRequiredPath(args.Path, out string? resolvedPath, out string? errorMessage))
        {
            return new ToolResult(false, string.Empty, errorMessage ?? "'path' is required.");
        }

        if (!File.Exists(resolvedPath))
        {
            return new ToolResult(false, string.Empty, $"File not found: \"{args.Path}\"");
        }

        if (string.IsNullOrEmpty(args.OldText))
        {
            return new ToolResult(false, string.Empty, "Failed to replace text: 'oldText' is required and cannot be empty.");
        }

        string content = await File.ReadAllTextAsync(resolvedPath, cancellationToken);

        int index = content.IndexOf(args.OldText, StringComparison.Ordinal);

        if (index == -1)
        {
            return new ToolResult(false, string.Empty, $"Failed to replace text: 'oldText' not found in \"{args.Path}\". It must match the file exactly, including whitespace and line endings. Read the file first to confirm the exact text.");
        }

        int lastIndex = content.LastIndexOf(args.OldText, StringComparison.Ordinal);

        if (index != lastIndex)
        {
            return new ToolResult(false, string.Empty, $"Failed to replace text: 'oldText' appears more than once in \"{args.Path}\". Add more surrounding lines to make it unique.");
        }

        string newContent = content.Remove(index, args.OldText.Length).Insert(index, args.NewText ?? string.Empty);

        await File.WriteAllTextAsync(resolvedPath, newContent, cancellationToken);

        return new ToolResult(true, $"Updated \"{args.Path}\".", null, DisplayMessage: $"[{DisplayName}] [{args.Path}] [replaced 1 occurrence]");
    }

    internal record ReplaceArguments(string Path, string OldText, string NewText);
}

