namespace TinyAgent.Core.Tools;

public interface ITool
{
    string Name { get; }
    string Description { get; }
    Task<string> ExecuteAsync(string arguments, CancellationToken cancellationToken);
}
