namespace TinyAgent.Core.Tools;

internal sealed class LoadSkillTool(ISkillCatalog skillCatalog) : ITool
{
    private readonly ISkillCatalog _skillCatalog = skillCatalog;

    public string Name => "load_skill";

    public string Description => "Loads a registered skill by name and returns its body. Parameters: name (string).";

    public async Task<string> ExecuteAsync(string arguments, CancellationToken cancellationToken)
    {
        if (!ToolHelpers.TryDeserializeArguments(arguments,
                "Error: Invalid JSON arguments. Expected: { \"name\": \"...\" }",
                out LoadSkillArguments? args,
                out string? errorMessage))
        {
            return errorMessage ?? "Error: Failed to parse arguments.";
        }

        if (string.IsNullOrEmpty(args?.Name))
        {
            return "Error: Missing required argument 'name'.";
        }

        SkillMessage? skill = _skillCatalog.GetSkill(args.Name);
        return skill is null ? $"Skill '{args.Name}' not found." : skill.Body ?? string.Empty;
    }

    private sealed record LoadSkillArguments(string Name);
}
