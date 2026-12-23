using System;
using System.Collections.Generic;
using NotMyCompanion.Data;

namespace NotMyCompanion.Combat
{
    /// <summary>
    /// 전투에 참가한 용병 또는 적 한 명. 전투 중의 체력은 여기에만 있고,
    /// 보유 용병(AdventurerData)에는 전투가 끝난 뒤에 옮긴다.
    /// </summary>
    public sealed class CombatUnit
    {
        public readonly string Name;
        public readonly CombatStats Stats;
        public readonly IReadOnlyList<CombatSkill> Skills;
        public readonly int MaxHealth;

        /// <summary>이 용병의 보유 데이터. 적이면 null.</summary>
        public readonly AdventurerData Adventurer;

        /// <summary>적의 종류. 용병이면 null.</summary>
        public readonly EnemyKind? Enemy;

        public int Health { get; private set; }
        public bool IsAlive => Health > 0;

        public CombatUnit(string name, CombatStats stats, IReadOnlyList<CombatSkill> skills, int maxHealth, int health,
            AdventurerData adventurer = null, EnemyKind? enemy = null)
        {
            if (maxHealth <= 0) throw new ArgumentOutOfRangeException(nameof(maxHealth));
            if (health <= 0 || health > maxHealth) throw new ArgumentOutOfRangeException(nameof(health));
            Name = name;
            Stats = stats ?? throw new ArgumentNullException(nameof(stats));
            Skills = skills ?? throw new ArgumentNullException(nameof(skills));
            MaxHealth = maxHealth;
            Health = health;
            Adventurer = adventurer;
            Enemy = enemy;
        }

        public static CombatUnit FromAdventurer(AdventurerData adventurer)
        {
            var job = adventurer.displayIdentity?.job;
            // 플레이 중에 에셋의 체력을 낮추면 현재 체력이 최대 체력보다 클 수 있다.
            var maxHealth = adventurer.MaxHealth;
            return new CombatUnit(adventurer.displayIdentity?.name, JobCombatCatalog.GetStats(job), JobCombatCatalog.GetSkills(job),
                maxHealth, Math.Min(adventurer.health, maxHealth), adventurer);
        }

        /// <summary>체력을 깎고 실제로 잃은 양을 돌려준다.</summary>
        internal int TakeDamage(int amount)
        {
            var lost = Math.Min(amount, Health);
            Health -= lost;
            return lost;
        }

        /// <summary>체력을 회복하고 실제로 회복한 양을 돌려준다.</summary>
        internal int Restore(int amount)
        {
            var gained = Math.Min(amount, MaxHealth - Health);
            Health += gained;
            return gained;
        }
    }
}
