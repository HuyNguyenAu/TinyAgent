using System.Text.Json;
using Moq;
using Xunit;
using TinyAgent.Core.Tools;

namespace TinyAgent.Tests;

public class LoadSkillToolTests
{
    [Fact]
    public async Task ExecuteAsync_When_Skill_Exists_Should_ReturnBody()
    {
        const string skillName = "read-file";
        SkillMessage skill = new(skillName, "Read a file skill.", "skills/read-file/SKILL.md", null, null, null, "skill body");

        Mock<ISkillCatalog> skillCatalogMock = new();
        _ = skillCatalogMock.Setup(catalog => catalog.GetSkill(skillName)).Returns(skill);

        LoadSkillTool tool = new(skillCatalogMock.Object);
        string arguments = JsonSerializer.Serialize(new { name = skillName });

        string result = await tool.ExecuteAsync(arguments, CancellationToken.None);

        Assert.Equal("skill body", result);
    }

    [Fact]
    public async Task ExecuteAsync_When_Skill_Not_Found_Should_ReturnNotFoundMessage()
    {
        const string skillName = "missing-skill";

        Mock<ISkillCatalog> skillCatalogMock = new();
        _ = skillCatalogMock.Setup(catalog => catalog.GetSkill(skillName)).Returns((SkillMessage?)null);

        LoadSkillTool tool = new(skillCatalogMock.Object);
        string arguments = JsonSerializer.Serialize(new { name = skillName });

        string result = await tool.ExecuteAsync(arguments, CancellationToken.None);

        Assert.Equal($"Skill '{skillName}' not found.", result);
    }
}
