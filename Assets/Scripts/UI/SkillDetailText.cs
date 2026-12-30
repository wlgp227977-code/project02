using System;
using System.Text;
using NotMyCompanion.Combat;
using NotMyCompanion.Core;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 스킬 설명 아래에 붙는 자세한 수치. 전투에서 쓰는 값(CombatSkill, CombatStats, CombatRules)으로 만들어서 에셋을 고치면 글도 따라 바뀐다.
    /// 글자는 스트링 테이블의 skill.detail.*에 있다.
    /// </summary>
    public static class SkillDetailText
    {
        private const string LabelColor = "#C9A46A";
        private const string BetterColor = "#9ED18C";
        private const string LabelIndent = "4.6em";

        /// <summary>전투 화면을 덜 가리게 줄인 글. 수치와 겹치는 설명 문장과 계산 설명은 빼고 짧은 수치를 한 줄에 두 개씩 놓는다.</summary>
        /// <param name="damageMultiplier">시전자에게 걸린 버프와 디버프로 주는 피해가 바뀐 배율.</param>
        /// <param name="accuracy">지금 불빛에서의 명중 (Battle.AccuracyOf).</param>
        public static string BuildCompact(CombatSkill skill, CombatStats stats, decimal damageMultiplier, int accuracy)
        {
            if (!skill.HasEffect) return skill.Info.Description;

            var text = new StringBuilder();
            var count = 0;
            Pair("use_from", Ranks(skill.FirstUseRank, skill.LastUseRank));
            Pair("target", Target(skill));
            if (skill.TargetsEnemies) Pair("accuracy", $"{accuracy}%");
            if (skill.DamagePercent > 0)
            {
                int Damage(decimal attack) => Battle.DamageOf(skill, attack, damageMultiplier);
                var range = Range(Damage(stats.MinAttack), Damage(stats.MaxAttack));
                Pair("damage", skill.Hits > 1 ? $"{range} × {skill.Hits}" : range);
                Pair("critical", $"{stats.Critical}%");
            }

            if (skill.DealsTokenDamage)
            {
                Pair("damage", Range(CombatRules.MinTokenDamage, CombatRules.MaxTokenDamage));
                Pair("critical", $"{stats.Critical}%");
            }

            if (skill.MaxHeal > 0) Pair("heal", Range(skill.MinHeal, skill.MaxHeal));
            if (skill.Stress != 0) Pair("stress", Signed(skill.Stress));
            Effects(text, skill);
            return text.ToString().TrimStart('\n');

            void Pair(string label, string value)
            {
                if (count++ % 2 == 0) Line(text, label, value);
                else text.Append($"<pos=9.5em><color={LabelColor}>{Get(label)}</color><pos=14.1em>{value}");
            }
        }

        /// <param name="damageMultiplier">시전자의 버프, 디버프, 장착 아이템으로 주는 피해가 바뀐 배율.</param>
        public static string Build(CombatSkill skill, CombatStats stats, decimal damageMultiplier)
        {
            var text = new StringBuilder();
            text.Append(skill.Info.Description);
            if (!skill.HasEffect) return text.ToString();

            Line(text, "use_from", Ranks(skill.FirstUseRank, skill.LastUseRank));
            Line(text, "target", Target(skill));
            if (skill.TargetsEnemies) Line(text, "accuracy", skill.AlwaysHits ? Get("always_hits") : Get("accuracy_value", ("chance", skill.Accuracy)));
            if (skill.DamagePercent > 0)
            {
                int Damage(decimal attack) => Battle.DamageOf(skill, attack, damageMultiplier);
                Line(text, "damage", Get(skill.Hits > 1 ? "damage_hits" : "damage_value",
                    ("range", Range(Damage(stats.MinAttack), Damage(stats.MaxAttack))), ("hits", skill.Hits)));
                Line(text, "critical", Get("critical_value", ("chance", stats.Critical),
                    ("damage", Damage(stats.MaxAttack * CombatRules.CriticalMultiplier))));
            }

            if (skill.DealsTokenDamage)
            {
                Line(text, "damage", Range(CombatRules.MinTokenDamage, CombatRules.MaxTokenDamage));
                Line(text, "critical", Get("critical_value", ("chance", stats.Critical), ("damage", CombatRules.CriticalTokenDamage)));
            }

            if (skill.MaxHeal > 0) Line(text, "heal", Get("heal_value", ("range", Range(skill.MinHeal, skill.MaxHeal))));
            if (skill.Stress != 0) Line(text, "stress", Signed(skill.Stress));
            Effects(text, skill);
            return text.ToString();
        }

        /// <summary>훈련소에서 보는 글. 설명과, 강화로 바뀌는 수치만 "지금 → 다음"으로 보여 준다.</summary>
        /// <param name="next">한 단계 더 강화한 스킬. 더 강화할 수 없으면 null이고 지금 수치만 보여 준다.</param>
        public static string BuildUpgrade(CombatSkill skill, CombatSkill next, CombatStats stats)
        {
            var text = new StringBuilder(skill.Info.Description);
            text.Append('\n');
            if (skill.TargetsEnemies && !skill.AlwaysHits) Change("accuracy", each => $"{each.Accuracy}%");
            if (skill.DamagePercent > 0) Change("damage", each =>
            {
                var range = Range(Battle.DamageOf(each, stats.MinAttack, stats.AttackMultiplier), Battle.DamageOf(each, stats.MaxAttack, stats.AttackMultiplier));
                return each.Hits > 1 ? $"{range} × {each.Hits}" : range;
            });
            if (skill.MaxHeal > 0) Change("heal", each => Range(each.MinHeal, each.MaxHeal));
            if (skill.Stress != 0 || (next != null && next.Stress != 0)) Change("stress", each => Signed(each.Stress));
            for (var i = 0; i < skill.Effects.Count; i++)
            {
                var index = i;
                var kind = skill.Effects[i].Kind;
                if (kind == StatusKind.DamageDealt || kind == StatusKind.DamageTaken)
                    Change(kind == StatusKind.DamageDealt ? "power_dealt" : "power_taken", each => $"{Signed(each.Effects[index].Power)}%");
                else if (skill.Effects[i].Chance < 100)
                    Change("chance", each => $"{each.Effects[index].Chance}%");
            }

            return text.ToString();

            void Change(string label, Func<CombatSkill, string> value)
            {
                var now = value(skill);
                var then = next == null ? now : value(next);
                text.Append($"\n<color={LabelColor}>{Get(label)}</color>  {now}");
                if (then != now) text.Append($" → <color={BetterColor}>{then}</color>");
            }
        }

        private static void Effects(StringBuilder text, CombatSkill skill)
        {
            if (skill.CuresStatus) Line(text, "effect", Get("cure"));
            foreach (var effect in skill.Effects) Line(text, "effect", Effect(skill, effect));
            if (skill.PushesTarget) Line(text, "effect", Get("push"));
            if (skill.RetreatsAfterUse) Line(text, "effect", Get("retreat"));
        }

        private static string Target(CombatSkill skill)
        {
            var ranks = ("ranks", (object)Ranks(skill.FirstTargetRank, skill.LastTargetRank));
            switch (skill.Target)
            {
                case SkillTarget.Self: return Get("target_self");
                case SkillTarget.OneAlly: return Get(skill.Applies(StatusKind.Covered) ? "target_other_ally" : "target_one_ally");
                case SkillTarget.AllAllies: return Get("target_all_allies");
                case SkillTarget.OneEnemy: return Get("target_one_enemy", ranks);
                case SkillTarget.AllEnemies: return Get("target_all_enemies", ranks);
                case SkillTarget.RandomEnemy: return Get("target_random_enemy", ranks);
                default: throw new ArgumentOutOfRangeException(nameof(skill));
            }
        }

        private static string Effect(CombatSkill skill, SkillEffect effect)
        {
            var turns = ("turns", (object)CombatRules.StatusTurns);
            switch (effect.Kind)
            {
                case StatusKind.Stun:
                    return Get("stun", ("chance", effect.Chance), ("bonus", CombatRules.CriticalStunBonus));
                case StatusKind.Bleeding:
                case StatusKind.Poison:
                    return Get("damage_over_time", ("effect", GameText.Get($"effect.{effect.Kind}")), ("chance", effect.Chance), turns,
                        ("damage", CombatRules.DamageOverTime), ("total", CombatRules.DamageOverTime * CombatRules.StatusTurns));
            }

            string text;
            switch (effect.Kind)
            {
                case StatusKind.DamageDealt: text = Get("damage_dealt", ("power", Signed(effect.Power)), turns); break;
                case StatusKind.DamageTaken: text = Get("damage_taken", ("power", Signed(effect.Power)), turns); break;
                case StatusKind.Taunt: text = Get("taunt", turns); break;
                case StatusKind.Covered: text = Get("covered"); break;
                case StatusKind.Stealth: text = Get("stealth"); break;
                default: throw new ArgumentOutOfRangeException(nameof(effect));
            }

            return effect.Chance < 100 ? Get("with_chance", ("effect", text), ("chance", effect.Chance)) : text;
        }

        private static string Ranks(int first, int last)
            => first == last ? Get("rank", ("rank", first)) : Get("ranks", ("first", first), ("last", last));

        private static string Range(int min, int max) => min == max ? min.ToString() : Get("range", ("min", min), ("max", max));

        private static string Signed(int value) => value > 0 ? $"+{value}" : value.ToString();

        private static void Line(StringBuilder text, string label, string value)
            => text.Append($"\n<color={LabelColor}>{Get(label)}</color><indent={LabelIndent}>{value}</indent>");

        private static string Get(string key, params (string name, object value)[] values) => GameText.Get($"skill.detail.{key}", values);
    }
}
