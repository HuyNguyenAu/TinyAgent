namespace TinyAgent.Core.Tools;

public interface IToolCatalog
{
    ITool? GetTool(string name);
    ITool[] GetTools();
}

public class ToolCatalog(IEnumerable<ITool> tools) : IToolCatalog
{
    private readonly Dictionary<string, ITool> _tools = tools.ToDictionary(tool => tool.Name);

    public ITool? GetTool(string name) => _tools.GetValueOrDefault(name);

    public ITool[] GetTools() => [.. _tools.Values];
}
