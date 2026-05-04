using Moq;
using Xunit;

namespace TinyAgent.Tests;

public class SystemPromptServiceTests
{
    [Fact]
    public void GetSystemPrompt_When_SkillsAreDetected_Should_ReturnStructuredPromptWithSkillDetails()
    {
        // Arrange.
        SkillMessage[] detectedSkills = new[]
        {
            new SkillMessage(
                Name: "goodskill",
                Description: "A good skill for testing.",
                Location: "skills/goodskill/SKILL.md",
                License: "MIT",
                Compatibility: "net10.0",
                Metadata: new Dictionary<string, string> { ["author"] = "example" },
                Body: "# Good Skill\nThis skill does things."
            ),
            new SkillMessage(
                Name: "minskill",
                Description: "A minimal skill.",
                Location: "skills/minskill/SKILL.md",
                License: null,
                Compatibility: null,
                Metadata: null,
                Body: null
            )
        };

        Mock<ISkillCatalog> mockSkillCatalog = new();
        _ = mockSkillCatalog.Setup(service => service.DetectSkills()).Returns(detectedSkills);

        Mock<IToolCatalog> mockToolCatalog = new();
        SystemPromptService promptService = new(mockSkillCatalog.Object, mockToolCatalog.Object);

        // Act.
        string prompt = promptService.GetSystemPrompt();

        // Assert.
        Assert.Contains("You are an expert coding assistant operating inside pi, a coding agent harness.", prompt);
        Assert.Contains("The following skills provide specialized instructions for specific tasks.", prompt);
        Assert.Contains("<available_skills>", prompt);
        Assert.Contains("</available_skills>", prompt);
        Assert.Contains("    <name>goodskill</name>", prompt);
        Assert.Contains("    <description>A good skill for testing.</description>", prompt);
        Assert.Contains("    <location>skills/goodskill/SKILL.md</location>", prompt);
        Assert.Contains("    <name>minskill</name>", prompt);
        Assert.Contains("    <description>A minimal skill.</description>", prompt);
        Assert.Contains("    <location>skills/minskill/SKILL.md</location>", prompt);
        Assert.Contains("Current date:", prompt);
        Assert.Contains("Current working directory:", prompt);

        mockSkillCatalog.Verify(service => service.DetectSkills(), Times.Once);
    }

    [Fact]
    public void GetSystemPrompt_When_NoSkillsDetected_Should_ReturnEmptyAvailableSkillsSection()
    {
        // Arrange.
        Mock<ISkillCatalog> mockSkillCatalog = new();
        _ = mockSkillCatalog.Setup(service => service.DetectSkills()).Returns(Array.Empty<SkillMessage>());

        Mock<IToolCatalog> mockToolCatalog = new();
        SystemPromptService promptService = new(mockSkillCatalog.Object, mockToolCatalog.Object);

        // Act.
        string prompt = promptService.GetSystemPrompt();

        // Assert.
        Assert.Contains("<available_skills>", prompt);
        Assert.Contains("</available_skills>", prompt);
        Assert.DoesNotContain("<skill>", prompt);
        Assert.Contains("Current date:", prompt);
        Assert.Contains("Current working directory:", prompt);

        mockSkillCatalog.Verify(service => service.DetectSkills(), Times.Once);
    }
}
