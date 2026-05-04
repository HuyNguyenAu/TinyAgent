using System.Runtime.CompilerServices;

namespace TinyAgent.Core.Runtime.Processors;

internal sealed class InvokeToolStateProcessor(IToolCatalog toolCatalog) : IStateProcessor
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
            if (toolCatalog.GetTool(toolInvocationMessage.Name) is ITool tool)
            {
                string result = await tool.ExecuteAsync(toolInvocationMessage.Arguments, cancellationToken);

                return (result, null);
            }

            return (string.Empty, $"Tool '{toolInvocationMessage.Name}' not found.");
        }
        catch (Exception ex)
        {
            return (string.Empty, FormatError(ex));
        }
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
