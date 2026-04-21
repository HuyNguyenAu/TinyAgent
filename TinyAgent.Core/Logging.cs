using Microsoft.Extensions.Logging;

namespace TinyAgent.Core;

public interface ILogger
{
    void LogDebug(string message, params object?[] args);
    void LogInformation(string message, params object?[] args);
    void LogError(string message, params object?[] args);
}

internal sealed class Logger<T>(ILoggerFactory loggerFactory) : ILogger
{
    private readonly ILogger<T> logger = loggerFactory.CreateLogger<T>();

    public void LogDebug(string message, params object?[] args)
    {
        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug(message, args);
        }
    }

    public void LogInformation(string message, params object?[] args)
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(message, args);
        }
    }

    public void LogError(string message, params object?[] args)
    {
        if (logger.IsEnabled(LogLevel.Error))
        {
            logger.LogError(message, args);
        }
    }
}
