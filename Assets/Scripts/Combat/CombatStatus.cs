using System;
using NotMyCompanion.Core;
using UnityEngine;

namespace NotMyCompanion.Combat
{
    /// <summary>전투 중에 걸리는 효과의 종류. 에셋에 번호로 저장되므로 새 값은 맨 뒤에 넣는다.</summary>
    public enum StatusKind
    {
        /// <summary>다음 차례를 한 번 쉰다.</summary>
        Stun,

        /// <summary>차례가 시작될 때마다 피해를 받는다.</summary>
        Bleeding,
        Poison,

        /// <summary>주는 피해가 Power%만큼 바뀐다.</summary>
        DamageDealt,

        /// <summary>받는 피해가 Power%만큼 바뀐다.</summary>
        DamageTaken,

        /// <summary>적이 반드시 노린다.</summary>
        Taunt,

        /// <summary>다음 공격 한 번을 Guardian이 대신 받는다.</summary>
        Covered,

        /// <summary>적이 노릴 수 없다. 스킬을 쓰거나 도망을 시도하면 풀린다.</summary>
        Stealth,
    }

    /// <summary>스킬이 대상에게 거는 효과 하나. 공격 스킬이면 맞았을 때만 걸린다.</summary>
    [Serializable]
    public sealed class SkillEffect
    {
        [SerializeField] private StatusKind kind;
        [Tooltip("주는 피해나 받는 피해가 바뀌는 정도 (%). 줄어들면 음수다. 다른 효과에는 쓰지 않는다.")]
        [SerializeField] private int power;
        [Tooltip("걸릴 확률 (%). 기절은 여기서 대상의 기절 저항을 뺀다.")]
        [SerializeField, Range(0, 100)] private int chance = 100;

        public StatusKind Kind => kind;
        public int Power => power;
        public int Chance => chance;

        /// <summary>훈련소에서 upgrades번 강화한 스킬의 효과.</summary>
        /// <param name="stunBonus">장착 아이템이 더하는 기절 확률. 대상의 저항을 빼기 전이라 100을 넘을 수 있다.</param>
        internal SkillEffect Improve(int upgrades, int stunBonus) => new SkillEffect
        {
            kind = kind,
            power = CombatSkill.Grow(power, upgrades),
            chance = Math.Min(100, chance + GameRules.SkillUpgradeChance * upgrades) + (kind == StatusKind.Stun ? stunBonus : 0),
        };
    }

    /// <summary>한 명에게 걸려 있는 효과 (docs/combat-rules.md 4.3, 4.4). 바뀌지 않으므로 화면이 그대로 들고 있어도 된다.</summary>
    public sealed class CombatStatus
    {
        public readonly StatusKind Kind;
        public readonly int Power;

        /// <summary>남은 차례. 효과를 받은 쪽의 차례로 센다.</summary>
        public readonly int Turns;

        /// <summary>대신 맞아 줄 용병. 대신 맞기가 아니면 null.</summary>
        public readonly CombatUnit Guardian;

        private readonly string _skillId;

        /// <summary>자기 차례에 자신에게 건 효과. 그 차례는 세지 않는다.</summary>
        private readonly bool _isFresh;

        internal CombatStatus(StatusKind kind, int power, int turns, string skillId, bool isFresh, CombatUnit guardian = null)
        {
            Kind = kind;
            Power = power;
            Turns = turns;
            _skillId = skillId;
            _isFresh = isFresh;
            Guardian = guardian;
        }

        /// <summary>차례가 시작될 때 피해를 주는 효과인지.</summary>
        public bool IsDamageOverTime => Kind == StatusKind.Bleeding || Kind == StatusKind.Poison;

        public bool IsDamageChange => Kind == StatusKind.DamageDealt || Kind == StatusKind.DamageTaken;

        /// <summary>자기 차례가 끝날 때마다 남은 차례가 줄어드는 효과인지. 출혈과 독은 차례가 시작될 때 줄어든다.</summary>
        public bool EndsWithTurns => IsDamageChange || Kind == StatusKind.Taunt;

        /// <summary>차례로 세지 않고 정해진 일이 일어날 때까지 이어지는 효과인지.</summary>
        public bool IsOpenEnded => Kind == StatusKind.Covered || Kind == StatusKind.Stealth;

        /// <summary>상태 이상 회복으로 없어지는 효과인지.</summary>
        public bool IsHarmful
        {
            get
            {
                switch (Kind)
                {
                    case StatusKind.DamageDealt: return Power < 0;
                    case StatusKind.DamageTaken: return Power > 0;
                    default: return Kind == StatusKind.Stun || IsDamageOverTime;
                }
            }
        }

        /// <summary>다시 걸면 지속 시간만 갱신되는 같은 효과인지. 버프와 디버프는 스킬이 다르면 따로 걸린다.</summary>
        internal bool IsSameEffect(CombatStatus other) => Kind == other.Kind && (!IsDamageChange || _skillId == other._skillId);

        /// <summary>한 차례가 지난 뒤의 효과.</summary>
        internal CombatStatus AfterTurn() => new CombatStatus(Kind, Power, _isFresh ? Turns : Turns - 1, _skillId, false, Guardian);
    }
}
