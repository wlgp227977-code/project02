using NotMyCompanion.Data;

namespace NotMyCompanion.Combat
{
    /// <summary>스킬이 누구에게 닿는지. '적'은 시전자의 상대편이다.</summary>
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
    /// 스킬 하나의 전투 수치. 피해도 회복도 없는 스킬은 효과가 3차 빌드에 들어가므로 아직 쓸 수 없다.
    /// </summary>
    public sealed class CombatSkill
    {
        public readonly SkillInfo Info;
        public readonly SkillTarget Target;

        /// <summary>시전자가 서 있어야 하는 열 (포함).</summary>
        public readonly int FirstUseRank;
        public readonly int LastUseRank;

        /// <summary>닿는 적의 열 (포함). 적을 노리는 스킬에만 의미가 있다.</summary>
        public int FirstTargetRank { get; private set; }
        public int LastTargetRank { get; private set; }

        public int Accuracy { get; private set; }

        /// <summary>한 발의 피해 (공격력 대비 %).</summary>
        public int DamagePercent { get; private set; }
        public int Hits { get; private set; } = 1;

        public int MinHeal { get; private set; }
        public int MaxHeal { get; private set; }

        /// <summary>쓴 뒤 시전자가 한 열 물러난다.</summary>
        public bool RetreatsAfterUse { get; private set; }

        /// <summary>맞은 대상을 한 열 뒤로 민다.</summary>
        public bool PushesTarget { get; private set; }

        /// <summary>설명에는 있지만 3차 빌드에 들어가 아직 일어나지 않는 추가 효과의 ID (스트링 테이블의 effect.{ID}). 없으면 null.</summary>
        public string PlannedEffect { get; private set; }

        public bool HasEffect => DamagePercent > 0 || MaxHeal > 0;

        public bool TargetsEnemies =>
            Target == SkillTarget.OneEnemy || Target == SkillTarget.AllEnemies || Target == SkillTarget.RandomEnemy;

        /// <summary>대상을 직접 골라야 하는지. 아니면 쓰는 즉시 대상이 정해진다.</summary>
        public bool NeedsTargetChoice => Target == SkillTarget.OneEnemy || Target == SkillTarget.OneAlly;

        private CombatSkill(SkillInfo info, SkillTarget target, int firstUseRank, int lastUseRank)
        {
            Info = info;
            Target = target;
            FirstUseRank = firstUseRank;
            LastUseRank = lastUseRank;
        }

        public static CombatSkill Attack(SkillInfo info, int firstUseRank, int lastUseRank, int firstTargetRank, int lastTargetRank,
            int accuracy, int damagePercent, SkillTarget target = SkillTarget.OneEnemy, int hits = 1,
            bool retreats = false, bool pushes = false, string planned = null)
        {
            return new CombatSkill(info, target, firstUseRank, lastUseRank)
            {
                FirstTargetRank = firstTargetRank,
                LastTargetRank = lastTargetRank,
                Accuracy = accuracy,
                DamagePercent = damagePercent,
                Hits = hits,
                RetreatsAfterUse = retreats,
                PushesTarget = pushes,
                PlannedEffect = planned,
            };
        }

        public static CombatSkill Heal(SkillInfo info, int firstUseRank, int lastUseRank, SkillTarget target, int minHeal, int maxHeal)
        {
            return new CombatSkill(info, target, firstUseRank, lastUseRank) { MinHeal = minHeal, MaxHeal = maxHeal };
        }

        /// <summary>효과가 3차 빌드에 들어가는 스킬. 쓸 수 없다.</summary>
        public static CombatSkill NotYet(SkillInfo info, int firstUseRank, int lastUseRank, SkillTarget target)
        {
            return new CombatSkill(info, target, firstUseRank, lastUseRank);
        }

        public bool CanUseFrom(int rank) => rank >= FirstUseRank && rank <= LastUseRank;

        public bool Reaches(int enemyRank) => enemyRank >= FirstTargetRank && enemyRank <= LastTargetRank;
    }
}
