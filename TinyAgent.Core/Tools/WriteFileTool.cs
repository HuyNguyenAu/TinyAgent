namespace TinyAgent.Core.Tools;

public class WriteFileTool : ITool
{
    public string Name => "write_file";
    public string Description => "Writes content to a file. Parameters: path (string), content (string)";

    public async Task<string> ExecuteAsync(string arguments, CancellationToken cancellationToken)
    {
        if (!ToolHelpers.TryDeserializeArguments(arguments,
                "Error: Invalid JSON arguments. Expected: { \"path\": \"...\", \"content\": \"...\" }",
                out WriteFileArguments? args,
                out string? errorMessage))
        {
            return errorMessage ?? "Error: Failed to parse arguments.";
        }

        if (!ToolHelpers.TryGetRequiredPath(args.Path, out errorMessage))
        {
            return errorMessage ?? "Error: 'path' is required and must be a valid file path." ;
        }

        string? directory = Path.GetDirectoryName(args.Path);
        
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await File.WriteAllTextAsync(args.Path, args.Content ?? string.Empty, cancellationToken);
        return $"Successfully wrote to {args.Path}";
    }

    private record WriteFileArguments(string Path, string Content);
}
