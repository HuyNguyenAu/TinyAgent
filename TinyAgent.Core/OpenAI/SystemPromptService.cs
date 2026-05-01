using System.Text;
using TinyAgent.Core.Tools;

namespace TinyAgent.Core.OpenAI;

public interface ISystemPromptService
{
    string GetSystemPrompt();
}

internal sealed class SystemPromptService(ISkillCatalog skillCatalog, IToolCatalog toolCatalog) : ISystemPromptService
{
    private readonly SkillMessage[] _skills = skillCatalog.DetectSkills();

    public string GetSystemPrompt()
    {
        StringBuilder promptBuilder = new();

        promptBuilder.AppendLine("You are an expert coding assistant operating inside pi, a coding agent harness. You help users by reading files, executing commands, editing code, and writing new files.");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("Available tools:");

        foreach (ITool tool in toolCatalog.GetTools())
        {
            promptBuilder.AppendLine($"- {tool.Name}: {tool.Description}");
        }

        promptBuilder.AppendLine();
        promptBuilder.AppendLine("In addition to the tools above, you may have access to other custom tools depending on the project.");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("Guidelines:");
        promptBuilder.AppendLine("- Use bash for file operations like ls, rg, find");
        promptBuilder.AppendLine("- Use read to examine files instead of cat or sed.");
        promptBuilder.AppendLine("- Use edit for precise changes (edits[].oldText must match exactly).");
        promptBuilder.AppendLine("- When changing multiple separate locations in one file, use one edit call with multiple entries in edits[] instead of multiple edit calls.");
        promptBuilder.AppendLine("- Each edits[].oldText is matched against the original file, not after earlier edits are applied. Do not emit overlapping or nested edits. Merge nearby changes into one edit.");
        promptBuilder.AppendLine("- Keep edits[].oldText as small as possible while still being unique in the file. Do not pad with large unchanged regions.");
        promptBuilder.AppendLine("- Use write only for new files or complete rewrites.");
        promptBuilder.AppendLine("- Be concise in your responses.");
        promptBuilder.AppendLine("- Show file paths clearly when working with files.");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("The following skills provide specialized instructions for specific tasks.");
        promptBuilder.AppendLine("Use the read tool to load a skill's file when the task matches its description.");
        promptBuilder.AppendLine("When a skill file references a relative path, resolve it against the skill directory (parent of SKILL.md / dirname of the path) and use that absolute path in tool commands.");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("<available_skills>");
        
        foreach (SkillMessage skill in _skills)
        {
            promptBuilder.AppendLine("  <skill>");
            promptBuilder.AppendLine($"    <name>{skill.Name}</name>");
            promptBuilder.AppendLine($"    <description>{skill.Description}</description>");
            promptBuilder.AppendLine($"    <location>{skill.Location}</location>");
            promptBuilder.AppendLine("  </skill>");
        }

        promptBuilder.AppendLine("</available_skills>");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine($"Current date: {DateTime.Now:yyyy-MM-dd}");
        promptBuilder.AppendLine($"Current working directory: {Directory.GetCurrentDirectory()}");
        
        return promptBuilder.ToString();
    }
}
