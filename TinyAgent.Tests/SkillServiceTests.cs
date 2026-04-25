using AutoFixture;
using Moq;
using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class SkillServiceTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public async Task ExecuteSkillAsync_ValidCommand_Should_ReturnOutput()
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
    public async Task ExecuteSkillAsync_NonZeroExitCode_Should_ThrowSkillExecutionException()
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
    public async Task ExecuteSkillAsync_OperationCanceled_Should_ThrowSkillExecutionException()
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
    public async Task ExecuteSkillAsync_ProcessKillException_Should_ThrowSkillExecutionException()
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
    public async Task ExecuteSkillAsync_UnexpectedException_Should_ThrowSkillExecutionException()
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
    public void DetectSkills_GoodSkills_Should_ReturnSkillMessages()
    {
        // Arrange.
        string testDir = Path.Combine(TestPathHelper.GetProjectRoot(), "data", "skills");

        Mock<IProcessRunner> mockProcessRunner = new();
        SkillService skillService = new(testDir, mockProcessRunner.Object);

        // Act.
        SkillMessage[] skills = skillService.DetectSkills();

        // Assert.
        Assert.Equal(2, skills.Length);
        AssertSkillMessage(
            skills[0],
            "goodskill",
            "Example of a well-formed skill file with all required and optional fields properly filled out.",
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
            license: null,
            metadata: null,
            body: null);
    }

    [Theory]
    [InlineData("data/skills/good_skill")]
    [InlineData("data/missing_assets")]
    [InlineData("data/missing_references")]
    [InlineData("data/missing_scripts")]
    public void ValidateDirectory_ValidSkillDirectory_Should_ReturnTrue(string relativePath)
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
    public void ValidateDirectory_InvalidSkillDirectory_Should_Throw(string relativePath)
    {
        // Arrange.
        string testDir = Path.Combine(TestPathHelper.GetProjectRoot(), relativePath);
        
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillService skillService = new(testDir, mockProcessRunner.Object);

        // Act & Assert.
        Assert.Throws<SkillDirectoryValidationException>(() => skillService.ValidateDirectory(testDir));
    }

    [Fact]
    public void Parse_SKILL_Should_Return_SkillMessage()
    {
        // Arrange.
        string skillContent = ReadSkill("data/SKILL.md");
        
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillService skillService = new(_fixture.Create<string>(), mockProcessRunner.Object);

        // Act.
        SkillMessage result = skillService.Parse(skillContent);

        // Assert.
        AssertSkillMessage(
            result,
            "pdf-processing",
            "Extract PDF text, fill forms, merge files. Use when handling PDFs.",
            "MIT",
            new Dictionary<string, string>
            {
                ["author"] = "example-org",
                ["version"] = "1.0",
            },
            "# PDF Processing Skill\nThis skill provides capabilities to extract text from PDF files, fill PDF forms, and merge multiple PDF files into one. It is designed to assist in handling various PDF-related tasks efficiently.");
    }

    [Fact]
    public void Parse_MIN_SKILL_Should_Return_Partial_SkillMessage()
    {
        // Arrange.
        string skillContent = ReadSkill("data/MIN_SKILL.md");
        
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillService skillService = new(_fixture.Create<string>(), mockProcessRunner.Object);
        // Act.
        SkillMessage result = skillService.Parse(skillContent);

        // Assert.
        AssertSkillMessage(
            result,
            "pdf-processing",
            "Extract PDF text, fill forms, merge files. Use when handling PDFs.",
            license: null,
            metadata: null,
            body: null);
    }

    [Theory]
    [InlineData("data/MISSING_NAME.md")]
    [InlineData("data/MISSING_DESCRIPTION.md")]
    public void Parse_MissingRequiredFields_Should_Throw(string relativePath)
    {
        // Arrange.
        string skillContent = ReadSkill(relativePath);
        
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillService skillService = new(_fixture.Create<string>(), mockProcessRunner.Object);

        // Act & Assert.
        Assert.Throws<SkillParseException>(() => skillService.Parse(skillContent));
    }

    [Theory]
    [InlineData("data/MISSING_LICENSE.md")]
    [InlineData("data/MISSING_METADATA.md")]
    [InlineData("data/MISSING_BODY.md")]
    public void Parse_MissingOptionalFields_Should_Return_Partial_SkillMessage(string relativePath)
    {
        // Arrange.
        string skillContent = ReadSkill(relativePath);
        
        Mock<IProcessRunner> mockProcessRunner = new();
        SkillService skillService = new(_fixture.Create<string>(), mockProcessRunner.Object);

        // Act.
        SkillMessage result = skillService.Parse(skillContent);

        // Assert.
        Assert.Equal("pdf-processing", result.Name);
        Assert.Equal("Extract PDF text, fill forms, merge files. Use when handling PDFs.", result.Description);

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
        string? license,
        Dictionary<string, string>? metadata,
        string? body)
    {
        Assert.NotNull(actual);
        Assert.Equal(name, actual.Name);
        Assert.Equal(description, actual.Description);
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
