using System.Text.RegularExpressions;
using YamlDotNet.Serialization;

namespace TinyAgent.Core;

#region Messages

public record SkillMessage(
    string Name,
    string Description,
    string Location,
    string? License,
    string? Compatibility,
    Dictionary<string, string>? Metadata,
    string? Body
) : IMessage
{
    public SkillMessage() : this(default!, default!, default!, null, null, null, null) { }
}

#endregion

#region Exceptions

public class SkillDirectoryValidationException(string message, Exception? innerException = null) : Exception(message, innerException);
public class SkillParseException(string message, Exception? innerException = null) : Exception(message, innerException);
public class SkillLoadException(string message, Exception? innerException = null) : Exception(message, innerException);
public class SkillExecutionException(string message, Exception? innerException = null) : Exception(message, innerException);

#endregion

public interface ISkillService
{
    Task<string> ExecuteSkillAsync(string name, string arguments, CancellationToken cancellationToken);
    SkillMessage[] DetectSkills();
    SkillMessage? GetSkill(string name);
    bool ValidateDirectory(string skillPath);
    SkillMessage Parse(string content, string parentFolderName, string skillFilePath);
}

internal sealed partial class SkillService(string skillsPath, IProcessRunner processRunner) : ISkillService
{
    private List<SkillMessage> _skills = [];

    public async Task<string> ExecuteSkillAsync(string name, string arguments, CancellationToken cancellationToken)
    {
        ProcessResult result;

        try
        {
            result = await processRunner.RunAsync(name, arguments, cancellationToken);
        }
        catch (OperationCanceledException e)
        {
            throw new SkillExecutionException("Skill execution was canceled.", e);
        }
        catch (ProcessKillException e)
        {
            throw new SkillExecutionException("Skill execution was canceled, but failed to kill the process.", e);
        }
        catch (Exception e)
        {
            throw new SkillExecutionException("An unexpected error occurred during skill execution.", e);
        }

        if (result.ExitCode != 0)
        {
            throw new SkillExecutionException($"Skill execution failed with exit code {result.ExitCode}. Error: {result.Error}");
        }

        return result.Output;
    }

    public SkillMessage? GetSkill(string name)
    {
        return _skills.FirstOrDefault(skill => skill.Name == name);
    }

    public SkillMessage[] DetectSkills()
    {
        string[] directories = Directory.GetDirectories(skillsPath);

        _skills.Clear();

        foreach (string directory in directories)
        {
            try
            {
                if (ValidateDirectory(directory))
                {
                    _skills.Add(LoadSkill(directory));
                }
            }
            catch (Exception e)
            {
                throw new SkillLoadException($"Failed to load skill from directory '{directory}'.", e);
            }
        }

        return [.. _skills];
    }

    private SkillMessage LoadSkill(string directory)
    {
        string skillMdPath = Path.Combine(directory, "SKILL.md");
        string skillContent = File.ReadAllText(skillMdPath);
        DirectoryInfo directoryInfo = new(directory);
        return Parse(skillContent, directoryInfo.Name, skillMdPath);
    }

    public bool ValidateDirectory(string skillPath)
    {
        string[] entries = [.. Directory.EnumerateFileSystemEntries(skillPath)];

        ValidateSkillDirectoryEntryCount(entries);
        ValidateSkillDirectoryHasRootSkill(entries);

        foreach (string entry in entries)
        {
            if (Directory.Exists(entry))
            {
                ValidateSubdirectory(entry);
            }
            else
            {
                ValidateRootFile(entry);
            }
        }

        return true;
    }

    private static void ValidateSkillDirectoryEntryCount(string[] entries)
    {
        if (entries.Length <= 0 || entries.Length > 4)
        {
            throw new SkillDirectoryValidationException("Skill directory must contain between 1 and 4 entries (SKILL.md and up to three subdirectories: scripts, references, assets).");
        }
    }

    private static void ValidateSkillDirectoryHasRootSkill(string[] entries)
    {
        bool hasSkillMd = entries.Count(entry => Path.GetFileName(entry) == "SKILL.md") == 1;

        if (!hasSkillMd)
        {
            throw new SkillDirectoryValidationException("Skill directory must contain exactly one SKILL.md file at the root.");
        }
    }

    public SkillMessage Parse(string content, string parentFolderName, string skillFilePath)
    {
        (string frontmatter, string? body) = ExtractSkillFileSections(content);

        IDeserializer deserializer = new DeserializerBuilder().WithCaseInsensitivePropertyMatching().Build();
        SkillMessage skillMessage = deserializer.Deserialize<SkillMessage>(frontmatter);

        ValidateSkillMessage(skillMessage, parentFolderName);

        return skillMessage with { Body = body, Location = skillFilePath };
    }

    private static (string Frontmatter, string? Body) ExtractSkillFileSections(string content)
    {
        Match skillMatch = SkillRegex().Match(content);

        if (!skillMatch.Success)
        {
            throw new SkillParseException("Skill file must contain valid Frontmatter.");
        }

        string frontmatter = skillMatch.Groups[1].Value.ReplaceLineEndings("\n").Trim();
        string? body = skillMatch.Groups[2].Value.ReplaceLineEndings("\n").Trim();

        return (frontmatter, string.IsNullOrEmpty(body) ? null : body);
    }

    private static void ValidateSkillMessage(SkillMessage skillMessage, string parentFolderName)
    {
        ValidateSkillName(skillMessage.Name);
        ValidateSkillParentFolder(skillMessage.Name, parentFolderName);
        ValidateSkillDescription(skillMessage.Description);
        ValidateSkillCompatibility(skillMessage.Compatibility);
    }

    private static void ValidateSkillName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || !SkillNameValidationRegex().IsMatch(name))
        {
            throw new SkillParseException($"Invalid skill name '{name}'. Skill names must be 1-64 characters long, lowercase alphanumeric or hyphens, cannot start or end with a hyphen, and cannot contain consecutive hyphens.");
        }
    }

    private static void ValidateSkillParentFolder(string? name, string parentFolderName)
    {
        if (name != parentFolderName)
        {
            throw new SkillParseException($"Skill name '{name}' does not match the name of its parent folder '{parentFolderName}'.");
        }
    }

    private static void ValidateSkillDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description) || description.Length > 1024)
        {
            throw new SkillParseException("Skill description cannot be empty or exceed 1024 characters.");
        }
    }

    private static void ValidateSkillCompatibility(string? compatibility)
    {
        if (!string.IsNullOrWhiteSpace(compatibility) && compatibility.Length > 500)
        {
            throw new SkillParseException("Skill compatibility cannot exceed 500 characters.");
        }
    }

    // Regex breakdown:
    // ^                : Start of string
    // (?!-)            : Cannot start with a hyphen
    // (?!.*--)         : Cannot contain consecutive hyphens
    // [a-z0-9-]{1,64}  : Lowercase alphanumeric or hyphens, 1-64 chars total
    // (?<!-)           : Cannot end with a hyphen
    // $                : End of string
    [GeneratedRegex(@"^(?!-)(?!.*--)[a-z0-9-]{1,64}(?<!-)$", RegexOptions.Compiled)]
    private static partial Regex SkillNameValidationRegex();
    // Regex breakdown:
    // ^            : Anchor to the start of the string.
    // ---          : Matches the literal opening dashes of the frontmatter.
    // \s*          : Matches any whitespace/newlines following the opening dashes.
    // ([\s\S]*?)   : Capture Group 1 (Frontmatter): Matches any character (including newlines) non-greedily until the closing dashes.
    // \s*---\s*    : Matches the closing dashes and any surrounding whitespace.
    // ([\s\S]*)    : Capture Group 2 (Body): Matches everything remaining in the string until the end.
    [GeneratedRegex(@"^---\s*([\s\S]*?)\s*---\s*([\s\S]*)", RegexOptions.Compiled)]
    private static partial Regex SkillRegex();

    private static void ValidateSubdirectory(string skillPath)
    {
        string folderName = Path.GetFileName(skillPath);

        if (folderName == "scripts")
        {
            if (HasDirectories(skillPath) || !OnlyContainsFiles(skillPath, ".md", true))
            {
                throw new SkillDirectoryValidationException($"The 'scripts' folder must only contain files without a .md extension. Invalid entry: {skillPath}");
            }

            return;
        }

        if (folderName == "references")
        {
            if (HasDirectories(skillPath) || !OnlyContainsFiles(skillPath, ".md", false))
            {
                throw new SkillDirectoryValidationException($"The 'references' folder must only contain .md files. Invalid entry: {skillPath}");
            }

            return;
        }

        if (folderName == "assets")
        {
            if (HasDirectories(skillPath))
            {
                throw new SkillDirectoryValidationException($"The 'assets' folder must not contain subdirectories. Invalid entry: {skillPath}");
            }

            return;
        }

        throw new SkillDirectoryValidationException($"Invalid directory in skill directory: {skillPath}");
    }

    private static void ValidateRootFile(string skillPath)
    {
        string fileName = Path.GetFileName(skillPath);

        if (fileName != "SKILL.md")
        {
            throw new SkillDirectoryValidationException($"The root of the skill directory must only contain the SKILL.md file. Invalid entry: {skillPath}");
        }
    }

    private static bool HasDirectories(string skillPath)
    {
        return Directory.GetDirectories(skillPath).Length > 0;
    }

    private static bool OnlyContainsFiles(string skillPath, string extension, bool mustNotContainExtension)
    {
        foreach (string entry in Directory.GetFileSystemEntries(skillPath))
        {
            if (File.GetAttributes(entry).HasFlag(FileAttributes.Directory))
            {
                return false;
            }

            bool matchesExtension = Path.GetExtension(entry).Equals(extension, StringComparison.OrdinalIgnoreCase);

            if ((mustNotContainExtension && matchesExtension) || (!mustNotContainExtension && !matchesExtension))
            {
                return false;
            }
        }

        return true;
    }
}