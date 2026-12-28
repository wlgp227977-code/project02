using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Core;
using NotMyCompanion.Data;

namespace NotMyCompanion.Dungeon
{
    public enum CurioKind
    {
        Chest,
        Corpse,
        Altar,
    }

    public enum CurioEffect
    {
        Nothing,

        /// <summary>골드를 줍는다. 탐험을 마쳐야 받는다 (DungeonRun.FoundGold).</summary>
        Gold,

        /// <summary>파티 모두가 체력을 회복한다.</summary>
        Heal,

        /// <summary>파티 모두의 스트레스가 줄어든다.</summary>
        Calm,

        /// <summary>파티의 한 명이 다친다. 죽지는 않는다.</summary>
        Hurt,

        /// <summary>파티 모두가 스트레스를 받는다.</summary>
        Frighten,
    }

    /// <summary>물건을 조사해 용병 한 명의 체력이나 스트레스가 바뀐 양.</summary>
    public readonly struct CurioChange
    {
        public readonly AdventurerData Adventurer;
        public readonly int Health;
        public readonly int Stress;

        public CurioChange(AdventurerData adventurer, int health, int stress)
        {
            Adventurer = adventurer;
            Health = health;
            Stress = stress;
        }
    }

    /// <summary>방의 길 한가운데에 놓인 조사할 물건 (docs/dungeon-structure.md 5장). 무엇이 들어 있는지는 놓일 때 정해지고, 한 번만 조사할 수 있다.</summary>
    public sealed class Curio
    {
        // 확률과 수치는 모두 임시값이다.
        internal const double EmptyRoomChance = 0.9;
        internal const double BattleRoomChance = 0.35;

        public CurioKind Kind { get; }
        public CurioEffect Effect { get; }
        public int Amount { get; }
        public bool IsUsed { get; private set; }

        internal Curio(CurioKind kind, CurioEffect effect, int amount)
        {
            Kind = kind;
            Effect = effect;
            Amount = amount;
        }

        internal static Curio Create(Random rng)
        {
            var kinds = (CurioKind[])Enum.GetValues(typeof(CurioKind));
            return Create(kinds[rng.Next(kinds.Length)], rng);
        }

        internal static Curio Create(CurioKind kind, Random rng)
        {
            var (effect, amount) = Fill(kind, rng);
            return new Curio(kind, effect, amount);
        }

        private static (CurioEffect effect, int amount) Fill(CurioKind kind, Random rng)
        {
            var roll = rng.Next(100);
            switch (kind)
            {
                case CurioKind.Chest:
                    if (roll < 60) return (CurioEffect.Gold, rng.Next(4, 9) * 10);
                    return roll < 75 ? (CurioEffect.Nothing, 0) : (CurioEffect.Hurt, 15);
                case CurioKind.Corpse:
                    if (roll < 45) return (CurioEffect.Gold, rng.Next(2, 6) * 10);
                    return roll < 65 ? (CurioEffect.Nothing, 0) : (CurioEffect.Frighten, 10);
                case CurioKind.Altar:
                    // 들어갔다 나오기를 되풀이하면 손해가 되도록 나쁜 결과가 조금 더 크다.
                    if (roll < 30) return (CurioEffect.Heal, 10);
                    return roll < 55 ? (CurioEffect.Calm, 15) : (CurioEffect.Frighten, 20);
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        /// <summary>파티가 조사한다. 체력과 스트레스를 바로 바꾸고, 바뀐 용병만 돌려준다.</summary>
        internal IReadOnlyList<CurioChange> Inspect(IReadOnlyList<AdventurerData> party, Random rng)
        {
            if (IsUsed) throw new InvalidOperationException("이미 조사한 물건입니다.");
            IsUsed = true;
            switch (Effect)
            {
                case CurioEffect.Heal:
                    return Changes(party, member => (Heal(member, Amount), 0));
                case CurioEffect.Calm:
                    return Changes(party, member => (0, -member.RelieveStress(Amount)));
                case CurioEffect.Hurt:
                    return Changes(new[] { party[rng.Next(party.Count)] }, member => (-Hurt(member, Amount), 0));
                case CurioEffect.Frighten:
                    return Changes(party, member => (0, Frighten(member, Amount)));
                default:
                    return Array.Empty<CurioChange>();
            }
        }

        private static IReadOnlyList<CurioChange> Changes(IEnumerable<AdventurerData> members, Func<AdventurerData, (int health, int stress)> apply)
            => members.Select(member =>
                {
                    var (health, stress) = apply(member);
                    return new CurioChange(member, health, stress);
                })
                .Where(change => change.Health != 0 || change.Stress != 0)
                .ToList();

        private static int Heal(AdventurerData member, int amount)
        {
            var gained = Math.Max(0, Math.Min(amount, member.MaxHealth - member.health));
            member.health += gained;
            return gained;
        }

        private static int Hurt(AdventurerData member, int amount)
        {
            var lost = Math.Min(amount, member.health - 1);
            member.health -= lost;
            return lost;
        }

        /// <summary>붕괴와 각성은 전투에서만 정해지므로, 스트레스는 한계 바로 아래까지만 오른다. 도플갱어는 스트레스를 받지 않는다.</summary>
        private static int Frighten(AdventurerData member, int amount)
        {
            if (member.IsDoppelganger) return 0;
            var gained = Math.Max(0, Math.Min(amount, GameRules.MaxStress - 1 - member.stress));
            member.stress += gained;
            return gained;
        }
    }
}
