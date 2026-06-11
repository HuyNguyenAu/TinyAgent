namespace TinyAgent.Tests.TerminalUI;

public class CommandParserTests
{
    [Theory]
    [InlineData("/new", "new")]
    [InlineData("/quit", "quit")]
    [InlineData("/NEW", "new")]
    [InlineData("/QuIt", "quit")]
    [InlineData("/new  ", "new")]
    [InlineData("/quit\t", "quit")]
    public void TryParseCommand_When_Command_Is_Valid_Should_Return_True_For_Valid_Command(string value, string expectedCommand)
    {
        // Arrange.
        CommandParser parser = new();

        // Act.
        bool result = parser.TryParseCommand(value, out string? commandName);

        // Assert.
        Assert.True(result);
        Assert.Equal(expectedCommand, commandName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("new")]
    [InlineData("quit")]
    public void TryParseCommand_When_Value_Has_No_Slash_Prefix_Should_Return_False(string value)
    {
        // Arrange.
        CommandParser parser = new();

        // Act.
        bool result = parser.TryParseCommand(value, out string? commandName);

        // Assert.
        Assert.False(result);
        Assert.Null(commandName);
    }

    [Theory]
    [InlineData("/unknown", "unknown")]
    [InlineData("/new command", "new command")]
    [InlineData("/-new", "-new")]
    public void TryParseCommand_When_Value_Has_Slash_Prefix_Should_Return_True_With_CommandName(string value, string expectedCommand)
    {
        // Arrange.
        CommandParser parser = new();

        // Act.
        bool result = parser.TryParseCommand(value, out string? commandName);

        // Assert.
        Assert.True(result);
        Assert.Equal(expectedCommand, commandName);
    }
}

