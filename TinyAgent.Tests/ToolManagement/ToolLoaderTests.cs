
using Microsoft.Extensions.Logging;

namespace TinyAgent.Tests.ToolManagement;

public class ToolLoaderTests : IDisposable
{
    private readonly Fixture _fixture = new();
    private readonly string _dataDirectory = Path.Combine(TestHelpers.GetSourceDirectory(), "..", "data");
    private readonly string _compiledDataDirectory = Path.Combine(TestHelpers.GetSourceDirectory(), "..", "data", "compiled");
    private readonly Mock<ILogger<ToolLoader>> _loggerMock = new();

    public ToolLoaderTests()
    {
        if (Directory.Exists(_compiledDataDirectory))
        {
            Directory.Delete(_compiledDataDirectory, true);
        }

        Directory.CreateDirectory(_compiledDataDirectory);
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);

        if (Directory.Exists(_compiledDataDirectory))
        {
            Directory.Delete(_compiledDataDirectory, true);
        }
    }

    [Theory]
    [InlineData("NonExistentDirectory")]
    [InlineData("")]
    [InlineData(" ")]
    public async Task LoadToolsFromDirectory_When_DirectoryDoesNotExist_Should_ThrowException(string directoryPath)
    {
        // Arrange.
        ToolLoader toolLoader = new(_loggerMock.Object);

        // Act & Assert.
        await Assert.ThrowsAsync<ArgumentException>(() => toolLoader.LoadToolsFromDirectoryAsync(directoryPath, "*", _compiledDataDirectory, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task LoadToolsFromDirectory_When_CompiledToolDoesNotExist_Should_CompileAndLoad()
    {
        // Arrange.
        ToolLoader toolLoader = new(_loggerMock.Object);
        string dllPath = Path.Combine(_compiledDataDirectory, "ValidTool.dll");

        // Act.
        ITool[] tools = [.. await toolLoader.LoadToolsFromDirectoryAsync(_dataDirectory, "ValidTool.cs", _compiledDataDirectory, TestContext.Current.CancellationToken)];

        // Assert.
        Assert.Single(tools);
        Assert.Equal("ValidTool", tools[0].Name);
        Assert.True(File.Exists(dllPath), "DLL should have been created.");
    }

    [Fact]
    public async Task LoadToolsFromDirectory_When_CompiledToolIsUpToDate_Should_LoadWithoutCompiling()
    {
        // Arrange.
        ToolLoader toolLoader = new(_loggerMock.Object);
        string dllPath = Path.Combine(_compiledDataDirectory, "ValidTool.dll");

        // Initial compilation to get a valid DLL.
        await toolLoader.LoadToolsFromDirectoryAsync(_dataDirectory, "ValidTool.cs", _compiledDataDirectory, TestContext.Current.CancellationToken);

        // Set DLL write time to be in the future (up-to-date).
        DateTime futureTime = DateTime.Now.AddDays(1);
        File.SetLastWriteTime(dllPath, futureTime);
        DateTime beforeLoadTime = File.GetLastWriteTime(dllPath);

        // Act.
        ITool[] tools = [.. await toolLoader.LoadToolsFromDirectoryAsync(_dataDirectory, "ValidTool.cs", _compiledDataDirectory, TestContext.Current.CancellationToken)];

        // Assert.
        Assert.Single(tools);
        Assert.Equal(beforeLoadTime, File.GetLastWriteTime(dllPath));
    }

    [Fact]
    public async Task LoadToolsFromDirectory_When_CompiledToolIsOutdated_Should_RecompileAndLoad()
    {
        // Arrange.
        ToolLoader toolLoader = new(_loggerMock.Object);
        string dllPath = Path.Combine(_compiledDataDirectory, "ValidTool.dll");
        string sourcePath = Path.Combine(_dataDirectory, "ValidTool.cs");

        // Initial compilation to get a valid DLL.
        await toolLoader.LoadToolsFromDirectoryAsync(_dataDirectory, "ValidTool.cs", _compiledDataDirectory, TestContext.Current.CancellationToken);

        // Set DLL write time to be in the past (outdated).
        DateTime pastTime = File.GetLastWriteTime(sourcePath).AddDays(-1);
        File.SetLastWriteTime(dllPath, pastTime);
        DateTime beforeLoadTime = File.GetLastWriteTime(dllPath);

        // Act.
        ITool[] tools = [.. await toolLoader.LoadToolsFromDirectoryAsync(_dataDirectory, "ValidTool.cs", _compiledDataDirectory, TestContext.Current.CancellationToken)];

        // Assert.
        Assert.Single(tools);
        Assert.True(File.GetLastWriteTime(dllPath) > beforeLoadTime, "DLL write time should have been updated (recompiled).");
    }

    [Theory]
    [InlineData("NotATool.cs")]
    [InlineData("InvalidTool.cs")]
    public async Task LoadToolsFromDirectory_When_InvalidTool_Should_IgnoreIt(string fileName)
    {
        // Arrange.
        ToolLoader toolLoader = new(_loggerMock.Object);

        // Act.
        ITool[] tools = [.. await toolLoader.LoadToolsFromDirectoryAsync(_dataDirectory, fileName, _compiledDataDirectory, TestContext.Current.CancellationToken)];

        // Assert.
        Assert.Empty(tools);
    }

    [Fact]
    public async Task LoadToolsFromDirectory_When_CompilationFails_Should_NotThrowException()
    {
        // Arrange.
        ToolLoader toolLoader = new(_loggerMock.Object);

        // Act.
        IEnumerable<ITool> tools = await toolLoader.LoadToolsFromDirectoryAsync(_dataDirectory, "RegexFailTool.txt", _compiledDataDirectory, TestContext.Current.CancellationToken);

        // Assert.
        Assert.Empty(tools);
    }
}


