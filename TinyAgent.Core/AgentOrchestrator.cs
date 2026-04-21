using OpenAI.Chat;
using System.ClientModel;
using System.Runtime.CompilerServices;
using System.Text;

namespace TinyAgent.Core;

public enum Command
{
    New,
    Quit,
}

public interface IInputProvider
{
    Task<string> GetUserInputAsync(CancellationToken cancellationToken);
    bool TryParseCommand(string value, out Command? command);
}

internal sealed class InputProvider : IInputProvider
{
    public Task<string> GetUserInputAsync(CancellationToken cancellationToken)
    {
        return Task.Run(() => Console.ReadLine() ?? string.Empty, cancellationToken);
    }

    public bool TryParseCommand(string value, out Command? command)
    {
        if (value.StartsWith('/') && value[1..] is string commandValue && Enum.TryParse(commandValue, true, out Command parsedCommand))
        {
            command = parsedCommand;

            return true;
        }

        command = null;

        return false;
    }
}

public interface IOpenAIProvider
{
    IAsyncEnumerable<IMessage> StreamPromptAsync(string prompt, CancellationToken cancellationToken);
}

internal sealed class OpenAIProvider(ChatClient client) : IOpenAIProvider
{
    public async IAsyncEnumerable<IMessage> StreamPromptAsync(string prompt, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        AsyncCollectionResult<StreamingChatCompletionUpdate> updates =
            client.CompleteChatStreamingAsync([new UserChatMessage(prompt)], cancellationToken: cancellationToken);

        StringBuilder content = new();

        var toolNames = new Dictionary<int, string>();
        var toolArguments = new Dictionary<int, StringBuilder>();

        await foreach (StreamingChatCompletionUpdate update in updates)
        {
            foreach (ChatMessageContentPart part in update.ContentUpdate)
            {
                content.Append(part.Text);

                yield return new TextChunkReceivedMessage(part.Text);
            }

            foreach (StreamingChatToolCallUpdate toolUpdate in update.ToolCallUpdates)
            {
                if (toolUpdate.FunctionName is not null)
                {
                    toolNames[toolUpdate.Index] = toolUpdate.FunctionName;
                }

                if (!toolArguments.ContainsKey(toolUpdate.Index))
                {
                    toolArguments[toolUpdate.Index] = new StringBuilder();
                }

                toolArguments[toolUpdate.Index].Append(toolUpdate.FunctionArgumentsUpdate);
            }

            if (update.FinishReason == ChatFinishReason.Stop)
            {
                yield return new FinalOutputMessageReceived(content.ToString());
            }
            else if (update.FinishReason == ChatFinishReason.ToolCalls)
            {
                foreach (var index in toolNames.Keys)
                {
                    yield return new ExtensionCallMessage(toolNames[index], toolArguments[index].ToString());
                }
            }
        }
    }
}

public interface IHandler
{
    IAsyncEnumerable<IMessage> OnIdleAsync(CancellationToken cancellationToken);
    IAsyncEnumerable<IMessage> OnParseInputAsync(IMessage message, CancellationToken cancellationToken);
    IAsyncEnumerable<IMessage> OnExecuteCommandAsync(CancellationToken cancellationToken);
    IAsyncEnumerable<IMessage> OnGenerateAsync(IMessage message, CancellationToken cancellationToken);
    IAsyncEnumerable<IMessage> OnInvokeExtensionAsync(CancellationToken cancellationToken);
    IAsyncEnumerable<IMessage> OnHandleErrorAsync(CancellationToken cancellationToken);
    IAsyncEnumerable<IMessage> OnCleanUpAsync(CancellationToken cancellationToken);
    IAsyncEnumerable<IMessage> OnPanicAsync(CancellationToken cancellationToken);
}

internal sealed class Handler(IInputProvider inputProvider, IOpenAIProvider openAIProvider) : IHandler
{
    public async IAsyncEnumerable<IMessage> OnIdleAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string userInput = await inputProvider.GetUserInputAsync(cancellationToken);

        yield return new InputReceivedMessage(userInput);
    }

    public async IAsyncEnumerable<IMessage> OnParseInputAsync(IMessage message, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (message is not InputReceivedMessage inputReceivedMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(InputReceivedMessage)} but received {message.GetType().Name}");
        }

        if (inputProvider.TryParseCommand(inputReceivedMessage.Content, out Command? command))
        {
            throw new NotImplementedException();
        }

        yield return new PromptReceivedMessage(inputReceivedMessage.Content);
    }

    public IAsyncEnumerable<IMessage> OnExecuteCommandAsync(CancellationToken cancellationToken) => throw new NotImplementedException();

    public async IAsyncEnumerable<IMessage> OnGenerateAsync(IMessage message, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (message is not PromptReceivedMessage promptReceivedMessage)
        {
            throw new ArgumentException($"Expected message of type {nameof(PromptReceivedMessage)} but received {message.GetType().Name}");
        }

        await foreach (IMessage streamMessage in openAIProvider.StreamPromptAsync(promptReceivedMessage.Content, cancellationToken))
        {
            yield return streamMessage;
        }
    }

    public IAsyncEnumerable<IMessage> OnInvokeExtensionAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
    public IAsyncEnumerable<IMessage> OnHandleErrorAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
    public IAsyncEnumerable<IMessage> OnCleanUpAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
    public IAsyncEnumerable<IMessage> OnPanicAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
}

public sealed class UnhandledStateException(State state) : Exception($"Failed to dispatch state for unhandled state: {state}");

public interface IDispatcher
{
    IAsyncEnumerable<IMessage> DispatchAsync(State state, IMessage message, CancellationToken cancellationToken);
}

internal sealed class Dispatcher(IHandler handler) : IDispatcher
{
    public IAsyncEnumerable<IMessage> DispatchAsync(State state, IMessage message, CancellationToken cancellationToken) => state switch
    {
        State.Idle => handler.OnIdleAsync(cancellationToken),
        State.ParseInput => handler.OnParseInputAsync(message, cancellationToken),
        State.ExecuteCommand => handler.OnExecuteCommandAsync(cancellationToken),
        State.Generate => handler.OnGenerateAsync(message, cancellationToken),
        State.InvokeExtension => handler.OnInvokeExtensionAsync(cancellationToken),
        State.HandleError => handler.OnHandleErrorAsync(cancellationToken),
        State.CleanUp => handler.OnCleanUpAsync(cancellationToken),
        State.Panic => handler.OnPanicAsync(cancellationToken),
        _ => throw new UnhandledStateException(state)
    };
}

internal class AgentOrchestrator(IAgent agent, IDispatcher dispatcher)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        IMessage previousMessage = new EmptyMessage();

        while (!cancellationToken.IsCancellationRequested)
        {
            State currentState = agent.CurrentState.Identity;

            await foreach (IMessage message in dispatcher.DispatchAsync(currentState, previousMessage, cancellationToken))
            {
                if (message is TextChunkReceivedMessage textChunkReceivedMessage)
                {
                    // Update UI.
                    continue;
                }

                agent.Trigger(message);

                previousMessage = message;
            }

            if (currentState == State.Panic)
            {
                break;
            }

            await Task.Yield();
        }
    }
}