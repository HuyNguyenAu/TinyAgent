using OpenAI.Chat;

namespace TinyAgent.Core.OpenAI;

internal static class SkillToolMapper
{
    public static IReadOnlyList<ChatTool> BuildTools(IEnumerable<SkillMessage> skills)
    {
        return [.. skills.Select(skill => ChatTool.CreateFunctionTool(skill.Name, skill.Description))];
    }
}
