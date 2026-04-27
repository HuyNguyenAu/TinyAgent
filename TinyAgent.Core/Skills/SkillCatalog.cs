namespace TinyAgent.Core;

#region Exceptions

public class SkillLoadException(string message, Exception? innerException = null) : Exception(message, innerException);

#endregion

internal interface ISkillCatalog
{
    SkillMessage? GetSkill(string name);
    SkillMessage[] DetectSkills();
}

internal sealed class SkillCatalog : ISkillCatalog
{
    private readonly string _skillsPath;
    private readonly ISkillValidator _skillValidator;
    private readonly ISkillParser _skillParser;
    private List<SkillMessage> _skills = [];

    public SkillCatalog(string skillsPath, ISkillValidator skillValidator, ISkillParser skillParser)
    {
        _skillsPath = skillsPath;
        _skillValidator = skillValidator;
        _skillParser = skillParser;
    }

    public SkillMessage? GetSkill(string name)
    {
        return _skills.FirstOrDefault(skill => skill.Name == name);
    }

    public SkillMessage[] DetectSkills()
    {
        _skills = [.. Directory
            .GetDirectories(_skillsPath)
            .Select(directory =>
            {
                try
                {
                    _skillValidator.ValidateDirectory(directory);
                    return LoadSkill(directory);
                }
                catch (Exception e)
                {
                    throw new SkillLoadException($"Failed to load skill from directory '{directory}'.", e);
                }
            })];

        return [.. _skills];
    }

    private SkillMessage LoadSkill(string directory)
    {
        string skillMdPath = Path.Combine(directory, "SKILL.md");
        string skillContent = File.ReadAllText(skillMdPath);
        DirectoryInfo directoryInfo = new(directory);
        return _skillParser.Parse(skillContent, directoryInfo.Name, skillMdPath);
    }
}
