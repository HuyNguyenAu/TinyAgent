using System.Runtime.CompilerServices;

namespace TinyAgent.Tests;

public static class TestPathHelper
{
    public static string GetProjectRoot([CallerFilePath] string? callerPath = null)
    {
        return Path.GetDirectoryName(callerPath) ?? "";
    }
}