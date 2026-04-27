namespace TinyAgent.Core;

#region Exceptions

public class SkillExecutionException(string message, Exception? innerException = null) : Exception(message, innerException);

#endregion


internal sealed class SkillExecutor(IProcessRunner processRunner)
{
    private readonly IProcessRunner _processRunner = processRunner;

    public async Task<string> ExecuteSkillAsync(string name, string arguments, CancellationToken cancellationToken)
    {
        ProcessResult result;

        try
        {
            result = await _processRunner.RunAsync(name, arguments, cancellationToken);
        }
        catch (OperationCanceledException e)
        {
            throw new SkillExecutionException("Skill execution was canceled.", e);
        }
        catch (ProcessKillException e)
        {
            throw new SkillExecutionException("Skill execution was canceled, but failed to kill the process.", e);
        }
        catch (Exception e)
        {
            if (e is SkillExecutionException)
            {
                throw;
            }

            throw new SkillExecutionException("An unexpected error occurred during skill execution.", e);
        }

        if (result.ExitCode != 0)
        {
            throw new SkillExecutionException($"Skill execution failed with exit code {result.ExitCode}. Error: {result.Error}");
        }

        return result.Output;
    }
}
