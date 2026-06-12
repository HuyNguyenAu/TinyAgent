namespace TinyAgent.Core.TerminalUI;

public interface ITerminal : IConsumer
{
    Task<string> GetUserInputAsync(CancellationToken cancellationToken);
}

internal sealed class Terminal : ITerminal
{
    private bool _isFirstAssistantMessage = true;

    public void OnMessage(IMessage message)
    {
        switch (message)
        {
            case OpenAITextYielded openAITextYielded:
                WriteAssistantText(openAITextYielded.PartialContent);
                break;
            case OpenAIGenerationCompleted openAIGenerationCompleted:
                WriteLineAndReset(openAIGenerationCompleted.FinalContent ?? string.Empty);
                break;
            case UserInputReceived:
                EndAssistantLineIfStarted();
                break;
            case ToolExecutionStarted toolExecutionStarted:
                EndAssistantLineIfStarted();
                WriteColoredLine($"  {toolExecutionStarted.Content}", ConsoleColor.DarkGray);
                break;
            case ToolExecutionFailed toolFailed:
                EndAssistantLineIfStarted();
                WriteColoredLine($"  Error: {toolFailed.Reason}", ConsoleColor.Red);
                break;
            case RetryRequested retry:
                EndAssistantLineIfStarted();
                WriteColoredLine($"  Retry: {retry.Reason}", ConsoleColor.Yellow);
                break;
            case AbortRequested abort:
                EndAssistantLineIfStarted();
                WriteColoredLine($"  Abort: {abort.Reason}", ConsoleColor.Red);
                break;
            case ErrorOccurred error:
                EndAssistantLineIfStarted();
                WriteColoredLine($"  Error: {error.Reason}", ConsoleColor.Red);
                break;
            case SessionClearRequested:
                Console.Clear();
                break;
            case ToolsDiscovered toolsDiscovered:
                WriteColoredLine($"  Loaded tools: {string.Join(", ", toolsDiscovered.ToolNames)}", ConsoleColor.DarkGray);
                break;
        }
    }

    public async Task<string> GetUserInputAsync(CancellationToken cancellationToken)
    {
        WriteColoredLine();
        WriteColoredLine("> ", ConsoleColor.DarkYellow, newLine: false);
        return await Console.In.ReadLineAsync(cancellationToken) ?? string.Empty;
    }

    private void WriteAssistantText(string content)
    {
        if (_isFirstAssistantMessage)
        {
            WriteColoredLine();
            WriteColoredLine("˙✦ ", ConsoleColor.DarkGreen, newLine: false);
            _isFirstAssistantMessage = false;
        }

        Console.Write(content);
    }

    private void WriteLineAndReset(string content)
    {
        _isFirstAssistantMessage = true;
        WriteColoredLine($"{content}", ConsoleColor.Cyan);
    }

    private void EndAssistantLineIfStarted()
    {
        if (!_isFirstAssistantMessage)
        {
            _isFirstAssistantMessage = true;
             WriteColoredLine();
        }
    }

    private static void WriteColoredLine(string text = "", ConsoleColor color = ConsoleColor.White, bool newLine = true)
    {
        Console.ForegroundColor = color;

        if (newLine)
        {
            Console.WriteLine(text);
        }
        else
        {
            Console.Write(text);
        }

        Console.ResetColor();
    }
}

