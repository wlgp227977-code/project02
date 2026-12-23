using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace NotMyCompanion.Data
{
    /// <summary>스킬 하나의 이름과 설명. 수치와 실제 효과는 전투를 만들 때 정한다.</summary>
    public sealed class SkillInfo
    {
        public readonly string Name;
        public readonly string Description;

        public SkillInfo(string name, string description)
        {
            Name = name;
            Description = description;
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
                new SkillInfo("Taunt", "Draw enemy attacks and take less damage."),
                new SkillInfo("Heavy Strike", "Strike one enemy in ranks 1-2 and stun them."),
                new SkillInfo("Rally", "Raise the morale of the whole party."),
                new SkillInfo("Basic Attack", "Strike one enemy in ranks 1-2."),
            } },
            { "Spearman", new[]
            {
                new SkillInfo("Deep Thrust", "Hit the enemies in ranks 1 and 2 at the same time."),
                new SkillInfo("Guard Ally", "Choose one ally and take hits in their place. The damage is not reduced."),
                new SkillInfo("Shield Bash", "Hit one enemy in ranks 1-2 and stun them."),
                new SkillInfo("War Cry", "Increase your own damage."),
            } },
            { "Swordsman", new[]
            {
                new SkillInfo("Skull Splitter", "Deal heavy damage to one enemy in ranks 1-2."),
                new SkillInfo("Stomp", "Increase your own damage."),
                new SkillInfo("Thrust", "Stab one enemy in ranks 1-2, with a chance to cause bleeding."),
                new SkillInfo("Block", "Reduce the damage you take."),
            } },
            { "Axeman", new[]
            {
                new SkillInfo("Axe Throw", "Throw an axe at one enemy in ranks 1-3."),
                new SkillInfo("Twin Axe Flurry", "Deal high damage to one enemy in ranks 1-2."),
                new SkillInfo("Unyielding", "Cure your own status ailments and deal more damage."),
                new SkillInfo("Frenzy", "Deal high damage to one random enemy in ranks 1-2."),
            } },
            { "Archer", new[]
            {
                new SkillInfo("Arrow Stab", "Stab one enemy in ranks 1-2 with an arrow."),
                new SkillInfo("Shoot Arrow", "Shoot one enemy in ranks 3-4 and cause bleeding."),
                new SkillInfo("Stealth", "Enemies cannot target you. Ends when you take any other action."),
                new SkillInfo("Fall Back", "Move back one rank and deal light damage to one enemy in ranks 3-4."),
            } },
            { "Crossbowman", new[]
            {
                new SkillInfo("Rapid Fire", "Hit one enemy in ranks 3-4 several times."),
                new SkillInfo("Aimed Shot", "Deal high damage to one enemy in ranks 3-4 with a single shot."),
                new SkillInfo("Knock Back", "Deal low damage to one enemy in ranks 1-2 and push them back one rank."),
                new SkillInfo("Poison Bolt", "Deal medium damage to one enemy in ranks 3-4."),
            } },
            { "Scout", new[]
            {
                new SkillInfo("Dog Attack", "Your dog attacks one enemy in ranks 1-2."),
                new SkillInfo("Snack Time", "Restore your own health."),
                new SkillInfo("Throw Dagger", "Throw a dagger at one enemy in ranks 3-4."),
                new SkillInfo("Mark Target", "Mark one enemy so that they take more damage."),
            } },
            { "Monk", new[]
            {
                new SkillInfo("Heal", "Restore the health of one ally."),
                new SkillInfo("Group Heal", "Restore a little health to the whole party."),
                new SkillInfo("Strike", "Strike one enemy in ranks 1-2 and stun them."),
                new SkillInfo("Protection", "Reduce the damage the whole party takes."),
            } },
            { "Herbalist", new[]
            {
                new SkillInfo("Mend", "Restore the health of one ally."),
                new SkillInfo("Antidote", "Cure the status ailments of one ally."),
                new SkillInfo("Poison Grenade", "Throw a grenade that hits the enemies in ranks 3 and 4 and poisons them."),
                new SkillInfo("Dagger Slash", "Slash one enemy in ranks 1-2 with a dagger."),
            } },
        };

        /// <summary>직업의 스킬. 정해지지 않은 직업이면 빈 목록.</summary>
        public static IReadOnlyList<SkillInfo> GetSkills(string job)
        {
            return job != null && SkillsByJob.TryGetValue(job, out var skills) ? skills : Array.Empty<SkillInfo>();
        }
    }
}
