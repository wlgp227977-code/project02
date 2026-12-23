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

        public BattleMemberResult(AdventurerData adventurer, int healthBefore, int healthAfter)
        {
            Adventurer = adventurer;
            HealthBefore = healthBefore;
            HealthAfter = healthAfter;
        }
    }

    /// <summary>끝난 전투의 결과를 보유 용병에게 옮긴다 (docs/combat-rules.md 4장).</summary>
    public static class BattleAftermath
    {
        /// <summary>
        /// 살아남은 용병의 체력을 옮기고, 사망한 용병은 보유 목록에서 뺀다. 편성한 열은 바꾸지 않는다.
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
                results.Add(new BattleMemberResult(adventurer, adventurer.health, unit.Health));
                adventurer.health = unit.Health;
                if (!unit.IsAlive) state.RemoveAdventurer(adventurer);
            }

            return results;
        }
    }
}
