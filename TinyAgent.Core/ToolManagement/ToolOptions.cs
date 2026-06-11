namespace TinyAgent.Core.ToolManagement;

public class ToolOptions
{
    public const string SectionName = "Tools";

    public required string DirectoryPath { get; init; }
    public required string SearchPattern { get; init; }
    public required string CompiledDirectoryPath { get; init; }
}

