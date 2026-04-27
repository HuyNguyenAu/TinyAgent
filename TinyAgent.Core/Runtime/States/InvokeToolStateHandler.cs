using System.Runtime.CompilerServices;

namespace TinyAgent.Core;

internal sealed class InvokeToolStateHandler(ISkillCatalog skillCatalog, SkillExecutor skillExecutor) : IStateProcessor
{
    private readonly ISkillCatalog _skillCatalog = skillCatalog;
    private readonly SkillExecutor _skillExecutor = skillExecutor;

    public State State => State.InvokeTool;

    public async IAsyncEnumerable<IMessage> HandleAsync(IMessage incomingMessage, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (incomingMessage is not ToolInvocationMessage toolInvocationMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(ToolInvocationMessage)} but received {incomingMessage.GetType().Name}");
        }

        (string result, string? error) = await ExecuteToolInvocationAsync(toolInvocationMessage, cancellationToken);

        yield return CreateToolInvocationResponse(result, error);
    }

    private async Task<(string Result, string? Error)> ExecuteToolInvocationAsync(ToolInvocationMessage toolInvocationMessage, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(toolInvocationMessage.Arguments))
            {
                SkillMessage? skill = _skillCatalog.GetSkill(toolInvocationMessage.Name);

                if (skill is null)
                {
                    return ($"Skill '{toolInvocationMessage.Name}' not found.", null);
                }

                return (skill.Body ?? string.Empty, null);
            }

            string result = await _skillExecutor.ExecuteSkillAsync(toolInvocationMessage.Name, toolInvocationMessage.Arguments, cancellationToken);
            return (result, null);
        }
        catch (Exception e)
        {
            return (string.Empty, e.Message);
        }
    }

    private static IMessage CreateToolInvocationResponse(string result, string? error)
    {
        return error is null
            ? new ToolInvocationResultMessage(result)
            : new ToolInvocationErrorMessage($"Error executing skill: {error}");
    }
}
