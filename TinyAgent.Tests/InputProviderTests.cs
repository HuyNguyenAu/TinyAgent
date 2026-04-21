using AutoFixture;
using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class InputProviderTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public async Task InputProvider_GetUserInputAsync_Should_Return_String()
    {
        // Arrange.
        string expectedInput = _fixture.Create<string>();
        using StringReader reader = new(expectedInput);

        Console.SetIn(reader);

        CancellationTokenSource cancellationTokenSource = new();
        InputProvider inputProvider = new();

        // Act.
        string result = await inputProvider.GetUserInputAsync(cancellationTokenSource.Token);

        // Assert.
        Assert.Equal(expectedInput, result);
    }

    [Fact]
    public void InputProvider_TryParseCommand_Should_Return_True_For_Valid_Commands()
    {
        // Arrange.
        InputProvider inputProvider = new();

        // Act & Assert.
        foreach (Command command in Enum.GetValues<Command>())
        {
            string commandValue = $"/{command.ToString().ToLower()}";
            bool result = inputProvider.TryParseCommand(commandValue, out Command? parsedCommand);

            Assert.True(result);
            Assert.Equal(command, parsedCommand);
        }
    }

    [Fact]
    public void InputProvider_TryParseCommand_Should_Return_False_For_Invalid_Commands()
    {
        // Arrange.
        InputProvider inputProvider = new();

        // Act & Assert.
        foreach (Command command in Enum.GetValues<Command>())
        {
            bool result = inputProvider.TryParseCommand(command.ToString(), out Command? parsedCommand);

            Assert.False(result);
            Assert.Null(parsedCommand);
        }
    }
}
