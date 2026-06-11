using System.Text.Json;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace TinyAgent.Tests.ToolManagement;

public class ToolHelperTests
{
    private readonly Fixture _fixture = new();
    private readonly string _dataDirectory = Path.Combine(TestHelpers.GetSourceDirectory(), "..", "data");

    public ToolHelperTests()
    {
        string toolHelpersPath = Path.Combine(_dataDirectory, "tool_helpers");

        if (Directory.Exists(toolHelpersPath))
        {
            Directory.Delete(toolHelpersPath, true);
        }
    }

    [Fact]
    public void TryDeserializeArguments_When_JsonIsValid_Should_ReturnTrue()
    {
        // Arrange.
        string json = JsonSerializer.Serialize(new ReadFileTool.ReadFileArguments("test.txt", 10), ToolHelpers.JsonOptions);

        ToolHelpers toolHelpers = new();

        // Act.
        bool result = toolHelpers.TryDeserializeArguments(json, out ReadFileTool.ReadFileArguments? args, out string? error);

        // Assert.
        Assert.True(result);
        Assert.NotNull(args);
        Assert.Equal("test.txt", args!.Path);
        Assert.Equal(10, args.Offset);
        Assert.Null(error);
    }

    [Fact]
    public void TryDeserializeArguments_When_JsonIsInvalid_Should_ReturnFalse()
    {
        // Arrange.
        ToolHelpers toolHelpers = new();

        // Act.
        bool result = toolHelpers.TryDeserializeArguments(_fixture.Create<string>(), out ReadFileTool.ReadFileArguments? args, out string? error);

        // Assert.
        Assert.False(result);
        Assert.Null(args);
        Assert.NotNull(error);
    }

    [Fact]
    public void TryGetRequiredPath_When_PathIsInsideCwd_Should_ReturnTrue()
    {
        // Arrange.
        string path = "test.txt";

        ToolHelpers toolHelpers = new();

        // Act.
        bool result = toolHelpers.TryGetRequiredPath(path, out string? resolvedPath, out string? error);

        // Assert.
        Assert.True(result);
        Assert.NotNull(resolvedPath);
        Assert.EndsWith("test.txt", resolvedPath);
        Assert.Null(error);
    }

    [Fact]
    public void TryGetRequiredPath_When_PathIsOutsideCwd_Should_ReturnFalse()
    {
        // Arrange
        string path = "../outside.txt";

        ToolHelpers toolHelpers = new();

        // Act
        bool result = toolHelpers.TryGetRequiredPath(path, out string? resolvedPath, out string? error);

        // Assert
        Assert.False(result);
        Assert.Null(resolvedPath);
        Assert.Contains("outside the current working directory", error);
    }

    [Fact]
    public void EnsureDirectoryExists_When_CalledWithFilePath_Should_CreateDirectory()
    {
        // Arrange.
        string path = Path.Combine(_dataDirectory, "tool_helpers", _fixture.Create<string>() + ".txt");

        ToolHelpers toolHelpers = new();

        // Act.
        toolHelpers.EnsureDirectoryExists(path);

        // Assert.
        Assert.True(Directory.Exists(Path.GetDirectoryName(path)));
    }
}


