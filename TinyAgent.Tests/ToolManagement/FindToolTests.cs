namespace TinyAgent.Tests.ToolManagement;

public class FindToolTests
{
    private readonly Fixture _fixture = new();
    private readonly string _dataDirectory = Path.Combine(TestHelpers.GetSourceDirectory(), "..", "data");

    [Fact]
    public async Task Execute_When_ValidPattern_Should_ReturnMatches()
    {
        // Arrange.
        string dataPath = Path.Combine(_dataDirectory, "find_test");

        Mock<IToolHelpers> toolHelpersMock = new();
        toolHelpersMock.Setup(helper => helper.TryDeserializeArguments(It.IsAny<string>(), out It.Ref<FindTool.FindArguments?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string arguments, out FindTool.FindArguments? deserializedArgs, out string? errorMessage) =>
            {
                deserializedArgs = new FindTool.FindArguments(dataPath, "test");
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

        ITool tool = new FindTool(toolHelpersMock.Object);

        // Act.
        ToolResult result = await tool.ExecuteAsync(_fixture.Create<string>(), TestContext.Current.CancellationToken);

        // Assert.
        Assert.True(result.Success);
        Assert.Contains("test_file.txt", result.Result);
        Assert.Contains("test_dir", result.Result);
    }

    [Fact]
    public async Task Execute_When_NoMatches_Should_ReturnNoMatchesFoundMessage()
    {
        // Arrange.
        string dataPath = Path.Combine(_dataDirectory, "find_test");

        Mock<IToolHelpers> toolHelpersMock = new();
        toolHelpersMock.Setup(helper => helper.TryDeserializeArguments(It.IsAny<string>(), out It.Ref<FindTool.FindArguments?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string arguments, out FindTool.FindArguments? deserializedArgs, out string? errorMessage) =>
            {
                deserializedArgs = new FindTool.FindArguments(dataPath, "nomatch");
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

        ITool tool = new FindTool(toolHelpersMock.Object);

        // Act.
        ToolResult result = await tool.ExecuteAsync(_fixture.Create<string>(), TestContext.Current.CancellationToken);

        // Assert.
        Assert.True(result.Success);
        Assert.Equal("No matches found.", result.Result);
    }
}


