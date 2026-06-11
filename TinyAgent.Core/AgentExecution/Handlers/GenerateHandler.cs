using System.Text;

namespace TinyAgent.Core.AgentExecution.Handlers;

internal sealed class GenerateHandler(IOpenAIProvider openAIProvider, IPublisher publisher) : IHandler
{
    private readonly Queue<ToolExecutionRequested> _pendingToolCalls = [];

    public AgentState State => AgentState.Generate;

    public async Task<IMessage> HandleAsync(IMessage @event, CancellationToken cancellationToken)
    {
        StringBuilder responseBuilder = new();
        
        try
        {
            if (@event is PromptRequested)
            {
                _pendingToolCalls.Clear();
            }

            if ((@event is RetryRequested || @event is ToolExecutionCompleted) && _pendingToolCalls.Count > 0)
            {
                return _pendingToolCalls.Dequeue();
            }

            string? prompt = @event switch
            {
                PromptRequested promptMessage => promptMessage.Content,
                RetryRequested => null,
                ToolExecutionCompleted => null,
                _ => throw new ArgumentException($"Unexpected message type: {@event.GetType().Name}. Expected {nameof(PromptRequested)}, {nameof(RetryRequested)}, or {nameof(ToolExecutionCompleted)}.")
            };

            await foreach (IMessage message in openAIProvider.StreamPromptAsync(prompt, cancellationToken))
            {
                switch (message)
                {
                    case OpenAITextYielded textYielded:
                        HandleTextYielded(textYielded, responseBuilder);
                        break;
                    case OpenAIToolCallRequested toolCall:
                        HandleToolCallRequested(toolCall, responseBuilder);
                        break;
                    case OpenAIGenerationCompleted generationCompleted:
                        return HandleGenerationCompleted(generationCompleted, responseBuilder);
                    default:
                        return new ErrorOccurred($"Unexpected message type from OpenAI stream: {message.GetType().Name}", true);
                }
            }

            if (_pendingToolCalls.Count > 0)
            {
                return _pendingToolCalls.Dequeue();
            }

            if (responseBuilder.Length > 0)
            {
                return new GenerationCompleted(responseBuilder.ToString());
            }

            return new ErrorOccurred("No stop message received from OpenAI", true);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new ErrorOccurred("An error occurred in generate state handler.", false, ex);
        }
    }

    private void HandleTextYielded(OpenAITextYielded textYielded, StringBuilder responseBuilder)
    {
        publisher.Publish(textYielded);
        responseBuilder.Append(textYielded.PartialContent);
    }

    private void HandleToolCallRequested(OpenAIToolCallRequested toolCallRequested, StringBuilder responseBuilder)
    {
        responseBuilder.Append(toolCallRequested.FinalContent);
        string content = responseBuilder.ToString();

        _pendingToolCalls.Enqueue(new ToolExecutionRequested(toolCallRequested.ToolId, toolCallRequested.ToolName, toolCallRequested.Arguments, content));
        responseBuilder.Clear();
    }

    private IMessage HandleGenerationCompleted(OpenAIGenerationCompleted generationCompleted, StringBuilder responseBuilder)
    {
        publisher.Publish(generationCompleted);

        if (_pendingToolCalls.Count > 0)
        {
            return _pendingToolCalls.Dequeue();
        }

        responseBuilder.Append(generationCompleted.FinalContent);
        return new GenerationCompleted(responseBuilder.ToString());
    }
}

