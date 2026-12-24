using System;
using System.Collections.Generic;
using System.Linq;

namespace NotMyCompanion.Combat
{
    /// <summary>
    /// 적의 행동 (docs/combat-rules.md 7장): 지금 쓸 수 있는 스킬과 대상 조합 중 하나를 무작위로 고른다.
    /// 도발한 용병을 노릴 수 있는 스킬이 있으면 그중에서만 고른다 (4.4).
    /// 용병을 묻을 수 있는 보스는 그것부터 한다 (docs/stage-themes.md 2.2).
    /// 쓸 스킬이 없으면 앞으로 한 칸 옮기고, 맨 앞이면 넘긴다.
    /// </summary>
    public static class EnemyBrain
    {
        /// <summary>지금 차례인 적의 행동을 하나 실행한다.</summary>
        public static IReadOnlyList<BattleEvent> TakeTurn(Battle battle, Random rng)
        {
            var enemy = battle.Current;
            if (enemy == null || battle.IsAlly(enemy)) throw new InvalidOperationException("적의 차례가 아닙니다.");

            if (battle.CanBury(enemy)) return battle.TakeBurialTurn();

            var options = new List<(CombatSkill skill, CombatUnit target)>();
            var tauntedOptions = new List<(CombatSkill skill, CombatUnit target)>();
            foreach (var skill in enemy.Skills)
            {
                var targets = battle.GetTargets(enemy, skill);
                var list = targets.Any(target => target.IsTaunting) ? tauntedOptions : options;
                if (skill.NeedsTargetChoice)
                {
                    foreach (var target in targets) list.Add((skill, target));
                }
                else if (targets.Count > 0)
                {
                    list.Add((skill, null));
                }
            }

            if (tauntedOptions.Count > 0) options = tauntedOptions;

            if (options.Count > 0)
            {
                var (skill, target) = options[rng.Next(options.Count)];
                return battle.UseSkill(skill, target);
            }

            return battle.CanMove(enemy, -1) ? battle.Move(-1) : battle.Pass();
        }
    }
}
