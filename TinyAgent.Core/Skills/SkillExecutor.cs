namespace TinyAgent.Core.Skills;

public class SkillExecutionException(string message, Exception? innerException = null) : Exception(message, innerException);

internal sealed class SkillExecutor(IProcessRunner processRunner)
{
    private readonly IProcessRunner _processRunner = processRunner;

    public async Task<string> ExecuteSkillAsync(string name, string arguments, CancellationToken cancellationToken)
    {
        try
        {
            ProcessResult result = await _processRunner.RunAsync(name, arguments, cancellationToken);

            return result.ExitCode != 0
                ? throw new SkillExecutionException($"Skill execution failed with exit code {result.ExitCode}. Error: {result.Error}")
                : result.Output;
        }
        catch (OperationCanceledException ex)
        {
            throw new SkillExecutionException("Skill execution was canceled.", ex);
        }
        catch (ProcessKillException ex)
        {
            throw new SkillExecutionException("Skill execution was canceled, but failed to kill the process.", ex);
        }
        catch (SkillExecutionException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new SkillExecutionException("An unexpected error occurred during skill execution.", ex);
        }
    }
}
