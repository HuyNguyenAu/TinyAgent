namespace TinyAgent.Tests.ToolManagement;

public class WriteFileToolTests
{
    private readonly Fixture _fixture = new();
    private readonly string _dataDirectory = Path.Combine(TestHelpers.GetSourceDirectory(), "..", "data");

    public WriteFileToolTests()
    {
        foreach (string file in Directory.GetFiles(_dataDirectory, "write_test_*.txt"))
        {
            File.Delete(file);
        }
    }

    [Fact]
    public async Task ExecuteAsync_When_ValidArguments_Should_WriteFile()
    {
        // Arrange.
        string contents = "Hello World";
        string dataPath = Path.Combine(_dataDirectory, $"write_test_{Guid.NewGuid()}.txt");

        Mock<IToolHelpers> toolHelpersMock = new();
        toolHelpersMock.Setup(helper => helper.TryDeserializeArguments(It.IsAny<string>(), out It.Ref<WriteFileTool.WriteFileArguments?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string arguments, out WriteFileTool.WriteFileArguments? deserializedArgs, out string? errorMessage) =>
            {
                deserializedArgs = new WriteFileTool.WriteFileArguments(dataPath, contents);
                errorMessage = null;
                return true;
            });
        toolHelpersMock.Setup(helper => helper.TryGetRequiredPath(It.IsAny<string>(), out It.Ref<string?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string path, out string? resolvedPath, out string? errorMessage) =>
            {
                resolvedPath = dataPath;
                errorMessage = null;
                return true;
            });

        ITool tool = new WriteFileTool(toolHelpersMock.Object);

        // Act.
        ToolResult result = await tool.ExecuteAsync(_fixture.Create<string>(), TestContext.Current.CancellationToken);

        // Assert.
        Assert.True(result.Success);
        Assert.True(File.Exists(dataPath));
        Assert.Equal(contents, File.ReadAllText(dataPath));
    }

    [Fact]
    public async Task ExecuteAsync_When_PathIsOutsideCwd_Should_ReturnError()
    {
        // Arrange.
        string error = "Access denied: path is outside the current working directory.";
        string dataPath = Path.Combine(_dataDirectory, "..\\..\\write_test.txt");

        Mock<IToolHelpers> toolHelpersMock = new();
        toolHelpersMock.Setup(helper => helper.TryDeserializeArguments(It.IsAny<string>(), out It.Ref<WriteFileTool.WriteFileArguments?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string arguments, out WriteFileTool.WriteFileArguments? deserializedArgs, out string? errorMessage) =>
            {
                deserializedArgs = new WriteFileTool.WriteFileArguments(dataPath, _fixture.Create<string>());
                errorMessage = null;
                return true;
            });
        toolHelpersMock.Setup(helper => helper.TryGetRequiredPath(It.IsAny<string>(), out It.Ref<string?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string path, out string? resolvedPath, out string? errorMessage) =>
            {
                resolvedPath = null;
                errorMessage = error;
                return false;
            });

        ITool tool = new WriteFileTool(toolHelpersMock.Object);

        // Act.
        ToolResult result = await tool.ExecuteAsync(_fixture.Create<string>(), TestContext.Current.CancellationToken);

        // Assert.
        Assert.False(result.Success);
        Assert.Equal(error, result.Error);
    }
}


