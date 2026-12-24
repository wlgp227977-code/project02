using System;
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
    }

    /// <summary>스킬이 대상에게 거는 효과 하나. 공격 스킬이면 맞았을 때만 걸린다.</summary>
    [Serializable]
    public sealed class SkillEffect
    {
        [SerializeField] private StatusKind kind;
        [Tooltip("주는 피해나 받는 피해가 바뀌는 정도 (%). 줄어들면 음수다. 기절·출혈·독에는 쓰지 않는다.")]
        [SerializeField] private int power;
        [Tooltip("걸릴 확률 (%). 기절은 여기서 대상의 기절 저항을 뺀다.")]
        [SerializeField, Range(0, 100)] private int chance = 100;

        public StatusKind Kind => kind;
        public int Power => power;
        public int Chance => chance;
    }

    /// <summary>한 명에게 걸려 있는 효과 (docs/combat-rules.md 4.3). 바뀌지 않으므로 화면이 그대로 들고 있어도 된다.</summary>
    public sealed class CombatStatus
    {
        public readonly StatusKind Kind;
        public readonly int Power;

        /// <summary>남은 차례. 효과를 받은 쪽의 차례로 센다.</summary>
        public readonly int Turns;

        private readonly string _skillId;

        /// <summary>자기 차례에 자신에게 건 효과. 그 차례는 세지 않는다.</summary>
        private readonly bool _isFresh;

        internal CombatStatus(StatusKind kind, int power, int turns, string skillId, bool isFresh)
        {
            Kind = kind;
            Power = power;
            Turns = turns;
            _skillId = skillId;
            _isFresh = isFresh;
        }

        /// <summary>차례가 시작될 때 피해를 주는 효과인지.</summary>
        public bool IsDamageOverTime => Kind == StatusKind.Bleeding || Kind == StatusKind.Poison;

        public bool IsDamageChange => Kind == StatusKind.DamageDealt || Kind == StatusKind.DamageTaken;

        /// <summary>상태 이상 회복으로 없어지는 효과인지.</summary>
        public bool IsHarmful => Kind == StatusKind.DamageDealt ? Power < 0 : Kind != StatusKind.DamageTaken || Power > 0;

        /// <summary>다시 걸면 지속 시간만 갱신되는 같은 효과인지. 버프와 디버프는 스킬이 다르면 따로 걸린다.</summary>
        internal bool IsSameEffect(CombatStatus other) => Kind == other.Kind && (!IsDamageChange || _skillId == other._skillId);

        /// <summary>한 차례가 지난 뒤의 효과.</summary>
        internal CombatStatus AfterTurn() => new CombatStatus(Kind, Power, _isFresh ? Turns : Turns - 1, _skillId, false);
    }
}
