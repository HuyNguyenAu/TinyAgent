using AutoFixture;
using Moq;
using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class SkillServiceTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public async Task ExecuteSkillAsync_When_Command_Is_Valid_Should_Return_Output()
    {
        // Arrange.
        Mock<IProcessRunner> mockProcessRunner = new();
        mockProcessRunner.Setup(runner => runner.RunAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProcessResult(0, "Success Output", ""));

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        SkillService skillService = new(_fixture.Create<string>(), mockProcessRunner.Object);

        // Act.
        string result = await skillService.ExecuteSkillAsync(_fixture.Create<string>(), _fixture.Create<string>(), cancellationToken);

        // Assert.
        Assert.Equal("Success Output", result);
    }

    [Fact]
    public async Task ExecuteSkillAsync_When_NonZeroExitCode_Should_ThrowSkillExecutionException()
    {
        // Arrange.
        Mock<IProcessRunner> mockProcessRunner = new();
        mockProcessRunner.Setup(runner => runner.RunAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProcessResult(1, "", "Error Output"));

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        SkillService skillService = new(_fixture.Create<string>(), mockProcessRunner.Object);

        // Act & Assert.
        SkillExecutionException exception = await Assert.ThrowsAsync<SkillExecutionException>(() => skillService.ExecuteSkillAsync(_fixture.Create<string>(), _fixture.Create<string>(), cancellationToken));
        Assert.Equal($"Skill execution failed with exit code 1. Error: Error Output", exception.Message);
    }

    [Fact]
    public async Task ExecuteSkillAsync_When_OperationCanceled_Should_ThrowSkillExecutionException()
    {
        // Arrange.
        Mock<IProcessRunner> mockProcessRunner = new();
        mockProcessRunner.Setup(runner => runner.RunAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        SkillService skillService = new(_fixture.Create<string>(), mockProcessRunner.Object);

        // Act & Assert.
        SkillExecutionException exception = await Assert.ThrowsAsync<SkillExecutionException>(() => skillService.ExecuteSkillAsync(_fixture.Create<string>(), _fixture.Create<string>(), cancellationToken));
        Assert.Equal("Skill execution was canceled.", exception.Message);
    }

    [Fact]
    public async Task ExecuteSkillAsync_When_ProcessKillException_Should_ThrowSkillExecutionException()
    {
        // Arrange.
        Mock<IProcessRunner> mockProcessRunner = new();
        mockProcessRunner.Setup(runner => runner.RunAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ProcessKillException("Failed to kill process."));

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        SkillService skillService = new(_fixture.Create<string>(), mockProcessRunner.Object);

        // Act & Assert.
        SkillExecutionException exception = await Assert.ThrowsAsync<SkillExecutionException>(() => skillService.ExecuteSkillAsync(_fixture.Create<string>(), _fixture.Create<string>(), cancellationToken));
        Assert.Equal("Skill execution was canceled, but failed to kill the process.", exception.Message);
    }

    [Fact]
    public async Task ExecuteSkillAsync_When_UnexpectedException_Should_ThrowSkillExecutionException()
    {
        // Arrange.
        Mock<IProcessRunner> mockProcessRunner = new();
        mockProcessRunner.Setup(runner => runner.RunAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Unexpected error."));

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        SkillService skillService = new(_fixture.Create<string>(), mockProcessRunner.Object);

        // Act & Assert.
        SkillExecutionException exception = await Assert.ThrowsAsync<SkillExecutionException>(() => skillService.ExecuteSkillAsync(_fixture.Create<string>(), _fixture.Create<string>(), cancellationToken));
        Assert.Equal("An unexpected error occurred during skill execution.", exception.Message);
    }

    [Fact]
    public void GetSkill_When_SkillExists_Should_Return_SkillMessage()
    {
        // Arrange.
        string testDir = Path.Combine(TestPathHelper.GetProjectRoot(), "data", "skills");
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillService skillService = new(testDir, mockProcessRunner.Object);
        skillService.DetectSkills(); // Not ideal, but ensures skills are loaded for the test.

        // Act.
        SkillMessage? skill = skillService.GetSkill("goodskill");

        // Assert.
        Assert.NotNull(skill);
        Assert.Equal("goodskill", skill.Name);
        Assert.Equal(Path.Combine(testDir, "goodskill", "SKILL.md"), skill.Location);
        Assert.Equal("# Good Skill\nThis is an example of a well-formed skill file that includes all required fields (name, description) and optional fields (license, compatibility, body, metadata). It serves as a reference for how to structure skill files correctly.", skill.Body);
    }

    [Fact]
    public void GetSkill_When_SkillDoesNotExist_Should_Return_Null()
    {
        // Arrange.
        string testDir = Path.Combine(TestPathHelper.GetProjectRoot(), "data", "skills");
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillService skillService = new(testDir, mockProcessRunner.Object);

        // Act.
        SkillMessage? skill = skillService.GetSkill("nonexistentskill");

        // Assert.
        Assert.Null(skill);
    }

    [Fact]
    public void DetectSkills_When_Skills_Are_Valid_Should_Return_SkillMessages()
    {
        // Arrange.
        string testDir = Path.Combine(TestPathHelper.GetProjectRoot(), "data", "skills");

        Mock<IProcessRunner> mockProcessRunner = new();
        SkillService skillService = new(testDir, mockProcessRunner.Object);

        // Act.
        SkillMessage[] skills = skillService.DetectSkills();

        // Assert.
        Assert.Equal(2, skills.Length);

        string goodSkillLocation = Path.Combine(testDir, "goodskill", "SKILL.md");
        string minSkillLocation = Path.Combine(testDir, "minskill", "SKILL.md");

        AssertSkillMessage(
            skills[0],
            "goodskill",
            "Example of a well-formed skill file with all required and optional fields properly filled out.",
            goodSkillLocation,
            "MIT",
            new Dictionary<string, string>
            {
                ["author"] = "example-org",
                ["version"] = "1.0",
            },
            "# Good Skill\nThis is an example of a well-formed skill file that includes all required fields (name, description) and optional fields (license, compatibility, body, metadata). It serves as a reference for how to structure skill files correctly.");
        AssertSkillMessage(
            skills[1],
            "minskill",
            "Example of a minimal skill file with only the required fields.",
            minSkillLocation,
            license: null,
            metadata: null,
            body: null);
    }

    [Theory]
    [InlineData("data/skills/goodskill")]
    [InlineData("data/missing_assets")]
    [InlineData("data/missing_references")]
    [InlineData("data/missing_scripts")]
    public void ValidateDirectory_When_Directory_Is_Valid_Should_Return_True(string relativePath)
    {
        // Arrange.
        string testDir = Path.Combine(TestPathHelper.GetProjectRoot(), relativePath);
        
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillService skillService = new(testDir, mockProcessRunner.Object);

        // Act.
        bool isValid = skillService.ValidateDirectory(testDir);

        // Assert.
        Assert.True(isValid);
    }

    [Theory]
    [InlineData("data/missing_skill")]
    [InlineData("data/bad_references")]
    [InlineData("data/bad_scripts")]
    public void ValidateDirectory_When_Directory_Is_Invalid_Should_Throw(string relativePath)
    {
        // Arrange.
        string testDir = Path.Combine(TestPathHelper.GetProjectRoot(), relativePath);
        
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillService skillService = new(testDir, mockProcessRunner.Object);

        // Act & Assert.
        Assert.Throws<SkillDirectoryValidationException>(() => skillService.ValidateDirectory(testDir));
    }

    [Fact]
    public void Parse_When_Skill_File_Is_Valid_Should_Return_SkillMessage()
    {
        // Arrange.
        string skillPath = Path.Combine(TestPathHelper.GetProjectRoot(), "data", "SKILL.md");
        string skillContent = ReadSkill("data/SKILL.md");
        
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillService skillService = new(_fixture.Create<string>(), mockProcessRunner.Object);

        // Act.
        SkillMessage result = skillService.Parse(skillContent, "data", skillPath);

        // Assert.
        AssertSkillMessage(
            result,
            "data",
            "Extract PDF text, fill forms, merge files. Use when handling PDFs.",
            skillPath,
            "MIT",
            new Dictionary<string, string>
            {
                ["author"] = "example-org",
                ["version"] = "1.0",
            },
            "# PDF Processing Skill\nThis skill provides capabilities to extract text from PDF files, fill PDF forms, and merge multiple PDF files into one. It is designed to assist in handling various PDF-related tasks efficiently.");
    }

    [Fact]
    public void Parse_When_Minimal_Skill_File_Is_Provided_Should_Return_Partial_SkillMessage()
    {
        // Arrange.
        string skillPath = Path.Combine(TestPathHelper.GetProjectRoot(), "data", "MIN_SKILL.md");
        string skillContent = ReadSkill("data/MIN_SKILL.md");
        
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillService skillService = new(_fixture.Create<string>(), mockProcessRunner.Object);
        // Act.
        SkillMessage result = skillService.Parse(skillContent, "data", skillPath);

        // Assert.
        AssertSkillMessage(
            result,
            "data",
            "Extract PDF text, fill forms, merge files. Use when handling PDFs.",
            skillPath,
            license: null,
            metadata: null,
            body: null);
    }

    [Theory]
    [InlineData("data/MISSING_NAME.md")]
    [InlineData("data/MISSING_DESCRIPTION.md")]
    public void Parse_When_Required_Fields_Are_Missing_Should_Throw(string relativePath)
    {
        // Arrange.
        string skillContent = ReadSkill(relativePath);
        string skillPath = Path.Combine(TestPathHelper.GetProjectRoot(), relativePath);
        
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillService skillService = new(_fixture.Create<string>(), mockProcessRunner.Object);

        // Act & Assert.
        Assert.Throws<SkillParseException>(() => skillService.Parse(skillContent, "data", skillPath));
    }

    [Theory]
    [InlineData("data/MISSING_LICENSE.md")]
    [InlineData("data/MISSING_METADATA.md")]
    [InlineData("data/MISSING_BODY.md")]
    public void Parse_When_Optional_Fields_Are_Missing_Should_Return_Partial_SkillMessage(string relativePath)
    {
        // Arrange.
        string skillContent = ReadSkill(relativePath);
        string skillPath = Path.Combine(TestPathHelper.GetProjectRoot(), relativePath);
        
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillService skillService = new(_fixture.Create<string>(), mockProcessRunner.Object);

        // Act.
        SkillMessage result = skillService.Parse(skillContent, "data", skillPath);

        // Assert.
        Assert.Equal("data", result.Name);
        Assert.Equal("Extract PDF text, fill forms, merge files. Use when handling PDFs.", result.Description);
        Assert.Equal(skillPath, result.Location);

        if (relativePath.Contains("MISSING_LICENSE"))
        {
            Assert.Null(result.License);
            Assert.NotNull(result.Metadata);
            Assert.Equal("example-org", result.Metadata!["author"]);
            Assert.Equal("1.0", result.Metadata["version"]);
            Assert.Equal("# PDF Processing Skill\nThis skill provides capabilities to extract text from PDF files, fill PDF forms, and merge multiple PDF files into one. It is designed to assist in handling various PDF-related tasks efficiently.", result.Body);
        }
        else if (relativePath.Contains("MISSING_METADATA"))
        {
            Assert.Null(result.Metadata);
            Assert.Equal("# PDF Processing Skill\nThis skill provides capabilities to extract text from PDF files, fill PDF forms, and merge multiple PDF files into one. It is designed to assist in handling various PDF-related tasks efficiently.", result.Body);
        }
        else if (relativePath.Contains("MISSING_BODY"))
        {
            Assert.Equal("MIT", result.License);
            Assert.NotNull(result.Metadata);
            Assert.Equal("example-org", result.Metadata!["author"]);
            Assert.Equal("1.0", result.Metadata["version"]);
        }
    }

    private static string ReadSkill(string relativePath)
    {
        string skillPath = Path.Combine(TestPathHelper.GetProjectRoot(), relativePath);
        return File.ReadAllText(skillPath);
    }

    private static void AssertSkillMessage(
        SkillMessage actual,
        string name,
        string description,
        string location,
        string? license,
        Dictionary<string, string>? metadata,
        string? body)
    {
        Assert.NotNull(actual);
        Assert.Equal(name, actual.Name);
        Assert.Equal(description, actual.Description);
        Assert.Equal(location, actual.Location);
        Assert.Equal(license, actual.License);
        Assert.Equal(body, actual.Body);

        if (metadata is null)
        {
            Assert.Null(actual.Metadata);
            return;
        }

        Assert.NotNull(actual.Metadata);
        Assert.Equal(metadata.Count, actual.Metadata.Count);

        foreach (string key in metadata.Keys)
        {
            Assert.True(actual.Metadata.ContainsKey(key));
            Assert.Equal(metadata[key], actual.Metadata[key]);
        }
    }
}
