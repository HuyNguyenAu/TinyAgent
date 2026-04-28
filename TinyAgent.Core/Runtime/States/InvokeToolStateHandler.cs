using System.Runtime.CompilerServices;

namespace TinyAgent.Core.Runtime.States;

internal sealed class InvokeToolStateHandler(ISkillCatalog skillCatalog, SkillExecutor skillExecutor) : IStateProcessor
{
    private readonly ISkillCatalog _skillCatalog = skillCatalog;
    private readonly SkillExecutor _skillExecutor = skillExecutor;

    public async IAsyncEnumerable<IMessage> HandleAsync(IMessage incomingMessage, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (incomingMessage is not ToolInvocationMessage toolInvocationMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(ToolInvocationMessage)} but received {incomingMessage.GetType().Name}");
        }

        string result;
        string? error = null;

        try
        {
            if (string.IsNullOrWhiteSpace(toolInvocationMessage.Arguments))
            {
                SkillMessage? skill = _skillCatalog.GetSkill(toolInvocationMessage.Name);
                result = skill is null ? $"Skill '{toolInvocationMessage.Name}' not found." : skill.Body ?? string.Empty;
            }
            else
            {
                result = await _skillExecutor.ExecuteSkillAsync(toolInvocationMessage.Name, toolInvocationMessage.Arguments, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            error = ex.InnerException is not null ? $"Error executing skill: {ex.Message}. Caused by {ex.InnerException.Message}" : $"Error executing skill: {ex.Message}";
            result = string.Empty;
        }

        yield return error is null
            ? new ToolInvocationResultMessage(toolInvocationMessage.ToolId, result)
            : new ToolInvocationErrorMessage(toolInvocationMessage.ToolId, $"Error executing skill: {error}");
    }
}
