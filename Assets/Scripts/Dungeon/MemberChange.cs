using System;
using NotMyCompanion.Combat;
using NotMyCompanion.Core;
using NotMyCompanion.Data;

namespace NotMyCompanion.Dungeon
{
    /// <summary>방에서 물건이나 함정, 식량 때문에 용병 한 명의 체력이나 스트레스가 바뀐 양.</summary>
    public readonly struct MemberChange
    {
        public readonly AdventurerData Adventurer;
        public readonly int Health;
        public readonly int Stress;

        public MemberChange(AdventurerData adventurer, int health, int stress)
        {
            Adventurer = adventurer;
            Health = health;
            Stress = stress;
        }

        /// <summary>체력을 깎고 잃은 양을 돌려준다. 방에서는 죽지 않으므로 1은 남는다.</summary>
        internal static int Hurt(AdventurerData member, int amount)
        {
            var lost = Math.Min(amount, member.health - 1);
            member.health -= lost;
            return lost;
        }

        /// <summary>체력을 회복하고 실제로 회복한 양을 돌려준다.</summary>
        internal static int Heal(AdventurerData member, int amount)
        {
            var gained = Math.Max(0, Math.Min(amount, member.MaxHealth - member.health));
            member.health += gained;
            return gained;
        }

        /// <summary>방에서 식량 하나를 먹인다.</summary>
        public static MemberChange Feed(AdventurerData member) => new MemberChange(member, Heal(member, GameRules.FoodHeal), 0);

        /// <summary>어두운 방에 머물러 불안해진다.</summary>
        internal static MemberChange Unnerve(AdventurerData member) => new MemberChange(member, 0, Frighten(member, CombatRules.StressFromDarkness, false));

        /// <summary>붕괴와 각성은 전투에서만 정해지므로, 스트레스는 한계 바로 아래까지만 오른다. 도플갱어는 스트레스를 받지 않는다.</summary>
        /// <param name="isDark">어두우면 더 많이 오른다.</param>
        internal static int Frighten(AdventurerData member, int amount, bool isDark)
        {
            if (member.IsDoppelganger) return 0;
            if (isDark) amount = CombatRules.DarkStress(amount);
            amount = member.Stats.StressTaken(amount);
            var gained = Math.Max(0, Math.Min(amount, GameRules.MaxStress - 1 - member.stress));
            member.stress += gained;
            return gained;
        }
    }
}
