namespace TinyAgent.Tests.OpenAI;

public class SystemPromptServiceTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public void GetSystemPrompt_When_Called_Should_IncludeToolDescriptionsAndCurrentContext()
    {
        // Arrange.
        Mock<ITool> tool = new();
        tool.Setup(tool => tool.Name).Returns(_fixture.Create<string>());
        tool.Setup(tool => tool.Description).Returns(_fixture.Create<string>());

        Mock<IToolCatalog> mockToolCatalog = new();
        mockToolCatalog.Setup(catalog => catalog.GetTools()).Returns(
        [
            tool.Object
        ]);

        SystemPromptService promptService = new(mockToolCatalog.Object);

        // Act.
        string prompt = promptService.GetSystemPrompt();

        // Assert.
        Assert.Contains("You are a coding agent harness.", prompt);
        Assert.Contains("Available tools:", prompt);
        Assert.Contains($"- {tool.Object.Name}: {tool.Object.Description}", prompt);
        Assert.Contains("Current date:", prompt);
        Assert.Contains("Current operating system:", prompt);
        Assert.Contains("Current working directory:", prompt);
    }
}

