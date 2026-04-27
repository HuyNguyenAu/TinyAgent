using Moq;
using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class SystemPromptServiceTests
{
    [Fact]
    public void GetSystemPrompt_WhenSkillsAreDetected_ReturnsPromptWithSkillDetails()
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

        Mock<ISkillService> mockSkillService = new();
        mockSkillService.Setup(service => service.DetectSkills()).Returns(detectedSkills);

        SystemPromptService promptService = new(mockSkillService.Object);

        // Act.
        string prompt = promptService.GetSystemPrompt();

        // Assert.
        Assert.Contains("You are a helpful assistant with access to the following skills:", prompt);
        Assert.Contains("- goodskill: A good skill for testing.", prompt);
        Assert.Contains("- minskill: A minimal skill.", prompt);
        Assert.Contains("Compatibility: net10.0", prompt);
        Assert.Contains("License: MIT", prompt);
        Assert.Contains("Metadata:", prompt);
        Assert.Contains("- author: example", prompt);
        Assert.Contains("Description:", prompt);

        mockSkillService.Verify(service => service.DetectSkills(), Times.Once);
    }

    [Fact]
    public void GetSystemPrompt_WhenNoSkillsDetected_ReturnsFallbackMessage()
    {
        // Arrange.
        Mock<ISkillService> mockSkillService = new();
        mockSkillService.Setup(service => service.DetectSkills()).Returns(Array.Empty<SkillMessage>());

        SystemPromptService promptService = new(mockSkillService.Object);

        // Act.
        string prompt = promptService.GetSystemPrompt();

        // Assert.
        Assert.Equal("No skills were detected. The assistant should continue with its normal behavior without tool-based skill assistance.", prompt);
        mockSkillService.Verify(service => service.DetectSkills(), Times.Once);
    }
}
