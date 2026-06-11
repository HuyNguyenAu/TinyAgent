namespace TinyAgent.Core.ToolManagement.Tools;

internal sealed class ReloadToolsTool(IToolHelpers toolHelpers) : BaseTool<ReloadToolsTool.ReloadToolsArguments>(toolHelpers)
{
    public override string Name => "reload_tools";
    public override string Description => "Reload and discover new tools from the tools directory. Use this when you have added a new tool or modified an existing one.";
    public override string DisplayName => "Reload Tools";

    public override string GetInvocationMessage(ReloadToolsArguments args)
    {
        return $"[{DisplayName}]";
    }

    public override Task<ToolResult> ExecuteAsync(ReloadToolsArguments args, CancellationToken cancellationToken)
    {
        return Task.FromResult(new ToolResult(
            Success: true,
            Result: "Reloading tools...",
            DisplayMessage: $"[{DisplayName}] reload requested",
            RequestReload: true
        ));
    }

    internal record ReloadToolsArguments;
}

