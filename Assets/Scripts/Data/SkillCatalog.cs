using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Combat;
using NotMyCompanion.Core;

namespace NotMyCompanion.Data
{
    /// <summary>스킬 하나의 이름과 설명. 글자는 스트링 테이블의 skill.{Id}.name, skill.{Id}.description에 있다. 수치와 효과는 CombatSkill에 있다.</summary>
    public sealed class SkillInfo
    {
        public readonly string Id;

        public string Name => GameText.Get($"skill.{Id}.name");
        public string Description => GameText.Get($"skill.{Id}.description");

        public SkillInfo(string id)
        {
            Id = id;
        }
    }

    /// <summary>직업별 스킬 4개 (docs/skills.md). JobCombatData 에셋에 적힌 순서가 화면의 칸 순서다.</summary>
    public static class SkillCatalog
    {
        public const int SkillsPerJob = 4;

        /// <summary>직업의 스킬. 정해지지 않은 직업이면 빈 목록.</summary>
        public static IReadOnlyList<SkillInfo> GetSkills(string job)
        {
            return JobCombatCatalog.GetSkills(job).Select(skill => skill.Info).ToArray();
        }
    }
}
