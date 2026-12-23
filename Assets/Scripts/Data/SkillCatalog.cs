using System;
using System.Collections.Generic;
using NotMyCompanion.Core;
using Unity.Scripting.LifecycleManagement;

namespace NotMyCompanion.Data
{
    /// <summary>스킬 하나의 이름과 설명. 글자는 스트링 테이블의 skill.{Id}.name, skill.{Id}.description에 있다. 수치와 효과는 JobCombatCatalog에 있다.</summary>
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

    /// <summary>직업별 스킬 4개 (docs/skills.md). 순서가 화면의 칸 순서다.</summary>
    [NoAutoStaticsCleanup] // 바뀌지 않는 스킬 표라서 초기화할 필요가 없다.
    public static class SkillCatalog
    {
        public const int SkillsPerJob = 4;

        private static readonly Dictionary<string, SkillInfo[]> SkillsByJob = new Dictionary<string, SkillInfo[]>
        {
            { "Shieldbearer", new[]
            {
                new SkillInfo("Taunt"),
                new SkillInfo("HeavyStrike"),
                new SkillInfo("Rally"),
                new SkillInfo("BasicAttack"),
            } },
            { "Spearman", new[]
            {
                new SkillInfo("DeepThrust"),
                new SkillInfo("GuardAlly"),
                new SkillInfo("ShieldBash"),
                new SkillInfo("WarCry"),
            } },
            { "Swordsman", new[]
            {
                new SkillInfo("SkullSplitter"),
                new SkillInfo("Stomp"),
                new SkillInfo("Thrust"),
                new SkillInfo("Block"),
            } },
            { "Axeman", new[]
            {
                new SkillInfo("AxeThrow"),
                new SkillInfo("TwinAxeFlurry"),
                new SkillInfo("Unyielding"),
                new SkillInfo("Frenzy"),
            } },
            { "Archer", new[]
            {
                new SkillInfo("ArrowStab"),
                new SkillInfo("ShootArrow"),
                new SkillInfo("Stealth"),
                new SkillInfo("FallBack"),
            } },
            { "Crossbowman", new[]
            {
                new SkillInfo("RapidFire"),
                new SkillInfo("AimedShot"),
                new SkillInfo("KnockBack"),
                new SkillInfo("PoisonBolt"),
            } },
            { "Scout", new[]
            {
                new SkillInfo("DogAttack"),
                new SkillInfo("SnackTime"),
                new SkillInfo("ThrowDagger"),
                new SkillInfo("MarkTarget"),
            } },
            { "Monk", new[]
            {
                new SkillInfo("Heal"),
                new SkillInfo("GroupHeal"),
                new SkillInfo("Strike"),
                new SkillInfo("Protection"),
            } },
            { "Herbalist", new[]
            {
                new SkillInfo("Mend"),
                new SkillInfo("Antidote"),
                new SkillInfo("PoisonGrenade"),
                new SkillInfo("DaggerSlash"),
            } },
        };

        /// <summary>직업의 스킬. 정해지지 않은 직업이면 빈 목록.</summary>
        public static IReadOnlyList<SkillInfo> GetSkills(string job)
        {
            return job != null && SkillsByJob.TryGetValue(job, out var skills) ? skills : Array.Empty<SkillInfo>();
        }
    }
}
