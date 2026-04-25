using AutoFixture;
using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class InputServiceTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public async Task GetUserInputAsync_When_Called_Should_Return_String()
    {
        // Arrange.
        string expectedInput = _fixture.Create<string>();
        using StringReader reader = new(expectedInput);

        Console.SetIn(reader);

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        InputService inputService = new();

        // Act.
        string result = await inputService.GetUserInputAsync(cancellationToken);

        // Assert.
        Assert.Equal(expectedInput, result);
    }

    [Fact]
    public void TryParseCommand_When_Command_Is_Valid_Should_Return_True()
    {
        // Arrange.
        InputService inputService = new();

        // Act & Assert.
        foreach (string command in new[] { Command.New, Command.Quit })
        {
            string commandValue = $"/{command}";
            bool result = inputService.TryParseCommand(commandValue, out string parsedCommand);

            Assert.True(result);
            Assert.Equal(command, parsedCommand);
        }
    }

    [Fact]
    public void TryParseCommand_When_Command_Is_Invalid_Should_Return_False()
    {
        // Arrange.
        InputService inputService = new();

        // Act.
        bool result = inputService.TryParseCommand($"/{_fixture.Create<string>()}", out string parsedCommand);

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
    public void TryParseCommand_When_Command_Is_Valid_Should_Return_True_For_Valid_Command(string value, string expectedCommand)
    {
        // Arrange.
        InputService inputService = new();

        // Act.
        bool result = inputService.TryParseCommand(value, out string commandName);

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
    public void TryParseCommand_When_Command_Is_Invalid_Should_Return_False_For_Invalid_Command(string value)
    {
        // Arrange.
        InputService inputService = new();

        // Act.
        bool result = inputService.TryParseCommand(value, out string commandName);

        // Assert.
        Assert.False(result);
        Assert.Equal(string.Empty, commandName);
    }
}
