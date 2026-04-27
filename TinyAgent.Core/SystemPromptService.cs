using System.Text;

namespace TinyAgent.Core;

public interface ISystemPromptService
{
    string GetSystemPrompt();
}

internal sealed class SystemPromptService(ISkillService skillService) : ISystemPromptService
{
    public string GetSystemPrompt()
    {
        SkillMessage[] skills = skillService.DetectSkills();
        StringBuilder promptBuilder = new();

        promptBuilder.AppendLine("You are an expert coding assistant operating inside pi, a coding agent harness. You help users by reading files, executing commands, editing code, and writing new files.");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("You may have access to other custom tools depending on the project.");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("Guidelines:");
        promptBuilder.AppendLine("- Be concise in your responses.");
        promptBuilder.AppendLine("- Show file paths clearly when working with files.");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("The following skills provide specialized instructions for specific tasks.");
        promptBuilder.AppendLine("Use the read tool to load a skill's file when the task matches its description.");
        promptBuilder.AppendLine("When a skill file references a relative path, resolve it against the skill directory (parent of SKILL.md / dirname of the path) and use that absolute path in tool commands.");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("<available_skills>");

        foreach (SkillMessage skill in skills)
        {
            promptBuilder.AppendLine("  <skill>");
            promptBuilder.AppendLine($"    <name>{skill.Name}</name>");
            promptBuilder.AppendLine($"    <description>{skill.Description}</description>");
            promptBuilder.AppendLine($"    <location>{skill.Location}</location>");
            promptBuilder.AppendLine("  </skill>");
        }

        promptBuilder.AppendLine("</available_skills>");
        promptBuilder.AppendLine($"Current date: {DateTime.Now:yyyy-MM-dd}");
        promptBuilder.AppendLine($"Current working directory: {Directory.GetCurrentDirectory()}");

        return promptBuilder.ToString();
    }
}
