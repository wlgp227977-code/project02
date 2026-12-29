using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Data;

namespace NotMyCompanion.Core
{
    /// <summary>장착 아이템이 바꾸는 수치. 이름은 스트링 테이블의 equipment.effect.{이름}에 있다.</summary>
    public enum EquipmentStat
    {
        /// <summary>공격의 피해 (%).</summary>
        Attack,

        /// <summary>적을 노리는 스킬의 명중 (%p).</summary>
        Accuracy,

        /// <summary>기절 스킬의 확률 (%p).</summary>
        StunChance,
        Critical,

        /// <summary>회복 스킬의 회복량 (%).</summary>
        Healing,
        Dodge,
        Protection,
        MaxHealth,

        /// <summary>받는 스트레스가 줄어드는 정도 (%).</summary>
        StressReduction,
        Speed,
        StunResistance,

        /// <summary>캠프에서 쉴 때 더 줄어드는 스트레스.</summary>
        CampRest,
    }

    /// <summary>아이템 하나가 수치 하나를 바꾸는 양. 단점이면 음수다.</summary>
    public readonly struct EquipmentEffect
    {
        public readonly EquipmentStat Stat;
        public readonly int Amount;

        public EquipmentEffect(EquipmentStat stat, int amount)
        {
            Stat = stat;
            Amount = amount;
        }
    }

    /// <summary>장착한 아이템의 효과를 수치마다 더한 것.</summary>
    public sealed class EquipmentBonus
    {
        private readonly int[] _amounts = new int[Enum.GetValues(typeof(EquipmentStat)).Length];

        public EquipmentBonus(IEnumerable<EquipmentItem> items)
        {
            foreach (var effect in items.SelectMany(EquipmentCatalog.EffectsOf)) _amounts[(int)effect.Stat] += effect.Amount;
        }

        public int this[EquipmentStat stat] => _amounts[(int)stat];
    }
}
