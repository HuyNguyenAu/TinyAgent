using System.Runtime.CompilerServices;
using TinyAgent.Core.Tools;

namespace TinyAgent.Core.Runtime.Processors;

internal sealed class InvokeToolStateProcessor(ISkillCatalog skillCatalog, IToolCatalog toolCatalog) : IStateProcessor
{
    public async IAsyncEnumerable<IMessage> ProcessAsync(IMessage incomingMessage, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (incomingMessage is not ToolInvocationMessage toolInvocationMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(ToolInvocationMessage)} but received {incomingMessage.GetType().Name}");
        }

        (string result, string? error) = await ExecuteAsync(toolInvocationMessage, cancellationToken);

        yield return CreateResponse(toolInvocationMessage.ToolId, result, error);
    }

    private async Task<(string result, string? error)> ExecuteAsync(ToolInvocationMessage toolInvocationMessage, CancellationToken cancellationToken)
    {
        try
        {
            return (await InvokeToolOrSkillAsync(toolInvocationMessage, cancellationToken), null);
        }
        catch (Exception ex)
        {
            return (string.Empty, FormatError(ex));
        }
    }

    private async Task<string> InvokeToolOrSkillAsync(ToolInvocationMessage toolInvocationMessage, CancellationToken cancellationToken)
    {
        return toolCatalog.GetTool(toolInvocationMessage.Name) is ITool tool
            ? await tool.ExecuteAsync(toolInvocationMessage.Arguments, cancellationToken)
            : ResolveSkillResult(toolInvocationMessage.Name);
    }

    private string ResolveSkillResult(string skillName)
    {
        SkillMessage? skill = skillCatalog.GetSkill(skillName);
        return skill is null ? $"Skill '{skillName}' not found." : skill.Body ?? string.Empty;
    }

    private static string FormatError(Exception exception)
    {
        return exception.InnerException is not null
            ? $"{exception.Message}. Caused by {exception.InnerException.Message}"
            : exception.Message;
    }

    private static IMessage CreateResponse(string toolId, string result, string? error)
    {
        return error is null
            ? new ToolInvocationResultMessage(toolId, result)
            : new ToolInvocationErrorMessage(toolId, $"Error executing tool: {error}");
    }
}
