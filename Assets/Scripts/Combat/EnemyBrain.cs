using System;
using System.Collections.Generic;
using System.Linq;

namespace NotMyCompanion.Combat
{
    /// <summary>
    /// 적의 행동 (docs/combat-rules.md 7장): 지금 쓸 수 있는 스킬과 대상 조합 중 하나를 무작위로 고른다.
    /// 도발한 용병을 노릴 수 있는 스킬이 있으면 그중에서만 고른다 (4.4).
    /// 회복 스킬은 다친 동료에게만 쓴다. 숨을 수 있으면 정해진 확률로 먼저 숨고, 이미 숨어 있으면 다시 숨지 않는다.
    /// 용병을 묻거나 부하를 부를 수 있는 보스는 그것부터 한다 (docs/stage-themes.md 2.2, 3.4).
    /// 쓸 스킬이 없으면 앞으로 한 칸 옮기고, 맨 앞이면 넘긴다.
    /// </summary>
    public static class EnemyBrain
    {
        /// <summary>숨을 수 있는 적이 다른 행동 대신 숨을 확률 (%, 임시값).</summary>
        private const int HideChance = 50;

        /// <summary>지금 차례인 적의 행동을 하나 실행한다.</summary>
        public static IReadOnlyList<BattleEvent> TakeTurn(Battle battle, Random rng)
        {
            var enemy = battle.Current;
            if (enemy == null || battle.IsAlly(enemy)) throw new InvalidOperationException("적의 차례가 아닙니다.");

            if (battle.CanBury(enemy)) return battle.TakeBurialTurn();
            if (battle.CanSummon(enemy)) return battle.TakeSummonTurn();

            var options = new List<(CombatSkill skill, CombatUnit target)>();
            CombatSkill hiding = null;
            var tauntedOptions = new List<(CombatSkill skill, CombatUnit target)>();
            foreach (var skill in enemy.Skills)
            {
                var targets = battle.GetTargets(enemy, skill);
                if (skill.Applies(StatusKind.Stealth))
                {
                    if (!enemy.IsStealthed && targets.Count > 0) hiding = skill;
                    continue;
                }

                if (skill.MaxHeal > 0) targets = targets.Where(target => target.Health < target.MaxHealth).ToArray();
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
            else if (hiding != null && (options.Count == 0 || rng.Next(100) < HideChance)) return battle.UseSkill(hiding);

            if (options.Count > 0)
            {
                var (skill, target) = options[rng.Next(options.Count)];
                return battle.UseSkill(skill, target);
            }

            return battle.CanMove(enemy, -1) ? battle.Move(-1) : battle.Pass();
        }
    }
}
