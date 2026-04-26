using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class ReadFileScriptTests
{
    [Fact]
    public async Task ReadFileScript_When_Valid_Args_Should_Print_Requested_Lines()
    {
        // Arrange.
        string arguments = $"dotnet \"{GetScriptPath()}\" --path \"{GetTestFilePath()}\" --offset 1 --limit 2";
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        ProcessRunner runner = new();

        // Act.
        ProcessResult result = await runner.RunAsync("dotnet", arguments, cancellationToken);

        // Assert.
        Assert.Equal(0, result.ExitCode);
        Assert.True(string.IsNullOrWhiteSpace(result.Error));

        string[] outputLines = result.Output
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(["line2", "line3"], outputLines);
    }

    [Fact]
    public async Task ReadFileScript_When_Non_Existent_File_Should_Print_Error()
    {
        // Arrange.
        string arguments = $"dotnet \"{GetScriptPath()}\" --path \"EXAMPLE.txt\" --offset 0 --limit 1";
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        ProcessRunner runner = new();

        // Act.
        ProcessResult result = await runner.RunAsync("dotnet", arguments, cancellationToken);

        // Assert.
        Assert.NotEqual(0, result.ExitCode);
        Assert.StartsWith("The file specified by --path does not exist:", result.Error.Trim());
    }

    [Fact]
    public async Task ReadFileScript_When_Negative_Offset_Should_Print_Error()
    {
        // Arrange.
        string arguments = $"dotnet \"{GetScriptPath()}\" --path \"{GetTestFilePath()}\" --offset -1 --limit 1";
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        ProcessRunner runner = new();

        // Act.
        ProcessResult result = await runner.RunAsync("dotnet", arguments, cancellationToken);

        // Assert.
        Assert.NotEqual(0, result.ExitCode);
        Assert.Equal("The --offset value must be 0 or greater.", result.Error.Trim());
    }

    [Fact]
    public async Task ReadFileScript_When_Zero_Limit_Should_Print_Error()
    {
        // Arrange.
        string arguments = $"dotnet \"{GetScriptPath()}\" --path \"{GetTestFilePath()}\" --offset 0 --limit 0";
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        ProcessRunner runner = new();

        // Act.
        ProcessResult result = await runner.RunAsync("dotnet", arguments, cancellationToken);

        // Assert.
        Assert.NotEqual(0, result.ExitCode);
        Assert.Equal("The --limit value must be 1 or greater.", result.Error.Trim());
    }

    private static string GetRepositoryRoot()
    {
        DirectoryInfo directory = new(AppContext.BaseDirectory);

        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "TinyAgent.slnx")))
        {
            directory = directory.Parent!;
        }

        if (directory is null)
        {
            throw new InvalidOperationException("Unable to locate the repository root from the test execution directory.");
        }

        return directory.FullName;
    }

    private static string GetTestFilePath()
    {
        string repositoryRoot = GetRepositoryRoot();
        return Path.Combine(repositoryRoot, "TinyAgent.Tests", "data", "READ_FILE.txt");
    }

    private static string GetScriptPath()
    {
        string repositoryRoot = GetRepositoryRoot();
        return Path.Combine(repositoryRoot, "TinyAgent.Skills", "read-file", "scripts", "read-file.cs");
    }
}
