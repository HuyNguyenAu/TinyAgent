using System.Runtime.CompilerServices;

namespace TinyAgent.Tests;

public class TestHelpers
{
    public static string GetSourceDirectory([CallerFilePath] string sourceFilePath = "")
    {
        string? directory = Path.GetDirectoryName(sourceFilePath);

        if (directory is null)
        {
            Assert.Fail("Could not determine source directory");
        }

        return directory;
    }
}
