using System.Text.RegularExpressions;
using YamlDotNet.Serialization;

namespace TinyAgent.Core;

#region Messages

public record SkillMessage(
    string Name,
    string Description,
    string? License,
    string? Compatibility,
    string? Body,
    Dictionary<string, string>? Metadata
) : IMessage
{
    public SkillMessage() : this(default!, default!, null, null, null, null) { }
}

#endregion

#region Exceptions

public class SkillLoadException(string message, Exception? innerException = null) : Exception(message, innerException);
public class SkillParseException(string message, Exception? innerException = null) : Exception(message, innerException);

#endregion

public interface ISkillProvider
{
    // IEnumerable<SkillMessage> GetSkills();
    Task<SkillMessage> ParseAsync(string content, CancellationToken cancellationToken);
}

internal sealed partial class SkillProvider : ISkillProvider
{
    // public async IAsyncEnumerable<SkillMessage> GetSkills()
    // {
    //     // Load skills from SKILL.md in root directory.
    //     var skillFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SKILL.md");

    //     var skillMessage = await Parse(skillFilePath);
    //     yield return skillMessage;
    // }

    public async Task<SkillMessage> ParseAsync(string content, CancellationToken cancellationToken)
    {
        Match skillMatch = SkillRegex().Match(content);
        string frontmatter = skillMatch.Groups[1].Value.ReplaceLineEndings("\n").Trim();
        string? body = skillMatch.Groups[2].Value.ReplaceLineEndings("\n").Trim();

        if (string.IsNullOrEmpty(body))
        {
            body = null;
        }

        if (!skillMatch.Success || string.IsNullOrWhiteSpace(frontmatter))
        {
            throw new SkillParseException("Skill file must contain valid Frontmatter.");
        }

        IDeserializer deserializer = new DeserializerBuilder().WithCaseInsensitivePropertyMatching().Build();
        SkillMessage skillMessage = deserializer.Deserialize<SkillMessage>(frontmatter);

        if (string.IsNullOrWhiteSpace(skillMessage.Name) || !SkillNameValidationRegex().IsMatch(skillMessage.Name))
        {
            throw new SkillParseException($"Invalid skill name '{skillMessage.Name}'. Skill names must be 1-64 characters long, lowercase alphanumeric or hyphens, cannot start or end with a hyphen, and cannot contain consecutive hyphens.");
        }

        if (string.IsNullOrWhiteSpace(skillMessage.Description) || skillMessage.Description.Length > 1024)
        {
            throw new SkillParseException("Skill description cannot be empty or exceed 1024 characters.");
        }

        if (!string.IsNullOrWhiteSpace(skillMessage.Compatibility) && skillMessage.Compatibility.Length > 500)
        {
            throw new SkillParseException("Skill compatibility cannot exceed 500 characters.");
        }

        return skillMessage with { Body = body };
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
}