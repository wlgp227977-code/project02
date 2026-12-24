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
        /// </summary>
        public int Amount { get; internal set; }
        public bool IsCritical { get; internal set; }
        public int HealthAfter { get; internal set; }

        internal BattleEvent(BattleEventType type, CombatUnit unit = null)
        {
            Type = type;
            Unit = unit;
            if (unit != null) HealthAfter = unit.Health;
        }
    }
}
