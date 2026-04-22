using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class CommandTests
{
    [Theory]
    [InlineData("/new", "new")]
    [InlineData("/quit", "quit")]
    [InlineData("/NEW", "new")]
    [InlineData("/QuIt", "quit")]
    [InlineData("/new  ", "new")]
    [InlineData("/quit\t", "quit")]
    public void Command_TryParse_Should_Return_True_For_Valid_Command(string value, string expectedCommand)
    {
        // Act.
        bool result = Command.TryParse(value, out string commandName);

        // Assert.
        Assert.True(result);
        Assert.Equal(expectedCommand, commandName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("new")]
    [InlineData("quit")]
    [InlineData("/unknown")]
    [InlineData("/new command")]
    [InlineData("/-new")]
    public void Command_TryParse_Should_Return_False_For_Invalid_Command(string value)
    {
        // Act.
        bool result = Command.TryParse(value, out string commandName);

        // Assert.
        Assert.False(result);
        Assert.Equal(string.Empty, commandName);
    }
}
