using System;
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
    /// 피해도 회복도 없는 스킬은 효과가 3차 빌드에 들어가므로 아직 쓸 수 없다.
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
        [Tooltip("명중 (%). 실제 확률은 여기서 대상의 회피를 뺀 값이다.")]
        [SerializeField, Min(0)] private int accuracy;
        [Tooltip("한 발의 피해 (공격력 대비 %). 피해와 회복량이 모두 0이면 아직 쓸 수 없는 스킬이다.")]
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

        [Header("아직 없는 효과")]
        [Tooltip("3차 빌드에 들어갈 추가 효과의 ID (스트링 테이블의 effect.{ID}). 없으면 비운다.")]
        [SerializeField] private string plannedEffect;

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

        public SkillInfo Info => new SkillInfo(id);
        public SkillTarget Target => target;

        /// <summary>시전자가 서 있어야 하는 열 (포함).</summary>
        public int FirstUseRank => firstUseRank;
        public int LastUseRank => lastUseRank;

        /// <summary>닿는 적의 열 (포함). 적을 노리는 스킬에만 의미가 있다.</summary>
        public int FirstTargetRank => firstTargetRank;
        public int LastTargetRank => lastTargetRank;

        public int Accuracy => accuracy;

        /// <summary>한 발의 피해 (공격력 대비 %).</summary>
        public int DamagePercent => damagePercent;
        public int Hits => hits;

        public int MinHeal => minHeal;
        public int MaxHeal => Math.Max(minHeal, maxHeal);

        /// <summary>쓴 뒤 시전자가 한 열 물러난다.</summary>
        public bool RetreatsAfterUse => retreatsAfterUse;

        /// <summary>맞은 대상을 한 열 뒤로 민다.</summary>
        public bool PushesTarget => pushesTarget;

        /// <summary>설명에는 있지만 3차 빌드에 들어가 아직 일어나지 않는 추가 효과의 ID (스트링 테이블의 effect.{ID}). 없으면 null.</summary>
        public string PlannedEffect => string.IsNullOrEmpty(plannedEffect) ? null : plannedEffect;

        public bool HasEffect => DamagePercent > 0 || MaxHeal > 0;

        public bool TargetsEnemies =>
            Target == SkillTarget.OneEnemy || Target == SkillTarget.AllEnemies || Target == SkillTarget.RandomEnemy;

        /// <summary>대상을 직접 골라야 하는지. 아니면 쓰는 즉시 대상이 정해진다.</summary>
        public bool NeedsTargetChoice => Target == SkillTarget.OneEnemy || Target == SkillTarget.OneAlly;

        public bool CanUseFrom(int rank) => rank >= FirstUseRank && rank <= LastUseRank;

        public bool Reaches(int enemyRank) => enemyRank >= FirstTargetRank && enemyRank <= LastTargetRank;
    }
}
