using System;
using System.Collections.Generic;
using System.Text;
using NotMyCompanion.Core;
using NotMyCompanion.Data;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 용병 상세 창 왼쪽의 글: 직업, 자리, 체력, 스트레스와 장착 아이템까지 더한 능력치.
    /// 장착 아이템이 올린 수치는 초록, 내린 수치는 빨강이다. 장착할 것을 미리 보는 중이면 "지금 → 다음"으로 보여 준다.
    /// </summary>
    public static class MemberStatsText
    {
        private const string LabelColor = "#C9A46A";
        private const string BetterColor = "#9ED18C";
        private const string WorseColor = "#EE7361";

        // 글자 크기에 대한 비율. 왼쪽 줄에는 이름이 긴 능력치를 둔다.
        private const string LeftValue = "6.2em";
        private const string RightLabel = "10.4em";
        private const string RightValue = "15em";

        /// <param name="preview">장착한 것이 이렇게 바뀌면 어떻게 되는지 함께 보여 준다. 바뀔 것이 없으면 null.</param>
        public static string Build(AdventurerData member, IReadOnlyList<EquipmentItem> preview)
        {
            var role = JobCatalog.GetRole(member.displayIdentity.job);
            var bare = new EquipmentBonus(Array.Empty<EquipmentItem>());
            var worn = member.Bonus;
            var next = preview == null ? worn : new EquipmentBonus(preview);
            var (bareStats, stats, nextStats) = (member.StatsWith(bare), member.StatsWith(worn), member.StatsWith(next));

            var text = new StringBuilder();
            Left("identity.job", $"{member.displayIdentity.JobText} · {JobCatalog.Label(role)}");
            // 오른쪽 칸이 1열, ●가 적합한 열
            Left("camp.detail.ranks", JobCatalog.RankPattern(role));
            Left("camp.detail.location", RosterRow.PlaceText(member));
            Left("camp.detail.health", Health());
            Left("camp.detail.stress", RosterRow.StressText(member));
            Left("stat.attack", Attack());
            Left("stat.stun_resistance", Percent(bareStats.StunResistance, stats.StunResistance, nextStats.StunResistance));
            Right("stat.speed", Change(bareStats.Speed, stats.Speed, nextStats.Speed));
            Left("stat.stress_resistance", Percent(0, worn[EquipmentStat.StressReduction], next[EquipmentStat.StressReduction]));
            Right("stat.dodge", Percent(bareStats.Dodge, stats.Dodge, nextStats.Dodge));
            Left("stat.stun_chance", Bonus(EquipmentStat.StunChance));
            Right("stat.critical", Percent(bareStats.Critical, stats.Critical, nextStats.Critical));
            Left("stat.healing", Bonus(EquipmentStat.Healing));
            Right("stat.protection", Percent(bareStats.Protection, stats.Protection, nextStats.Protection));
            Left("stat.camp_rest", Change(GameRules.CampStressRelief, GameRules.CampStressRelief + worn[EquipmentStat.CampRest],
                GameRules.CampStressRelief + next[EquipmentStat.CampRest]));
            Right("stat.accuracy", Bonus(EquipmentStat.Accuracy));
            return text.ToString();

            void Left(string label, string value)
            {
                if (text.Length > 0) text.Append('\n');
                text.Append($"<color={LabelColor}>{GameText.Get(label)}</color><pos={LeftValue}>{value}");
            }

            void Right(string label, string value)
                => text.Append($"<pos={RightLabel}><color={LabelColor}>{GameText.Get(label)}</color><pos={RightValue}>{value}");

            string Health()
            {
                var now = RosterRow.HealthText(member);
                var max = member.MaxHealthWith(next);
                var change = max - member.MaxHealth;
                return change == 0 ? now : $"{now}→{Colored($"{Math.Max(1, member.health + change)}/{max}", change)}";
            }

            string Attack()
            {
                var (before, now, then) = (stats.AttackMultiplier - bareStats.AttackMultiplier, stats.AttackRange, nextStats.AttackRange);
                var change = nextStats.AttackMultiplier - stats.AttackMultiplier;
                return change == 0 ? Colored(Range(now), Math.Sign(before)) : $"{Range(now)}→{Colored(Range(then), Math.Sign(change))}";
            }

            // 스킬마다 다른 수치에 더해지는 양
            string Bonus(EquipmentStat stat) => Percent(0, worn[stat], next[stat], "+0;-0;+0");
        }

        private static string Percent(int bare, int now, int next, string format = "0") => Change(bare, now, next, format, "%");

        private static string Change(int bare, int now, int next, string format = "0", string unit = "")
            => now == next ? Colored(now.ToString(format) + unit, now - bare)
                : $"{now.ToString(format)}→{Colored(next.ToString(format) + unit, next - now)}";

        private static string Range((int min, int max) range) => $"{range.min}-{range.max}";

        private static string Colored(string value, int change)
            => change == 0 ? value : $"<color={(change > 0 ? BetterColor : WorseColor)}>{value}</color>";
    }
}
