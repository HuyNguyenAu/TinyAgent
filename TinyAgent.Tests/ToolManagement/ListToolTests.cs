namespace TinyAgent.Tests.ToolManagement;

public class ListToolTests
{
    private readonly Fixture _fixture = new();
    private readonly string _dataDirectory = Path.Combine(TestHelpers.GetSourceDirectory(), "..", "data");

    [Fact]
    public async Task Execute_When_ValidDirectory_Should_ListEntries()
    {
        // Arrange.
        string dataPath = Path.Combine(_dataDirectory, "list_test");

        Mock<IToolHelpers> toolHelpersMock = new();
        toolHelpersMock.Setup(helper => helper.TryDeserializeArguments(It.IsAny<string>(), out It.Ref<ListTool.ListFilesArguments?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string arguments, out ListTool.ListFilesArguments? deserializedArgs, out string? errorMessage) =>
            {
                deserializedArgs = new ListTool.ListFilesArguments(dataPath);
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

        ITool tool = new ListTool(toolHelpersMock.Object);

        // Act.
        ToolResult result = await tool.ExecuteAsync(_fixture.Create<string>(), TestContext.Current.CancellationToken);

        // Assert.
        Assert.True(result.Success);
        Assert.Contains("file1.txt", result.Result);
        Assert.Contains("dir1" + Path.DirectorySeparatorChar, result.Result);
    }

    [Fact]
    public async Task Execute_When_NonExistentDirectory_Should_ReturnError()
    {
        // Arrange.
        string dataPath = Path.Combine(_dataDirectory, "nonexistent");

        Mock<IToolHelpers> toolHelpersMock = new();
        toolHelpersMock.Setup(helper => helper.TryDeserializeArguments(It.IsAny<string>(), out It.Ref<ListTool.ListFilesArguments?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string arguments, out ListTool.ListFilesArguments? deserializedArgs, out string? errorMessage) =>
            {
                deserializedArgs = new ListTool.ListFilesArguments(dataPath);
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

        ITool tool = new ListTool(toolHelpersMock.Object);

        // Act.
        ToolResult result = await tool.ExecuteAsync(_fixture.Create<string>(), TestContext.Current.CancellationToken);

        // Assert.
        Assert.False(result.Success);
        Assert.Contains("Directory not found", result.Error);
    }
}


