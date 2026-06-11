namespace TinyAgent.Core.OpenAI;

public class OpenAIOptions
{
    public const string SectionName = "OpenAI";

    public required string Model { get; init; }
    public required string ApiKey { get; init; }
    public required string Endpoint { get; init; }
}

