using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace TinyAgent.Core.SessionManagement;

public enum SessionEntryRole { System, Assistant, User, Developer, ToolCall, ToolResult, ToolError }

public sealed record SessionEntry(
    SessionEntryRole Role,
    string Content,
    string? ToolId = null,
    string? ToolName = null,
    string? ToolArguments = null);

public interface ISessionStore : IConsumer
{
    SessionEntry[] GetEntries();
}

internal sealed class SessionStore : ISessionStore, IDisposable
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IOptions<SessionOptions> _options;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ConcurrentQueue<SessionEntry> _entries = [];
    private StreamWriter? _writer;

    public SessionStore(
        IOptions<SessionOptions> options,
        IDateTimeProvider dateTimeProvider)
    {
        _options = options;
        _dateTimeProvider = dateTimeProvider;

        if (!Directory.Exists(options.Value.Directory))
        {
            Directory.CreateDirectory(options.Value.Directory);
        }

        string timestamp = dateTimeProvider.GetTimestamp();
        string logPath = Path.Combine(options.Value.Directory, $"session-{timestamp}.jsonl");

        _writer = new StreamWriter(logPath, append: true) { AutoFlush = true };
    }

    public SessionEntry[] GetEntries()
    {
        return [.. _entries];
    }

    public void OnMessage(IMessage message)
    {
        switch (message)
        {
            case PromptRequested promptRequested:
                AddEntry(SessionEntryRole.User, promptRequested.Content);
                break;
            case GenerationCompleted generationCompleted:
                AddEntry(SessionEntryRole.Assistant, generationCompleted.Content);
                break;
            case ToolExecutionRequested toolExecutionRequested:
                AddEntry(SessionEntryRole.ToolCall, toolExecutionRequested.Content, toolExecutionRequested.ToolId, toolExecutionRequested.ToolName, toolExecutionRequested.Arguments);
                break;
            case ToolExecutionCompleted result:
                AddEntry(SessionEntryRole.ToolResult, result.Result, result.ToolId);
                break;
            case ToolExecutionFailed error:
                AddEntry(SessionEntryRole.ToolError, error.Reason, error.ToolId);
                break;
            case RetryRequested retry:
                AddEntry(SessionEntryRole.ToolError, retry.Reason, retry.ToolId);
                break;
            case AbortRequested abort:
                AddEntry(SessionEntryRole.ToolError, abort.Reason);
                break;
            case ErrorOccurred error:
                AddEntry(SessionEntryRole.ToolError, error.Reason);
                break;
            case SessionClearRequested:
                Clear();
                break;
        }
    }

    private void Clear()
    {
        _entries.Clear();
        _writer?.Dispose();

        string timestamp = _dateTimeProvider.GetTimestamp();
        string logPath = Path.Combine(_options.Value.Directory, $"session-{timestamp}.jsonl");
        _writer = new StreamWriter(logPath, append: true) { AutoFlush = true };
    }

    private void AddEntry(SessionEntryRole role, string content, string? toolId = null, string? toolName = null, string? toolArguments = null)
    {
        SessionEntry entry = new(role, content, toolId, toolName, toolArguments);
        _entries.Enqueue(entry);

        if (_writer is not null)
        {
            string json = JsonSerializer.Serialize(entry, _jsonOptions);
            _writer.WriteLine(json);
        }
    }

    public void Dispose()
    {
        _writer?.Dispose();
    }
}

