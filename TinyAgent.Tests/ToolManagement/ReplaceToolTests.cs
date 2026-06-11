namespace TinyAgent.Tests.ToolManagement;

public class ReplaceToolTests
{
    private readonly Fixture _fixture = new();
    private readonly string _dataDirectory = Path.Combine(TestHelpers.GetSourceDirectory(), "..", "data");

    public ReplaceToolTests()
    {
        foreach (string file in Directory.GetFiles(_dataDirectory, "replace_test_*.txt"))
        {
            File.Delete(file);
        }
    }

    [Fact]
    public async Task ExecuteAsync_When_ValidMatch_Should_ReplaceText()
    {
        // Arrange.
        string dataPath = Path.Combine(_dataDirectory, $"replace_test_{Guid.NewGuid()}.txt");

        // Create a test file with known content.
        File.WriteAllText(dataPath, "Hello World");

        Mock<IToolHelpers> toolHelpersMock = new();
        toolHelpersMock.Setup(helper => helper.TryDeserializeArguments(It.IsAny<string>(), out It.Ref<ReplaceTool.ReplaceArguments?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string arguments, out ReplaceTool.ReplaceArguments? deserializedArgs, out string? errorMessage) =>
            {
                deserializedArgs = new ReplaceTool.ReplaceArguments(dataPath, "World", "Universe");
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

        ITool tool = new ReplaceTool(toolHelpersMock.Object);

        // Act.
        ToolResult result = await tool.ExecuteAsync(_fixture.Create<string>(), TestContext.Current.CancellationToken);

        // Assert.
        Assert.True(result.Success);
        Assert.Equal("Hello Universe", File.ReadAllText(dataPath));
    }

    [Fact]
    public async Task ExecuteAsync_When_MultipleMatches_Should_ReturnError()
    {
        // Arrange.
        string dataPath = Path.Combine(_dataDirectory, $"replace_multiple.txt");

        Mock<IToolHelpers> toolHelpersMock = new();
        toolHelpersMock.Setup(helper => helper.TryDeserializeArguments(It.IsAny<string>(), out It.Ref<ReplaceTool.ReplaceArguments?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string arguments, out ReplaceTool.ReplaceArguments? deserializedArgs, out string? errorMessage) =>
            {
                deserializedArgs = new ReplaceTool.ReplaceArguments(dataPath, "World", "Universe");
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

        ITool tool = new ReplaceTool(toolHelpersMock.Object);

        // Act.
        ToolResult result = await tool.ExecuteAsync(_fixture.Create<string>(), TestContext.Current.CancellationToken);

        // Assert.
        Assert.False(result.Success);
        Assert.Contains("appears more than once", result.Error);
    }

    [Fact]
    public async Task ExecuteAsync_When_NoMatch_Should_ReturnError()
    {
        // Arrange.
        string dataPath = Path.Combine(_dataDirectory, $"replace_test.txt");

        Mock<IToolHelpers> toolHelpersMock = new();
        toolHelpersMock.Setup(helper => helper.TryDeserializeArguments(It.IsAny<string>(), out It.Ref<ReplaceTool.ReplaceArguments?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string arguments, out ReplaceTool.ReplaceArguments? deserializedArgs, out string? errorMessage) =>
            {
                deserializedArgs = new ReplaceTool.ReplaceArguments(dataPath, "Universe", "Universe");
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

        ITool tool = new ReplaceTool(toolHelpersMock.Object);

        // Act.
        ToolResult result = await tool.ExecuteAsync(_fixture.Create<string>(), TestContext.Current.CancellationToken);

        // Assert.
        Assert.False(result.Success);
        Assert.Contains("not found", result.Error);
    }
}


