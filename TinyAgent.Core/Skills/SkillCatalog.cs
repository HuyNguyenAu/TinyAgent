namespace TinyAgent.Core.Skills;

public class SkillLoadException(string message, Exception? innerException = null) : Exception(message, innerException);

internal interface ISkillCatalog { SkillMessage? GetSkill(string name); SkillMessage[] DetectSkills(); }

internal sealed class SkillCatalog : ISkillCatalog
{
    private readonly string _skillsPath;
    private readonly ISkillValidator _skillValidator;
    private readonly ISkillParser _skillParser;
    private List<SkillMessage> _skills = [];

    public SkillCatalog(string skillsPath, ISkillValidator skillValidator, ISkillParser skillParser)
    {
        (_skillsPath, _skillValidator, _skillParser) = (skillsPath, skillValidator, skillParser);
    }

    public SkillMessage? GetSkill(string name)
    {
        return _skills.FirstOrDefault(skill => skill.Name == name);
    }

    public SkillMessage[] DetectSkills()
    {
        SkillMessage[] skills = [.. Directory.GetDirectories(_skillsPath).Select(directory =>
        {
            try
            {
                _ = _skillValidator.ValidateDirectory(directory);
                return LoadSkill(directory);
            }
            catch (Exception ex)
            {
                throw new SkillLoadException($"Failed to load skill from directory '{directory}'.", ex);
            }
        })];

        _skills = [.. skills];
        return skills;
    }

    private SkillMessage LoadSkill(string directory)
    {
        return _skillParser.Parse(File.ReadAllText(Path.Combine(directory, "SKILL.md")), Path.GetFileName(directory), Path.Combine(directory, "SKILL.md"));
    }
}
