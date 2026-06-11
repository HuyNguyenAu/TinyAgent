namespace TinyAgent.Tests.TerminalUI;

public class TerminalAdapterTests
{
    [Fact]
    public void OnMessage_When_AssistantStream_Is_Interrupted_By_ToolCall_Should_Flush_And_Reset_AssistantPrefix()
    {
        // Arrange.
        using StringWriter writer = new();
        TextWriter originalOut = Console.Out;
        Console.SetOut(writer);

        try
        {
            Terminal consumer = new();

            // Act.
            consumer.OnMessage(new OpenAITextYielded("Hello "));
            consumer.OnMessage(new ToolExecutionStarted("[tool-name] [arguments]"));
            consumer.OnMessage(new OpenAITextYielded("world"));

            // Assert.
            // First message: "\r\n˙✦ Hello "
            // Tool started: "\r\n  [tool-name] [arguments]\r\n"
            // Second message: "\r\n˙✦ world"
            string expected = $"{Environment.NewLine}˙✦ Hello {Environment.NewLine}  [tool-name] [arguments]{Environment.NewLine}{Environment.NewLine}˙✦ world";
            Assert.Equal(expected, writer.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [Fact]
    public void OnMessage_When_ToolExecutionFailed_Is_Received_Should_Write_ToolError()
    {
        // Arrange.
        using StringWriter writer = new();
        TextWriter originalOut = Console.Out;
        Console.SetOut(writer);

        try
        {
            Terminal consumer = new();

            // Act.
            consumer.OnMessage(new ToolExecutionFailed("tool-id", "tool-name", "something went wrong"));

            // Assert.
            Assert.Equal($"  Error: something went wrong{Environment.NewLine}", writer.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }
}

