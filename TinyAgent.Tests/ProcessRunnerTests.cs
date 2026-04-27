using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class ProcessRunnerTests
{
    [Fact]
    public async Task RunAsync_When_Process_CompletesSuccessfully_Should_ReturnOutput()
    {
        // Arrange.
        ProcessRunner runner = new();
        (string fileName, string arguments) = GetSuccessCommand();

        // Act.
        ProcessResult result = await runner.RunAsync(fileName, arguments, CancellationToken.None);

        // Assert.
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Hello", result.Output.Trim());
        Assert.True(string.IsNullOrWhiteSpace(result.Error));
    }

    [Fact]
    public async Task RunAsync_When_Process_WritesToStandardError_Should_ReturnErrorAndExitCode()
    {
        // Arrange.
        ProcessRunner runner = new();
        (string fileName, string arguments) = GetErrorCommand();

        // Act.
        ProcessResult result = await runner.RunAsync(fileName, arguments, CancellationToken.None);

        // Assert.
        Assert.Equal(1, result.ExitCode);
        Assert.True(string.IsNullOrWhiteSpace(result.Output));
        Assert.Contains("Error", result.Error.Trim());
    }

    [Fact]
    public async Task RunAsync_When_Canceled_KillsProcess_Should_ThrowTaskCanceledException()
    {
        // Arrange.
        ProcessRunner runner = new();
        (string fileName, string arguments) = GetDelayCommand();
        using CancellationTokenSource cancellationTokenSource = new();
        cancellationTokenSource.CancelAfter(TimeSpan.FromMilliseconds(500));

        // Act & Assert.
        _ = await Assert.ThrowsAsync<TaskCanceledException>(() => runner.RunAsync(fileName, arguments, cancellationTokenSource.Token));
    }

    private static (string fileName, string arguments) GetSuccessCommand()
    {
        if (OperatingSystem.IsWindows())
        {
            return ("cmd.exe", "/c echo Hello");
        }

        return ("bash", "-c \"printf Hello\"");
    }

    private static (string fileName, string arguments) GetErrorCommand()
    {
        if (OperatingSystem.IsWindows())
        {
            return ("cmd.exe", "/c echo Error 1>&2 & exit 1");
        }

        return ("bash", "-c \"echo Error 1>&2; exit 1\"");
    }

    private static (string fileName, string arguments) GetDelayCommand()
    {
        if (OperatingSystem.IsWindows())
        {
            return ("cmd.exe", "/c ping 127.0.0.1 -n 10 > nul");
        }

        return ("bash", "-c \"sleep 10\"");
    }
}
