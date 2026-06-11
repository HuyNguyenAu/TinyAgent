namespace TinyAgent.Core.ToolManagement.Tools;

public sealed record ToolResult(bool Success, string? Result = null, string? Error = null, Exception? Exception = null, string? DisplayMessage = null, bool RequestReload = false);

public interface ITool
{
    string Name { get; }
    string Description { get; }
    string DisplayName { get; }

    string GetInvocationMessage(string arguments);
    Task<ToolResult> ExecuteAsync(string arguments, CancellationToken cancellationToken);
}

