using System.Diagnostics;

namespace TinyAgent.Core.ToolManagement.Tools;

internal sealed class ExecuteCommandTool(IToolHelpers toolHelpers) : BaseTool<ExecuteCommandTool.ExecuteCommandArguments>(toolHelpers)
{
    public override string Name => "execute_command";
    public override string Description => "Execute a CLI command. Parameters: command (string, required - the executable or command to run), arguments (string, optional - the arguments for the command)";
    public override string DisplayName => "ExecuteCommand";

    public override string GetInvocationMessage(ExecuteCommandArguments args)
    {
        return $"[{DisplayName}] [{args.Command} {args.Arguments}]";
    }

    public override async Task<ToolResult> ExecuteAsync(ExecuteCommandArguments args, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(args.Command))
        {
            return new ToolResult(false, string.Empty, "Failed to execute command: 'command' parameter is required.");
        }

        try
        {
            ProcessStartInfo startInfo = new()
            {
                FileName = args.Command,
                Arguments = args.Arguments ?? string.Empty,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using Process? process = Process.Start(startInfo);

            if (process == null)
            {
                return new ToolResult(false, string.Empty, $"Failed to execute '{args.Command}' command.");
            }

            Task<string> outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            Task<string> errorTask = process.StandardError.ReadToEndAsync(cancellationToken);

            await process.WaitForExitAsync(cancellationToken);

            string output = await outputTask;
            string error = await errorTask;

            bool success = process.ExitCode == 0;

            return new ToolResult(success, output, success ? null : error);
        }
        catch (Exception ex)
        {
            return new ToolResult(false, string.Empty, "Failed to execute command.", ex);
        }
    }

    internal record ExecuteCommandArguments(string Command, string? Arguments);
}

