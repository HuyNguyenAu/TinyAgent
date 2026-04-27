namespace TinyAgent.Core.Skills;

public class SkillDirectoryValidationException(string message, Exception? innerException = null) : Exception(message, innerException);

internal interface ISkillValidator { bool ValidateDirectory(string skillPath); }

internal sealed class SkillValidator : ISkillValidator
{
    public bool ValidateDirectory(string skillPath)
    {
        string[] entries = [.. Directory.EnumerateFileSystemEntries(skillPath)];
        if (entries.Length is 0 or > 4)
        {
            throw new SkillDirectoryValidationException("Skill directory must contain between 1 and 4 entries (SKILL.md and up to three subdirectories: scripts, references, assets).");
        }

        if (entries.Count(entry => Path.GetFileName(entry) == "SKILL.md") != 1)
        {
            throw new SkillDirectoryValidationException("Skill directory must contain exactly one SKILL.md file at the root.");
        }

        foreach (string entry in entries)
        {
            if (Directory.Exists(entry))
            {
                ValidateSubdirectory(entry);
            }
            else if (Path.GetFileName(entry) != "SKILL.md")
            {
                throw new SkillDirectoryValidationException($"The root of the skill directory must only contain the SKILL.md file. Invalid entry: {entry}");
            }
        }

        return true;
    }

    private static void ValidateSubdirectory(string skillPath)
    {
        string name = Path.GetFileName(skillPath);

        switch (name)
        {
            case "scripts" when HasDirectories(skillPath) || !OnlyContainsFiles(skillPath, ".md", true):
                throw new SkillDirectoryValidationException($"The 'scripts' folder must only contain files without a .md extension. Invalid entry: {skillPath}");
            case "references" when HasDirectories(skillPath) || !OnlyContainsFiles(skillPath, ".md", false):
                throw new SkillDirectoryValidationException($"The 'references' folder must only contain .md files. Invalid entry: {skillPath}");
            case "assets" when HasDirectories(skillPath):
                throw new SkillDirectoryValidationException($"The 'assets' folder must not contain subdirectories. Invalid entry: {skillPath}");
            case "scripts":
            case "references":
            case "assets":
                return;
            default:
                throw new SkillDirectoryValidationException($"Invalid directory in skill directory: {skillPath}");
        }
    }

    private static bool HasDirectories(string skillPath)
    {
        return Directory.GetDirectories(skillPath).Length > 0;
    }

    private static bool OnlyContainsFiles(string skillPath, string extension, bool mustNotContainExtension)
    {
        return !Directory.EnumerateDirectories(skillPath).Any()
               && Directory.EnumerateFiles(skillPath).All(file => Path.GetExtension(file).Equals(extension, StringComparison.OrdinalIgnoreCase) != mustNotContainExtension);
    }
}
