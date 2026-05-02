using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace TinyAgent.Core.Tools;

internal static class ToolHelpers
{
    public static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public static bool TryDeserializeArguments<T>(string arguments, string invalidJsonMessage, [NotNullWhen(true)] out T? args, out string? errorMessage)
        where T : class
    {
        try
        {
            args = JsonSerializer.Deserialize<T>(arguments, JsonOptions);
            if (args == null)
            {
                errorMessage = invalidJsonMessage;
                return false;
            }

            errorMessage = null;
            return true;
        }
        catch (JsonException)
        {
            args = default;
            errorMessage = invalidJsonMessage;
            return false;
        }
        catch (Exception ex)
        {
            args = default;
            errorMessage = $"Error: {ex.Message}";
            return false;
        }
    }

    public static bool TryGetRequiredPath(string? path, out string? errorMessage)
    {
        if (string.IsNullOrEmpty(path))
        {
            errorMessage = "Error: Missing required argument 'path'.";
            return false;
        }

        errorMessage = null;
        return true;
    }
}
