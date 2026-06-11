namespace TinyAgent.Core.ToolManagement.Tools;

public abstract class BaseTool<T>(IToolHelpers toolHelpers) : ITool where T : class
{
    public abstract string Name { get; }
    public abstract string Description { get; }
    public abstract string DisplayName { get; }

    protected IToolHelpers ToolHelpers => toolHelpers;

    public abstract string GetInvocationMessage(T arguments);
    public abstract Task<ToolResult> ExecuteAsync(T arguments, CancellationToken cancellationToken);

    public string GetInvocationMessage(string arguments)
    {
        return toolHelpers.TryDeserializeArguments(arguments, out T? args, out _)
            ? GetInvocationMessage(args)
            : $"Invoking {Name} with invalid arguments: {arguments}";
    }

    public async Task<ToolResult> ExecuteAsync(string arguments, CancellationToken cancellationToken)
    {
        return !toolHelpers.TryDeserializeArguments(arguments, out T? args, out string? errorMessage)
            ? new ToolResult(false, string.Empty, errorMessage)
            : await ExecuteAsync(args, cancellationToken);
    }
}

