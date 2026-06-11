namespace TinyAgent.Core.AgentExecution.Handlers;

internal sealed class InvokeToolHandler(IToolCatalog toolCatalog, IPublisher publisher, IToolRetryTracker retryTracker) : IHandler
{
    public AgentState State => AgentState.InvokeTool;

    public async Task<IMessage> HandleAsync(IMessage @event, CancellationToken cancellationToken)
    {
        try
        {
            if (@event is not ToolExecutionRequested toolExecutionRequested)
            {
                throw new ArgumentException($"Expected {nameof(ToolExecutionRequested)} but got {@event.GetType().Name}");
            }

            try
            {
                if (string.IsNullOrWhiteSpace(toolExecutionRequested.ToolName))
                {
                    return new ToolExecutionFailed(toolExecutionRequested.ToolId, toolExecutionRequested.ToolName, "Tool name is empty. Please provide a valid tool name.");
                }

                ITool? tool = toolCatalog.GetTool(toolExecutionRequested.ToolName);

                if (tool is null)
                {
                    return new ToolExecutionFailed(toolExecutionRequested.ToolId, toolExecutionRequested.ToolName, $"Tool '{toolExecutionRequested.ToolName}' not found.");
                }

                string invocationMessage = tool.GetInvocationMessage(toolExecutionRequested.Arguments);
                publisher.Publish(new ToolExecutionStarted(invocationMessage));

                ToolResult result = await tool.ExecuteAsync(toolExecutionRequested.Arguments, cancellationToken);

                if (result.RequestReload)
                {
                    await toolCatalog.DiscoverToolsAsync(cancellationToken);
                }

                retryTracker.Reset(toolExecutionRequested.ToolName);

                return new ToolExecutionCompleted(toolExecutionRequested.ToolId, toolExecutionRequested.ToolName, result.Result ?? string.Empty);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                return new ToolExecutionFailed(toolExecutionRequested.ToolId, toolExecutionRequested.ToolName, "Failed to execute tool.", ex);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new ErrorOccurred("An error occurred in invoke tool state handler.", false, ex);
        }
    }
}

