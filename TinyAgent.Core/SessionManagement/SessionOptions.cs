namespace TinyAgent.Core.SessionManagement;

public class SessionOptions
{
    public const string SectionName = "Session";

    public required string Directory { get; init; }
}

