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

public class SkillParseException(string message, Exception? innerException = null) : Exception(message, innerException);

#endregion


internal interface ISkillParser
{
    SkillMessage Parse(string content, string parentFolderName, string skillFilePath);
}

internal sealed partial class SkillParser : ISkillParser
{
    public SkillMessage Parse(string content, string parentFolderName, string skillFilePath)
    {
        (string frontmatter, string? body) = ExtractSkillFileSections(content);

        IDeserializer deserializer = new DeserializerBuilder()
            .WithCaseInsensitivePropertyMatching()
            .Build();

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
    // ^            : Anchor to the start of the string.
    // ---          : Matches the literal opening dashes of the frontmatter.
    // \s*          : Matches any whitespace/newlines following the opening dashes.
    // ([\s\S]*?)   : Capture Group 1 (Frontmatter): Matches any character (including newlines) non-greedily until the closing dashes.
    // \s*---\s*    : Matches the closing dashes and any surrounding whitespace.
    // ([\s\S]*)    : Capture Group 2 (Body): Matches everything remaining in the string until the end.
    
    [GeneratedRegex(@"^---\s*([\s\S]*?)\s*---\s*([\s\S]*)", RegexOptions.Compiled)]
    private static partial Regex SkillRegex();
    // Regex breakdown:
    // ^                : Start of string
    // (?!-)            : Cannot start with a hyphen
    // (?!.*--)         : Cannot contain consecutive hyphens
    // [a-z0-9-]{1,64}  : Lowercase alphanumeric or hyphens, 1-64 chars total
    // (?<!-)           : Cannot end with a hyphen
    // $                : End of string
    [GeneratedRegex(@"^(?!-)(?!.*--)[a-z0-9-]{1,64}(?<!-)$", RegexOptions.Compiled)]
    private static partial Regex SkillNameValidationRegex();
}
