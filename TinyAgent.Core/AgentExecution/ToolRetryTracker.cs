using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace TinyAgent.Core.AgentExecution;

public interface IToolRetryTracker
{
    bool ShouldRetry(string toolName);
    void RecordFailure(string toolName);
    void Reset(string toolName);
}

internal sealed class ToolRetryTracker(IOptions<ToolRetryOptions> options) : IToolRetryTracker
{
    private readonly ConcurrentDictionary<string, int> _retryCounts = [];
    private readonly int _maxRetries = Math.Max(0, options.Value.RetryLimit);

    public bool ShouldRetry(string toolName)
    {
        _retryCounts.TryGetValue(toolName, out int count);
        
        return count < _maxRetries;
    }

    public void RecordFailure(string toolName)
    {
        _retryCounts.TryGetValue(toolName, out int count);
        _retryCounts[toolName] = count + 1;
    }

    public void Reset(string toolName)
    {
        _retryCounts.TryRemove(toolName, out _);
    }
}

