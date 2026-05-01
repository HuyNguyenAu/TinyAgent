using System.Diagnostics;

namespace TinyAgent.Core.Infrastructure;

public record ProcessResult(int ExitCode, string Output, string Error);

public class ProcessExecutionException(string message, Exception? innerException = null) : Exception(message, innerException);
public class ProcessKillException(string message, Exception? innerException = null) : Exception(message, innerException);

public interface IProcessRunner
{
    Task<ProcessResult> RunAsync(string fileName, string arguments, CancellationToken cancellationToken);
}

public class ProcessRunner : IProcessRunner
{
    public async Task<ProcessResult> RunAsync(string fileName, string arguments, CancellationToken cancellationToken)
    {
        ProcessStartInfo startInfo = new()
        {
            FileName = fileName,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        using Process process = new() { StartInfo = startInfo };

        try
        {
            process.Start();
        }
        catch (Exception ex)
        {
            throw new ProcessExecutionException($"Failed to start process {fileName} with arguments {arguments}.", ex);
        }

        Task<string> outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        Task<string> errorTask = process.StandardError.ReadToEndAsync(cancellationToken);

        try
        {
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (Exception ex)
                {
                    throw new ProcessKillException($"Failed to kill process {fileName} after cancellation.", ex);
                }
            }

            throw;
        }
        catch (Exception ex)
        {
            throw new ProcessExecutionException($"An error occurred while waiting for process {fileName} to exit.", ex);
        }

        try
        {
            await Task.WhenAll(outputTask, errorTask);
        }
        catch (Exception ex)
        {
            throw new ProcessExecutionException($"Failed to read output from process {fileName}.", ex);
        }

        return new ProcessResult(process.ExitCode, await outputTask, await errorTask);
    }
}
