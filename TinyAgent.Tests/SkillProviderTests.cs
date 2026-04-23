using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class SkillProviderTests
{
    [Theory]
    [InlineData("data/good_skill", true)]
    [InlineData("data/missing_assets", true)]
    [InlineData("data/missing_references", true)]
    [InlineData("data/missing_scripts", true)]
    [InlineData("data/missing_skill", false)]
    [InlineData("data/bad_references", false)]
    [InlineData("data/bad_scripts", false)]
    public void ValidateDirectory_ValidDirectory(string relativePath, bool valid)
    {
        // Arrange.
        string testDir = Path.Combine(TestPathHelper.GetProjectRoot(), relativePath);
        SkillProvider skillProvider = new();

        if (valid)
        {
            // Act.
            bool result = skillProvider.ValidateDirectory(testDir);

            // Assert.
            Assert.Equal(valid, result);
        }
        else
        {
            // Act & Assert.
            Assert.Throws<SkillDirectoryValidationException>(() => skillProvider.ValidateDirectory(testDir));
        }
    }

    [Fact]
    public async Task ParseAsync_SKILL_Should_Return_SkillMessage()
    {
        // Arrange.
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string skillPath = Path.Combine(TestPathHelper.GetProjectRoot(), "data", "SKILL.md");
        string skillContent = await File.ReadAllTextAsync(skillPath, cancellationToken);
        SkillProvider skillProvider = new();

        // Act.
        SkillMessage result = skillProvider.Parse(skillContent);

        // Assert.
        Assert.NotNull(result);
        Assert.IsType<SkillMessage>(result);

        Assert.Equal("pdf-processing", result.Name);
        Assert.Equal("Extract PDF text, fill forms, merge files. Use when handling PDFs.", result.Description);
        Assert.Equal("MIT", result.License);

        Assert.NotNull(result.Metadata);
        Assert.True(result.Metadata.ContainsKey("author"));
        Assert.Equal("example-org", result.Metadata["author"]);
        Assert.True(result.Metadata.ContainsKey("version"));
        Assert.Equal("1.0", result.Metadata["version"]);

        Assert.Equal("# PDF Processing Skill\nThis skill provides capabilities to extract text from PDF files, fill PDF forms, and merge multiple PDF files into one. It is designed to assist in handling various PDF-related tasks efficiently.", result.Body);
    }

    [Fact]
    public async Task ParseAsync_MIN_SKILL_Should_Return_SkillMessage()
    {
        // Arrange.
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string skillPath = Path.Combine(TestPathHelper.GetProjectRoot(), "data", "MIN_SKILL.md");
        string skillContent = await File.ReadAllTextAsync(skillPath, cancellationToken);
        SkillProvider skillProvider = new();

        // Act.
        SkillMessage result = skillProvider.Parse(skillContent);

        // Assert.
        Assert.NotNull(result);
        Assert.IsType<SkillMessage>(result);

        Assert.Equal("pdf-processing", result.Name);
        Assert.Equal("Extract PDF text, fill forms, merge files. Use when handling PDFs.", result.Description);
        Assert.Null(result.License);
        Assert.Null(result.Metadata);
        Assert.Null(result.Body);
    }

    [Fact]
    public async Task ParseAsync_BAD_SKILL_Should_Throw_SkillParseException()
    {
        // Arrange.
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string skillPath = Path.Combine(TestPathHelper.GetProjectRoot(), "data", "BAD_SKILL.md");
        string skillContent = await File.ReadAllTextAsync(skillPath, cancellationToken);
        SkillProvider skillProvider = new();

        // Act & Assert.
        Assert.Throws<SkillParseException>(() => skillProvider.Parse(skillContent));
    }
}
