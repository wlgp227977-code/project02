using System;
using System.Collections.Generic;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using UnityEngine;

namespace NotMyCompanion.Combat
{
    /// <summary>스킬이 누구에게 닿는지. '적'은 시전자의 상대편이다. 에셋에 번호로 저장되므로 새 값은 맨 뒤에 넣는다.</summary>
    public enum SkillTarget
    {
        Self,
        OneAlly,
        AllAllies,
        OneEnemy,

        /// <summary>대상 열에 있는 적 모두.</summary>
        AllEnemies,

        /// <summary>대상 열에 있는 적 중 무작위 한 명.</summary>
        RandomEnemy,
    }

    /// <summary>
    /// 스킬 하나의 전투 수치. 값은 JobCombatData와 EnemyCombatData 에셋에서 정한다.
    /// 피해도 회복도 효과도 없는 스킬은 아직 만들지 않은 것으로 보고 쓸 수 없게 한다.
    /// </summary>
    [Serializable]
    public sealed class CombatSkill
    {
        [Tooltip("스킬 ID. 이름과 설명은 스트링 테이블의 skill.{ID}.name, skill.{ID}.description에 있다.")]
        [SerializeField] private string id;
        [Tooltip("누구에게 닿는지")]
        [SerializeField] private SkillTarget target;

        [Header("사용 위치와 대상 열 (1~4)")]
        [Tooltip("시전자가 서 있어야 하는 가장 앞 열")]
        [SerializeField, Range(1, 4)] private int firstUseRank = 1;
        [Tooltip("시전자가 서 있어야 하는 가장 뒤 열")]
        [SerializeField, Range(1, 4)] private int lastUseRank = 4;
        [Tooltip("닿는 적의 가장 앞 열. 적을 노리는 스킬에만 쓰며, 아니면 0으로 둔다.")]
        [SerializeField, Range(0, 4)] private int firstTargetRank;
        [Tooltip("닿는 적의 가장 뒤 열. 적을 노리는 스킬에만 쓰며, 아니면 0으로 둔다.")]
        [SerializeField, Range(0, 4)] private int lastTargetRank;

        [Header("공격")]
        [Tooltip("원거리 공격인지. 쏘거나 던지는 스킬, 3열 이상에 닿는 표식 스킬, 스트레스가 목적인 스킬만 켠다. 끄면 근접이다. 적을 노리는 스킬에만 쓴다.")]
        [SerializeField] private bool ranged;
        [Tooltip("명중 (%). 실제 확률은 여기서 대상의 회피를 뺀 값이다.")]
        [SerializeField, Min(0)] private int accuracy;
        [Tooltip("빗나가지 않는다. 명중과 대상의 회피, 어둠을 따지지 않는다.")]
        [SerializeField] private bool alwaysHits;
        [Tooltip("한 발의 피해 (공격력 대비 %). 적을 노리는 스킬이 0이면 Rules 에셋의 고정 피해(0~1)만 준다.")]
        [SerializeField, Min(0)] private int damagePercent;
        [Tooltip("때리는 횟수")]
        [SerializeField, Min(1)] private int hits = 1;
        [Tooltip("쓴 뒤 시전자가 한 열 물러난다.")]
        [SerializeField] private bool retreatsAfterUse;
        [Tooltip("맞은 대상을 한 열 뒤로 민다.")]
        [SerializeField] private bool pushesTarget;

        [Header("회복")]
        [Tooltip("최소 회복량")]
        [SerializeField, Min(0)] private int minHeal;
        [Tooltip("최대 회복량. 최소 회복량보다 작으면 최소 회복량과 같게 친다.")]
        [SerializeField, Min(0)] private int maxHeal;

        [Header("스트레스")]
        [Tooltip("대상의 스트레스를 이만큼 바꾼다. 적의 공격은 양수(맞으면 오른다), 아군에게 쓰는 스킬은 음수(내려간다)로 적는다.")]
        [SerializeField, Range(-200, 200)] private int stress;

        [Header("상태 이상과 버프")]
        [Tooltip("대상의 기절, 출혈, 독, 디버프를 없앤다. 아래 효과를 걸기 전에 없앤다.")]
        [SerializeField] private bool curesStatus;
        [Tooltip("대상에게 거는 효과")]
        [SerializeField] private SkillEffect[] effects = new SkillEffect[0];

        /// <summary>정체를 드러낸 도플갱어의 공격. 직업과 관계없이 같고, 열을 따지지 않는다 (docs/combat-rules.md 4.2).</summary>
        internal static CombatSkill CreateDoppelgangerAttack() => new CombatSkill
        {
            id = "Bite",
            target = SkillTarget.OneEnemy,
            firstTargetRank = 1,
            lastTargetRank = 4,
            accuracy = CombatRules.DoppelgangerAccuracy,
            damagePercent = CombatRules.DoppelgangerDamagePercent,
        };

        /// <summary>훈련소에서 강화한 횟수. 에셋의 스킬은 0이다.</summary>
        public int Upgrades { get; private set; }

        /// <summary>훈련소에서 모두 upgrades번 강화한 스킬. 이미 강화한 스킬에서 불러도 처음 값에서 다시 계산한다.</summary>
        public CombatSkill WithUpgrades(int upgrades) => Improve(upgrades, _equipment);

        /// <summary>장착 아이템의 효과(명중, 기절 확률, 회복량)를 더한 스킬. 강화한 만큼은 그대로다.</summary>
        public CombatSkill WithEquipment(EquipmentBonus equipment) => Improve(Upgrades, equipment);

        private CombatSkill Improve(int upgrades, EquipmentBonus equipment)
        {
            var origin = _origin ?? this;
            if (upgrades <= 0 && equipment == null) return origin;

            var skill = (CombatSkill)origin.MemberwiseClone();
            skill._origin = origin;
            skill._equipment = equipment;
            skill.Upgrades = upgrades;
            if (origin.TargetsEnemies)
                skill.accuracy = Math.Max(0, origin.accuracy + GameRules.SkillUpgradeAccuracy * upgrades + (equipment?[EquipmentStat.Accuracy] ?? 0));
            skill.damagePercent = Grow(origin.damagePercent, upgrades);
            skill.minHeal = Heal(origin.MinHeal);
            skill.maxHeal = Heal(origin.MaxHeal);
            // 스트레스는 수치가 작아 반올림하면 그대로일 수 있으므로 한 단계에 적어도 1은 바뀌게 한다.
            skill.stress = Math.Sign(origin.stress) * Math.Max(Math.Abs(Grow(origin.stress, upgrades)), Math.Abs(origin.stress) + (origin.stress != 0 ? upgrades : 0));
            skill.effects = Array.ConvertAll(origin.effects, effect => effect.Improve(upgrades, equipment?[EquipmentStat.StunChance] ?? 0));
            if (!origin.TargetsEnemies && origin.MaxHeal == 0 && origin.stress == 0 && Array.TrueForAll(origin.effects, effect => effect.Power == 0))
                skill.stress = -GameRules.SkillUpgradeStressRelief * upgrades;
            return skill;

            int Heal(int amount) => (int)Math.Round(Grow(amount, upgrades) * (100 + (equipment?[EquipmentStat.Healing] ?? 0)) / 100m, MidpointRounding.AwayFromZero);
        }

        /// <summary>강화하거나 장착 아이템을 더하기 전의 스킬. 처음 값 그대로면 null.</summary>
        [NonSerialized] private CombatSkill _origin;

        /// <summary>이 스킬에 더한 장착 아이템의 효과. 더하지 않았으면 null.</summary>
        [NonSerialized] private EquipmentBonus _equipment;

        internal static int Grow(int value, int upgrades)
            => (int)Math.Round(value * (100 + GameRules.SkillUpgradePower * upgrades) / 100m, MidpointRounding.AwayFromZero);

        public SkillInfo Info => new SkillInfo(id);
        public SkillTarget Target => target;

        /// <summary>시전자가 서 있어야 하는 열 (포함).</summary>
        public int FirstUseRank => firstUseRank;
        public int LastUseRank => lastUseRank;

        /// <summary>닿는 적의 열 (포함). 적을 노리는 스킬에만 의미가 있다.</summary>
        public int FirstTargetRank => firstTargetRank;
        public int LastTargetRank => lastTargetRank;

        public int Accuracy => accuracy;

        /// <summary>빗나가지 않는다. 명중과 대상의 회피, 어둠을 따지지 않는다.</summary>
        public bool AlwaysHits => alwaysHits;

        /// <summary>한 발의 피해 (공격력 대비 %).</summary>
        public int DamagePercent => damagePercent;

        /// <summary>표식이나 스트레스가 목적이라 정해진 아주 작은 피해만 주는 공격 (CombatRules.MinTokenDamage).</summary>
        public bool DealsTokenDamage => TargetsEnemies && damagePercent == 0;
        public int Hits => hits;

        public int MinHeal => minHeal;
        public int MaxHeal => Math.Max(minHeal, maxHeal);

        /// <summary>대상의 스트레스가 바뀌는 양. 음수면 내려간다.</summary>
        public int Stress => stress;

        /// <summary>쓴 뒤 시전자가 한 열 물러난다.</summary>
        public bool RetreatsAfterUse => retreatsAfterUse;

        /// <summary>맞은 대상을 한 열 뒤로 민다.</summary>
        public bool PushesTarget => pushesTarget;

        /// <summary>대상의 기절, 출혈, 독, 디버프를 없앤다.</summary>
        public bool CuresStatus => curesStatus;
        public IReadOnlyList<SkillEffect> Effects => effects;
        public bool Applies(StatusKind kind) => Array.Exists(effects, effect => effect.Kind == kind);

        public bool HasEffect => DamagePercent > 0 || MaxHeal > 0 || Stress != 0 || CuresStatus || Effects.Count > 0;

        public bool TargetsEnemies =>
            Target == SkillTarget.OneEnemy || Target == SkillTarget.AllEnemies || Target == SkillTarget.RandomEnemy;

        /// <summary>근접 공격인지. 닿는 열과는 별개다. 자신이나 아군에게 쓰는 스킬은 근접도 원거리도 아니다.</summary>
        public bool IsMelee => TargetsEnemies && !ranged;

        /// <summary>원거리 공격인지. 쏘거나 던지는 스킬, 3열 이상에 닿는 표식 스킬, 스트레스가 목적인 스킬이다.</summary>
        public bool IsRanged => TargetsEnemies && ranged;

        /// <summary>대상을 직접 골라야 하는지. 아니면 쓰는 즉시 대상이 정해진다.</summary>
        public bool NeedsTargetChoice => Target == SkillTarget.OneEnemy || Target == SkillTarget.OneAlly;

        public bool CanUseFrom(int rank) => rank >= FirstUseRank && rank <= LastUseRank;

        public bool Reaches(int enemyRank) => enemyRank >= FirstTargetRank && enemyRank <= LastTargetRank;
    }
}
