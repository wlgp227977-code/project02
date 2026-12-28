using System.Collections.Generic;
using NotMyCompanion.Core;
using NotMyCompanion.Data;

namespace NotMyCompanion.Combat
{
    /// <summary>전투를 치른 용병 한 명의 결과. 결과 화면에 보여 준다.</summary>
    public sealed class BattleMemberResult
    {
        public readonly AdventurerData Adventurer;
        public readonly int HealthBefore;
        public readonly int HealthAfter;

        public bool Died => HealthAfter <= 0;

        /// <summary>정체를 드러낸 도플갱어가 살아서 파티를 떠났다.</summary>
        public readonly bool Vanished;

        public BattleMemberResult(AdventurerData adventurer, int healthBefore, int healthAfter, bool vanished)
        {
            Adventurer = adventurer;
            HealthBefore = healthBefore;
            HealthAfter = healthAfter;
            Vanished = vanished;
        }
    }

    /// <summary>끝난 전투의 결과를 보유 용병에게 옮긴다 (docs/combat-rules.md 4장).</summary>
    public static class BattleAftermath
    {
        /// <summary>
        /// 살아남은 용병의 체력, 스트레스, 붕괴를 옮기고, 사망한 용병과 정체를 드러낸 도플갱어는 보유 목록에서 뺀다. 편성한 열은 바꾸지 않는다.
        /// 승리·패배·도망 모두 같다. 전투에 나갔던 순서(1열부터)대로 결과를 돌려준다.
        /// </summary>
        public static List<BattleMemberResult> Apply(GameState state, Battle battle)
        {
            if (battle.Outcome == BattleOutcome.Ongoing)
                throw new System.InvalidOperationException("아직 끝나지 않은 전투입니다.");

            var results = new List<BattleMemberResult>();
            foreach (var unit in battle.Party)
            {
                var adventurer = unit.Adventurer;
                results.Add(new BattleMemberResult(adventurer, adventurer.health, unit.Health, unit.IsAlive && unit.IsRevealed));
                adventurer.health = unit.Health;
                adventurer.stress = unit.Stress;
                adventurer.isCollapsed = unit.IsCollapsed;
                if (!unit.IsAlive || unit.IsRevealed) state.RemoveAdventurer(adventurer);
            }

            return results;
        }
    }
}
