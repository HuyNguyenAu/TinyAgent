using Microsoft.Extensions.Options;

namespace TinyAgent.Tests.ToolManagement;

public class ToolCatalogTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public async Task GetTool_When_ToolExists_Should_ReturnTool()
    {
        // Arrange.
        Mock<IToolHelpers> toolHelpersMock = new();

        ReadFileTool tool = new(toolHelpersMock.Object);

        Mock<IToolLoader> toolLoaderMock = new();
        toolLoaderMock.Setup(loader => loader.LoadToolsFromDirectoryAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([tool]);

        IOptions<ToolOptions> toolOptions = Options.Create(new ToolOptions { DirectoryPath = _fixture.Create<string>(), SearchPattern = _fixture.Create<string>(), CompiledDirectoryPath = _fixture.Create<string>() });

        ToolCatalog catalog = new(toolLoaderMock.Object, toolOptions);
        await catalog.DiscoverToolsAsync(TestContext.Current.CancellationToken);

        // Act.
        ITool? result = catalog.GetTool(tool.Name);

        // Assert.
        Assert.NotNull(result);
        Assert.Equal(tool.Name, result.Name);
        Assert.Equal(tool.Description, result.Description);
        Assert.Equal(tool.DisplayName, result.DisplayName);
    }

    [Fact]
    public async Task GetTool_When_ToolDoesNotExist_Should_ReturnNull()
    {
        // Arrange.
        Mock<IToolLoader> toolLoaderMock = new();
        toolLoaderMock.Setup(loader => loader.LoadToolsFromDirectoryAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
        .ReturnsAsync([]);

        IOptions<ToolOptions> toolOptions = Options.Create(new ToolOptions { DirectoryPath = _fixture.Create<string>(), SearchPattern = _fixture.Create<string>(), CompiledDirectoryPath = _fixture.Create<string>() });

        ToolCatalog catalog = new(toolLoaderMock.Object, toolOptions);
        await catalog.DiscoverToolsAsync(TestContext.Current.CancellationToken);

        // Act.
        ITool? result = catalog.GetTool(_fixture.Create<string>());

        // Assert.
        Assert.Null(result);
    }

    [Fact]
    public async Task GetTools_When_Called_Should_ReturnAllTools()
    {
        // Arrange.
        Mock<IToolHelpers> toolHelpersMock = new();

        ITool[] tools = [new ReadFileTool(toolHelpersMock.Object), new WriteFileTool(toolHelpersMock.Object)];

        Mock<IToolLoader> toolLoaderMock = new();
        toolLoaderMock.Setup(loader => loader.LoadToolsFromDirectoryAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(tools);

        IOptions<ToolOptions> toolOptions = Options.Create(new ToolOptions { DirectoryPath = _fixture.Create<string>(), SearchPattern = _fixture.Create<string>(), CompiledDirectoryPath = _fixture.Create<string>() });

        ToolCatalog catalog = new(toolLoaderMock.Object, toolOptions);
        await catalog.DiscoverToolsAsync(TestContext.Current.CancellationToken);

        // Act.
        IEnumerable<ITool> result = catalog.GetTools();

        // Assert.
        Assert.Equal(2, result.Count());
        Assert.Contains(tools[0], result);
        Assert.Contains(tools[1], result);
    }
}

