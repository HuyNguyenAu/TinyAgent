using Microsoft.Extensions.Options;
using System.Collections.Concurrent;

namespace TinyAgent.Core.ToolManagement.Tools;

public interface IToolCatalog
{
    ITool? GetTool(string name);
    IEnumerable<ITool> GetTools();
    Task DiscoverToolsAsync(CancellationToken cancellationToken);
}

internal sealed class ToolCatalog(IToolLoader toolLoader, IOptions<ToolOptions> toolOptions) : IToolCatalog
{
    private ConcurrentDictionary<string, ITool> _tools = [];

    public ITool? GetTool(string name)
    {
        return _tools.GetValueOrDefault(name);
    }

    public IEnumerable<ITool> GetTools()
    {
        return _tools.Values;
    }

    public async Task DiscoverToolsAsync(CancellationToken cancellationToken)
    {
        IEnumerable<ITool> tools = await toolLoader.LoadToolsFromDirectoryAsync(toolOptions.Value.DirectoryPath, toolOptions.Value.SearchPattern, toolOptions.Value.CompiledDirectoryPath, cancellationToken);
        _tools = new ConcurrentDictionary<string, ITool>(tools.ToDictionary(tool => tool.Name));
    }
}

