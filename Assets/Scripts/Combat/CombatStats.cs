using System;
using NotMyCompanion.Core;
using UnityEngine;

namespace NotMyCompanion.Combat
{
    /// <summary>체력을 뺀 전투 능력치. 회피·치명타·방어율·기절 저항의 단위는 %다. 값은 JobCombatData와 EnemyCombatData 에셋에서 정한다.</summary>
    [Serializable]
    public sealed class CombatStats
    {
        [Tooltip("속도. 같은 편 안에서 높을수록 먼저 행동한다.")]
        [SerializeField, Min(0)] private int speed;
        [Tooltip("최소 공격력")]
        [SerializeField, Min(0)] private int minAttack;
        [Tooltip("최대 공격력. 최소 공격력보다 작으면 최소 공격력과 같게 친다.")]
        [SerializeField, Min(0)] private int maxAttack;
        [Tooltip("회피 (%)")]
        [SerializeField, Range(0, 100)] private int dodge;
        [Tooltip("치명타 확률 (%)")]
        [SerializeField, Range(0, 100)] private int critical;
        [Tooltip("방어율 (%). 받는 피해가 이만큼 줄어든다.")]
        [SerializeField, Range(0, 100)] private int protection;
        [Tooltip("기절 저항 (%). 스킬의 기절 확률에서 이만큼 뺀다. 100이면 치명타여도 기절하지 않는다.")]
        [SerializeField, Range(0, 100)] private int stunResistance;
        [Tooltip("출혈 면역. 켜면 출혈에 걸리지 않는다. 독은 걸린다.")]
        [SerializeField] private bool isBleedingImmune;

        public int Speed => speed;
        public int MinAttack => minAttack;
        public int MaxAttack => Math.Max(minAttack, maxAttack);
        public int Dodge => dodge;
        public int Critical => critical;
        public int Protection => protection;
        public int StunResistance => stunResistance;
        public bool IsBleedingImmune => isBleedingImmune;

        [NonSerialized] private int _attackBonus;
        [NonSerialized] private int _stressReduction;

        /// <summary>장착 아이템으로 주는 피해가 커지는 배율. 공격력이 작아 바로 반올림하면 사라지므로 피해를 계산할 때 곱한다.</summary>
        public decimal AttackMultiplier => (100 + _attackBonus) / 100m;

        /// <summary>장착 아이템의 배율까지 곱해 화면에 보여 주는 공격력.</summary>
        public (int min, int max) AttackRange => (Shown(minAttack), Shown(maxAttack));

        private int Shown(int attack) => (int)Math.Round(attack * AttackMultiplier, MidpointRounding.AwayFromZero);

        /// <summary>장착 아이템만큼 줄어든, 실제로 받는 스트레스. 줄어드는 스트레스(음수)는 그대로다.</summary>
        public int StressTaken(int amount)
            => amount <= 0 ? amount : (int)Math.Round(amount * (100 - _stressReduction) / 100m, MidpointRounding.AwayFromZero);

        /// <summary>장착 아이템의 효과를 더한 능력치. 에셋의 값은 바뀌지 않는다.</summary>
        public CombatStats WithEquipment(EquipmentBonus bonus)
        {
            var stats = (CombatStats)MemberwiseClone();
            stats._attackBonus = bonus[EquipmentStat.Attack];
            stats._stressReduction = bonus[EquipmentStat.StressReduction];
            stats.speed = Math.Max(0, speed + bonus[EquipmentStat.Speed]);
            stats.dodge = Math.Min(100, dodge + bonus[EquipmentStat.Dodge]);
            stats.critical = Math.Min(100, critical + bonus[EquipmentStat.Critical]);
            stats.protection = Math.Min(100, protection + bonus[EquipmentStat.Protection]);
            stats.stunResistance = Math.Min(100, stunResistance + bonus[EquipmentStat.StunResistance]);
            return stats;
        }
    }
}
