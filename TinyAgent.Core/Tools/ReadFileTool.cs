namespace TinyAgent.Core.Tools;

public class ReadFileTool : ITool
{
    public string Name => "read_file";
    public string Description => "Reads the content of a file. Parameters: path (string), offset (int, optional), limit (int, optional)";

    public async Task<string> ExecuteAsync(string arguments, CancellationToken cancellationToken)
    {
        if (!ToolHelpers.TryDeserializeArguments(arguments,
                "Error: Invalid JSON arguments. Expected: { \"path\": \"...\", \"offset\": 0, \"limit\": 2000 }",
                out ReadFileArguments? args,
                out string? errorMessage))
        {
            return errorMessage ?? "Error: Failed to parse arguments.";
        }

        if (!ToolHelpers.TryGetRequiredPath(args.Path, out errorMessage))
        {
            return errorMessage ?? "Error: 'path' is required and must be a valid file path." ;
        }

        if (!File.Exists(args.Path))
        {
            return $"Error: File '{args.Path}' not found.";
        }

        string[] lines = await File.ReadAllLinesAsync(args.Path, cancellationToken);
        return string.Join(Environment.NewLine, lines.Skip(args.Offset).Take(args.Limit));
    }

    private record ReadFileArguments(string Path, int Offset = 0, int Limit = 2000);
}
