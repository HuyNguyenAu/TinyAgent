namespace TinyAgent.Tests.ToolManagement;

public class ReadFileToolTests
{
    private readonly Fixture _fixture = new();
    private readonly string _dataDirectory = Path.Combine(TestHelpers.GetSourceDirectory(), "..", "data");
    private readonly Mock<IToolHelpers> _toolHelpersMock = new();

    [Fact]
    public async Task Execute_When_ExistingFile_Should_ReadContent()
    {
        // Arrange.
        string dataPath = Path.Combine(_dataDirectory, "read_test.txt");
        ReadFileTool.ReadFileArguments expectedArgs = new(dataPath);

        _toolHelpersMock.Setup(helper => helper.TryDeserializeArguments(It.IsAny<string>(), out It.Ref<ReadFileTool.ReadFileArguments?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string _, out ReadFileTool.ReadFileArguments? deserializedArgs, out string? errorMessage) =>
            {
                deserializedArgs = expectedArgs;
                errorMessage = null;
                return true;
            });

        _toolHelpersMock.Setup(helper => helper.TryGetRequiredPath(It.IsAny<string>(), out It.Ref<string?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string path, out string? resolvedPath, out string? errorMessage) =>
            {
                resolvedPath = path;
                errorMessage = null;
                return true;
            });

        ReadFileTool tool = new(_toolHelpersMock.Object);

        // Act.
        ToolResult result = await tool.ExecuteAsync("args", TestContext.Current.CancellationToken);

        // Assert.
        Assert.True(result.Success);
        Assert.Contains("Line 1", result.Result);
        Assert.Contains("Line 2", result.Result);
        Assert.Contains("Line 3", result.Result);
    }

    [Fact]
    public async Task Execute_When_OffsetAndLimitProvided_Should_ReadPartialContent()
    {
        // Arrange.
        string dataPath = Path.Combine(_dataDirectory, "read_test.txt");
        ReadFileTool.ReadFileArguments expectedArgs = new(dataPath, 1, 2);

        _toolHelpersMock.Setup(helper => helper.TryDeserializeArguments(It.IsAny<string>(), out It.Ref<ReadFileTool.ReadFileArguments?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string _, out ReadFileTool.ReadFileArguments? deserializedArgs, out string? errorMessage) =>
            {
                deserializedArgs = expectedArgs;
                errorMessage = null;
                return true;
            });

        _toolHelpersMock.Setup(helper => helper.TryGetRequiredPath(It.IsAny<string>(), out It.Ref<string?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string path, out string? resolvedPath, out string? errorMessage) =>
            {
                resolvedPath = path;
                errorMessage = null;
                return true;
            });

        ReadFileTool tool = new(_toolHelpersMock.Object);

        // Act.
        ToolResult result = await tool.ExecuteAsync("args", TestContext.Current.CancellationToken);

        // Assert.
        Assert.True(result.Success);
        Assert.Contains("Line 2", result.Result);
        Assert.Contains("Line 3", result.Result);
    }

    [Fact]
    public async Task Execute_When_FileNotFound_Should_ReturnError()
    {
        // Arrange.
        string dataPath = Path.Combine(_dataDirectory, "nonexistent.txt");
        ReadFileTool.ReadFileArguments expectedArgs = new(dataPath);

        _toolHelpersMock.Setup(helper => helper.TryDeserializeArguments(It.IsAny<string>(), out It.Ref<ReadFileTool.ReadFileArguments?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string _, out ReadFileTool.ReadFileArguments? deserializedArgs, out string? errorMessage) =>
            {
                deserializedArgs = expectedArgs;
                errorMessage = null;
                return true;
            });

        _toolHelpersMock.Setup(helper => helper.TryGetRequiredPath(It.IsAny<string>(), out It.Ref<string?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string path, out string? resolvedPath, out string? errorMessage) =>
            {
                resolvedPath = path;
                errorMessage = null;
                return true;
            });

        ReadFileTool tool = new(_toolHelpersMock.Object);

        // Act.
        ToolResult result = await tool.ExecuteAsync("args", TestContext.Current.CancellationToken);

        // Assert.
        Assert.False(result.Success);
        Assert.Contains("File does not exist", result.Error);
    }
}


