using System.Collections.Generic;
using System.Linq;

namespace NotMyCompanion.Combat
{
    public enum BattleOutcome
    {
        Ongoing,
        Victory,
        Defeat,
        Escaped,
    }

    public enum BattleEventType
    {
        SkillUsed,
        Missed,
        Damaged,
        Healed,

        /// <summary>피해 없이 스트레스만 주는 스킬에 맞았다. 도플갱어처럼 스트레스가 오르지 않아도 알린다. 실제로 오른 양은 StressChanged로 따로 알린다.</summary>
        Frightened,

        /// <summary>Unit이 죽었다. 뒤에 있던 인원은 한 칸씩 앞으로 당겨진다.</summary>
        Died,

        /// <summary>Unit과 Other가 자리를 바꿨다.</summary>
        Swapped,

        /// <summary>동료가 다친 것을 보고 도플갱어 Unit이 배고파한다.</summary>
        Hungered,

        /// <summary>도플갱어 Unit이 정체를 드러냈다.</summary>
        Revealed,

        /// <summary>도망치거나 패배했을 때 정체를 드러낸 도플갱어 Unit이 파티를 떠났다.</summary>
        Vanished,

        /// <summary>Unit에게 Status가 걸렸다.</summary>
        StatusApplied,

        /// <summary>Unit이 기절을 버텨 냈다.</summary>
        StunResisted,

        /// <summary>Unit이 면역이라 출혈에 걸리지 않았다.</summary>
        Immune,

        /// <summary>출혈이나 독(Status)으로 Unit이 차례를 시작하며 피해를 받았다.</summary>
        StatusDamaged,

        /// <summary>Unit의 기절, 출혈, 독, 디버프가 사라졌다. 붕대와 해독제는 출혈이나 독만 없앤다.</summary>
        Cured,

        /// <summary>기절한 Unit이 차례를 쉬었다.</summary>
        TurnSkipped,

        /// <summary>보스 Unit이 페이즈 2가 되어 스킬이 바뀌고 기절, 출혈, 독, 디버프가 사라졌다.</summary>
        PhaseChanged,

        /// <summary>용병 Unit이 산 채로 묻혀 파티에서 빠지고, 적 1열에 무덤 Other가 생겼다.</summary>
        Buried,

        /// <summary>묻힌 용병 Unit이 무덤 Other 안에서 피해를 받았다.</summary>
        BurialDamaged,

        /// <summary>무덤 Unit에 묻힌 용병이 죽어, 그 자리에 해골 병사 Other가 섰다.</summary>
        Risen,

        /// <summary>무덤 Other가 부서지거나 보스가 죽어 무너져서 용병 Unit이 파티의 1열로 돌아왔다.</summary>
        Unburied,

        /// <summary>보스 Unit이 부하를 부른다. 이어서 온 부하마다 Joined가 온다.</summary>
        Summoned,

        /// <summary>부하 Unit이 적의 맨 뒤 열에 섰다.</summary>
        Joined,

        /// <summary>파티가 도망쳐 무덤에 남은 용병 Unit이 죽었다.</summary>
        LeftBehind,

        /// <summary>Unit을 향한 공격을 Other가 대신 받는다. 이어지는 결과는 Other에게 일어난다.</summary>
        Covered,

        /// <summary>Unit의 스트레스가 Amount만큼 바뀌었다. 줄었으면 음수다.</summary>
        StressChanged,

        /// <summary>스트레스가 최대가 된 Unit이 붕괴했다.</summary>
        Collapsed,

        /// <summary>스트레스가 최대가 된 Unit이 각성했다. 스트레스는 이미 내려간 값이다.</summary>
        Awakened,

        /// <summary>스트레스가 충분히 내려가 Unit의 붕괴가 풀렸다.</summary>
        Calmed,

        /// <summary>붕괴한 Unit이 행동을 거부하고 차례를 넘겼다.</summary>
        Refused,

        /// <summary>붕괴한 Unit이 멋대로 자리를 옮긴다. 이어서 Swapped가 온다.</summary>
        Wandered,

        /// <summary>붕괴한 Unit이 동료 Other를 도플갱어라고 몰아세웠다.</summary>
        Accused,
        Passed,
        FleeFailed,
        Fled,
        RoundStarted,
        Ended,
    }

    /// <summary>
    /// 행동의 결과로 일어난 일 하나. 화면은 일어난 순서대로 보여 준다.
    /// 규칙은 행동 전체를 한 번에 계산하므로, 그 순간의 체력은 HealthAfter로 본다.
    /// </summary>
    public sealed class BattleEvent
    {
        public readonly BattleEventType Type;

        /// <summary>일을 겪은 쪽 (SkillUsed, Passed, FleeFailed, Fled는 행동한 쪽).</summary>
        public readonly CombatUnit Unit;
        public CombatUnit Other { get; internal set; }
        public CombatSkill Skill { get; internal set; }

        /// <summary>
        /// 피해량 또는 회복량. 남은 체력을 넘는 피해는 그대로 담고, 회복은 실제로 회복한 양을 담는다.
        /// StressChanged와 Buried에서는 Unit의 스트레스가 실제로 바뀐 양이다.
        /// </summary>
        public int Amount { get; internal set; }
        public bool IsCritical { get; internal set; }
        public int HealthAfter { get; internal set; }

        /// <summary>이 일이 일어난 직후 Unit의 스트레스.</summary>
        public int StressAfter { get; }
        public CombatStatus Status { get; internal set; }

        /// <summary>이 일이 일어난 직후 Unit에게 걸려 있던 효과. HealthAfter처럼 그 순간의 값이다.</summary>
        public IReadOnlyList<CombatStatus> StatusesAfter { get; }

        internal BattleEvent(BattleEventType type, CombatUnit unit = null)
        {
            Type = type;
            Unit = unit;
            if (unit == null) return;
            HealthAfter = unit.Health;
            StressAfter = unit.Stress;
            StatusesAfter = unit.Statuses.ToArray();
        }
    }
}
