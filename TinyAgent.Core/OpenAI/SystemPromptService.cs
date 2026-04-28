namespace TinyAgent.Core.OpenAI;

public interface ISystemPromptService
{
    string GetSystemPrompt();
    SkillMessage[] GetAvailableSkills();
}

internal sealed class SystemPromptService(ISkillCatalog skillCatalog) : ISystemPromptService
{
    private readonly SkillMessage[] _skills = skillCatalog.DetectSkills();

    public string GetSystemPrompt()
    {
        string[] promptLines =
        [
            "You are an expert coding assistant operating inside pi, a coding agent harness. You help users by reading files, executing commands, editing code, and writing new files.",
            "",
            "You may have access to other custom tools depending on the project.",
            "",
            "Guidelines:",
            "- Be concise in your responses.",
            "- Show file paths clearly when working with files.",
            "",
            "The following skills provide specialized instructions for specific tasks.",
            "Use the read tool to load a skill's file when the task matches its description.",
            "When a skill file references a relative path, resolve it against the skill directory (parent of SKILL.md / dirname of the path) and use that absolute path in tool commands.",
            "",
            "<available_skills>"
        ];

        IEnumerable<string> skillEntries = _skills.SelectMany(skill => new[]
            {
                "  <skill>",
                $"    <name>{skill.Name}</name>",
                $"    <description>{skill.Description}</description>",
                $"    <location>{skill.Location}</location>",
                "  </skill>"
            });

        return string.Join(Environment.NewLine, promptLines.Concat(skillEntries).Concat([
            "</available_skills>",
            $"Current date: {DateTime.Now:yyyy-MM-dd}",
            $"Current working directory: {Directory.GetCurrentDirectory()}"
        ]));
    }

    public SkillMessage[] GetAvailableSkills()
    {
        return _skills;
    }
}
