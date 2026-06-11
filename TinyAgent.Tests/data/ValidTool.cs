internal sealed class ValidTool(IToolHelpers helpers) : ITool
{
    public string Name => "ValidTool";
    public string Description => "A valid tool for testing.";
    public string DisplayName => "Valid Tool";

    public string GetInvocationMessage(string arguments)
    {
        return "Invoking Valid Tool";
    }

    public Task<ToolResult> ExecuteAsync(string arguments, CancellationToken cancellationToken)
    {
        helpers.GetHashCode(); // Just to use the helpers and avoid unused parameter warning.
        return Task.FromResult(new ToolResult(true, "Success"));
    }
}
