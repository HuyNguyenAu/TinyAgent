namespace TinyAgent.Tests.ToolManagement;

public class ExecuteCommandToolTests
{
    private readonly Mock<IToolHelpers> _toolHelpersMock = new();

    [Fact]
    public async Task Execute_When_EchoCommand_Should_ReturnOutput()
    {
        // Arrange.
        ExecuteCommandTool.ExecuteCommandArguments expectedArgs = new("cmd", "/c echo hello");
        _toolHelpersMock.Setup(helper => helper.TryDeserializeArguments(It.IsAny<string>(), out It.Ref<ExecuteCommandTool.ExecuteCommandArguments?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string _, out ExecuteCommandTool.ExecuteCommandArguments? deserializedArgs, out string? errorMessage) =>
            {
                deserializedArgs = expectedArgs;
                errorMessage = null;
                return true;
            });

        ExecuteCommandTool tool = new(_toolHelpersMock.Object);

        // Act.
        ToolResult result = await tool.ExecuteAsync("args", TestContext.Current.CancellationToken);

        // Assert.
        Assert.True(result.Success);
        Assert.Equal($"hello{Environment.NewLine}", result.Result);
    }

    [Fact]
    public async Task Execute_When_InvalidCommand_Should_ReturnError()
    {
        // Arrange.
        ExecuteCommandTool.ExecuteCommandArguments expectedArgs = new("invalid_command_that_does_not_exist", null);
        _toolHelpersMock.Setup(helper => helper.TryDeserializeArguments(It.IsAny<string>(), out It.Ref<ExecuteCommandTool.ExecuteCommandArguments?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string _, out ExecuteCommandTool.ExecuteCommandArguments? deserializedArgs, out string? errorMessage) =>
            {
                deserializedArgs = expectedArgs;
                errorMessage = null;
                return true;
            });

        ExecuteCommandTool tool = new(_toolHelpersMock.Object);

        // Act.
        ToolResult result = await tool.ExecuteAsync("args", TestContext.Current.CancellationToken);

        // Assert.
        Assert.False(result.Success);
        Assert.Contains("Failed to execute command.", result.Error);
    }

    [Fact]
    public async Task Execute_When_CommandFails_Should_ReturnFailureAndOutput()
    {
        // Arrange.
        ExecuteCommandTool.ExecuteCommandArguments expectedArgs = new("cmd", "/c exit 1");
        _toolHelpersMock.Setup(helper => helper.TryDeserializeArguments(It.IsAny<string>(), out It.Ref<ExecuteCommandTool.ExecuteCommandArguments?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string _, out ExecuteCommandTool.ExecuteCommandArguments? deserializedArgs, out string? errorMessage) =>
            {
                deserializedArgs = expectedArgs;
                errorMessage = null;
                return true;
            });

        ExecuteCommandTool tool = new(_toolHelpersMock.Object);

        // Act.
        ToolResult result = await tool.ExecuteAsync("args", TestContext.Current.CancellationToken);

        // Assert.
        Assert.False(result.Success);
    }
}

