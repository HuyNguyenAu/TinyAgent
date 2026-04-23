using AutoFixture;
using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class InputProviderTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public async Task GetUserInputAsync_Should_Return_String()
    {
        // Arrange.
        string expectedInput = _fixture.Create<string>();
        using StringReader reader = new(expectedInput);

        Console.SetIn(reader);

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        InputProvider inputProvider = new();

        // Act.
        string result = await inputProvider.GetUserInputAsync(cancellationToken);

        // Assert.
        Assert.Equal(expectedInput, result);
    }

    [Fact]
    public void TryParseCommand_Should_Return_True_For_Valid_Commands()
    {
        // Arrange.
        InputProvider inputProvider = new();

        // Act & Assert.
        foreach (string command in new[] { Command.New, Command.Quit })
        {
            string commandValue = $"/{command}";
            bool result = inputProvider.TryParseCommand(commandValue, out string parsedCommand);

            Assert.True(result);
            Assert.Equal(command, parsedCommand);
        }
    }

    [Fact]
    public void TryParseCommand_Should_Return_False_For_Invalid_Commands()
    {
        // Arrange.
        InputProvider inputProvider = new();

        // Act.
        bool result = inputProvider.TryParseCommand($"/{_fixture.Create<string>()}", out string parsedCommand);

        // Assert.
        Assert.False(result);
        Assert.Equal(string.Empty, parsedCommand);
    }

    [Theory]
    [InlineData("/new", "new")]
    [InlineData("/quit", "quit")]
    [InlineData("/NEW", "new")]
    [InlineData("/QuIt", "quit")]
    [InlineData("/new  ", "new")]
    [InlineData("/quit\t", "quit")]
    public void TryParseCommand_Should_Return_True_For_Valid_Command(string value, string expectedCommand)
    {
        // Arrange.
        InputProvider inputProvider = new();

        // Act.
        bool result = inputProvider.TryParseCommand(value, out string commandName);

        // Assert.
        Assert.True(result);
        Assert.Equal(expectedCommand, commandName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("new")]
    [InlineData("quit")]
    [InlineData("/unknown")]
    [InlineData("/new command")]
    [InlineData("/-new")]
    public void TryParseCommand_Should_Return_False_For_Invalid_Command(string value)
    {
        // Arrange.
        InputProvider inputProvider = new();

        // Act.
        bool result = inputProvider.TryParseCommand(value, out string commandName);

        // Assert.
        Assert.False(result);
        Assert.Equal(string.Empty, commandName);
    }
}
