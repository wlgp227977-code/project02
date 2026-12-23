using System;
using System.Collections.Generic;
using NotMyCompanion.Data;
using Unity.Scripting.LifecycleManagement;

namespace NotMyCompanion.Combat
{
    /// <summary>
    /// 직업별 전투 능력치와 스킬 수치 (docs/combat-rules.md 5·6장, 임시값).
    /// 스킬의 이름과 설명, 칸 순서는 SkillCatalog를 따른다. 최대 체력은 AdventurerData.MaxHealth에 있다.
    /// </summary>
    [NoAutoStaticsCleanup] // 바뀌지 않는 표라서 초기화할 필요가 없다.
    public static class JobCombatCatalog
    {
        private static readonly CombatStats MonkStats = new CombatStats(4, 6, 10, 10, 5, 0);

        private static readonly Dictionary<string, CombatStats> StatsByJob = new Dictionary<string, CombatStats>
        {
            // 속도, 최소~최대 공격력, 회피, 치명타, 방어율
            { "Shieldbearer", new CombatStats(2, 8, 12, 5, 5, 20) },
            { "Spearman", new CombatStats(3, 9, 13, 5, 5, 10) },
            { "Swordsman", new CombatStats(5, 12, 18, 10, 10, 0) },
            { "Axeman", new CombatStats(4, 11, 19, 5, 10, 0) },
            { "Archer", new CombatStats(7, 8, 13, 15, 10, 0) },
            { "Crossbowman", new CombatStats(3, 10, 16, 5, 10, 0) },
            { "Scout", new CombatStats(8, 7, 12, 15, 5, 0) },
            { "Monk", MonkStats },
            { "Herbalist", MonkStats }, // 능력치가 정해질 때까지 수도사와 같게 둔다.
        };

        private static readonly Dictionary<string, CombatSkill[]> SkillsByJob = CreateSkills();

        /// <summary>직업의 능력치. 직업 목록에 없는 직업이면 수도사와 같다.</summary>
        public static CombatStats GetStats(string job)
        {
            return job != null && StatsByJob.TryGetValue(job, out var stats) ? stats : MonkStats;
        }

        /// <summary>직업의 스킬. 정해지지 않은 직업이면 빈 목록.</summary>
        public static IReadOnlyList<CombatSkill> GetSkills(string job)
        {
            return job != null && SkillsByJob.TryGetValue(job, out var skills) ? skills : Array.Empty<CombatSkill>();
        }

        private static Dictionary<string, CombatSkill[]> CreateSkills()
        {
            var table = new Dictionary<string, CombatSkill[]>();

            // Attack: 사용 위치, 대상 열, 명중, 피해%
            var s = SkillCatalog.GetSkills("Shieldbearer");
            table["Shieldbearer"] = new[]
            {
                CombatSkill.NotYet(s[0], 1, 2, SkillTarget.Self),
                CombatSkill.Attack(s[1], 1, 2, 1, 2, 85, 70, planned: "Stun"),
                CombatSkill.NotYet(s[2], 1, 4, SkillTarget.AllAllies),
                CombatSkill.Attack(s[3], 1, 2, 1, 2, 90, 100),
            };

            s = SkillCatalog.GetSkills("Spearman");
            table["Spearman"] = new[]
            {
                CombatSkill.Attack(s[0], 1, 2, 1, 2, 85, 70, SkillTarget.AllEnemies),
                CombatSkill.NotYet(s[1], 1, 2, SkillTarget.OneAlly),
                CombatSkill.Attack(s[2], 1, 2, 1, 2, 85, 60, planned: "Stun"),
                CombatSkill.NotYet(s[3], 1, 4, SkillTarget.Self),
            };

            s = SkillCatalog.GetSkills("Swordsman");
            table["Swordsman"] = new[]
            {
                CombatSkill.Attack(s[0], 1, 2, 1, 2, 80, 130),
                CombatSkill.NotYet(s[1], 1, 4, SkillTarget.Self),
                CombatSkill.Attack(s[2], 1, 2, 1, 2, 90, 90, planned: "Bleeding"),
                CombatSkill.NotYet(s[3], 1, 4, SkillTarget.Self),
            };

            s = SkillCatalog.GetSkills("Axeman");
            table["Axeman"] = new[]
            {
                CombatSkill.Attack(s[0], 1, 3, 1, 3, 85, 80),
                CombatSkill.Attack(s[1], 1, 2, 1, 2, 80, 120),
                CombatSkill.NotYet(s[2], 1, 4, SkillTarget.Self),
                CombatSkill.Attack(s[3], 1, 2, 1, 2, 80, 140, SkillTarget.RandomEnemy),
            };

            s = SkillCatalog.GetSkills("Archer");
            table["Archer"] = new[]
            {
                CombatSkill.Attack(s[0], 1, 3, 1, 2, 85, 80),
                CombatSkill.Attack(s[1], 2, 4, 3, 4, 90, 100, planned: "Bleeding"),
                CombatSkill.NotYet(s[2], 2, 4, SkillTarget.Self),
                CombatSkill.Attack(s[3], 1, 3, 3, 4, 90, 60, retreats: true),
            };

            s = SkillCatalog.GetSkills("Crossbowman");
            table["Crossbowman"] = new[]
            {
                CombatSkill.Attack(s[0], 2, 4, 3, 4, 80, 45, hits: 3),
                CombatSkill.Attack(s[1], 3, 4, 3, 4, 90, 130),
                CombatSkill.Attack(s[2], 1, 3, 1, 2, 90, 50, pushes: true),
                CombatSkill.Attack(s[3], 2, 4, 3, 4, 90, 80, planned: "Poison"),
            };

            s = SkillCatalog.GetSkills("Scout");
            table["Scout"] = new[]
            {
                CombatSkill.Attack(s[0], 1, 4, 1, 2, 90, 90),
                CombatSkill.Heal(s[1], 1, 4, SkillTarget.Self, 8, 12),
                CombatSkill.Attack(s[2], 2, 4, 3, 4, 90, 100),
                CombatSkill.NotYet(s[3], 2, 4, SkillTarget.OneEnemy),
            };

            s = SkillCatalog.GetSkills("Monk");
            table["Monk"] = new[]
            {
                CombatSkill.Heal(s[0], 2, 4, SkillTarget.OneAlly, 10, 14),
                CombatSkill.Heal(s[1], 3, 4, SkillTarget.AllAllies, 3, 5),
                CombatSkill.Attack(s[2], 1, 3, 1, 2, 85, 80, planned: "Stun"),
                CombatSkill.NotYet(s[3], 3, 4, SkillTarget.AllAllies),
            };

            s = SkillCatalog.GetSkills("Herbalist");
            table["Herbalist"] = new[]
            {
                CombatSkill.Heal(s[0], 2, 4, SkillTarget.OneAlly, 10, 14),
                CombatSkill.NotYet(s[1], 2, 4, SkillTarget.OneAlly),
                CombatSkill.Attack(s[2], 2, 4, 3, 4, 85, 50, SkillTarget.AllEnemies, planned: "Poison"),
                CombatSkill.Attack(s[3], 1, 3, 1, 2, 90, 80),
            };

            return table;
        }
    }
}
