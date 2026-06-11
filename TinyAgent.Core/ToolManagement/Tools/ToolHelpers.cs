using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace TinyAgent.Core.ToolManagement.Tools;

public interface IToolHelpers
{
    bool TryDeserializeArguments<T>(string arguments, [NotNullWhen(true)] out T? args, [NotNullWhen(false)] out string? errorMessage) where T : class;
    bool TryGetRequiredPath(string? path, [NotNullWhen(true)] out string? resolvedPath, [NotNullWhen(false)] out string? errorMessage);
    void EnsureDirectoryExists(string filePath);
}

public class ToolHelpers : IToolHelpers
{
    public static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public bool TryDeserializeArguments<T>(string arguments, [NotNullWhen(true)] out T? args, [NotNullWhen(false)] out string? errorMessage) where T : class
    {
        try
        {
            T? result = JsonSerializer.Deserialize<T>(arguments, JsonOptions);

            if (result is null)
            {
                args = null;
                errorMessage = "Arguments are missing. Provide the required parameters as JSON.";

                return false;
            }

            args = result;
            errorMessage = null;

            return true;
        }
        catch (JsonException)
        {
            args = default;
            errorMessage = "Arguments are not valid JSON.";

            return false;
        }
        catch (Exception ex)
        {
            args = default;
            errorMessage = $"Failed to parse arguments: {ex.Message}";

            return false;
        }
    }

    public bool TryGetRequiredPath(string? path, [NotNullWhen(true)] out string? resolvedPath, [NotNullWhen(false)] out string? errorMessage)
    {
        if (string.IsNullOrEmpty(path))
        {
            resolvedPath = null;
            errorMessage = "'path' is required.";

            return false;
        }

        string baseDirectory = Directory.GetCurrentDirectory();
        string fullPath = Path.GetFullPath(path, baseDirectory);

        if (!fullPath.StartsWith(baseDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(fullPath, baseDirectory, StringComparison.OrdinalIgnoreCase))
        {
            resolvedPath = null;
            errorMessage = $"Access denied: '{path}' is outside the current working directory.";

            return false;
        }

        resolvedPath = fullPath;
        errorMessage = null;

        return true;
    }

    public void EnsureDirectoryExists(string path)
    {
        string? directory = Path.GetDirectoryName(path);

        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}

