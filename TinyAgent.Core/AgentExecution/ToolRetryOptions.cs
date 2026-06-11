namespace TinyAgent.Core.AgentExecution;

public class ToolRetryOptions
{
    public const string SectionName = "ToolRetry";

    public required int RetryLimit { get; init; }
}

