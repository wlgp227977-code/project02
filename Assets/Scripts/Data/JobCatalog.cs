using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace NotMyCompanion.Data
{
    /// <summary>
    /// 직업과 분류, 분류별로 주로 서는 열 (기획서 2.3 표).
    /// 열은 1(최전방)~4(최후방)이다.
    /// </summary>
    [NoAutoStaticsCleanup] // 바뀌지 않는 직업 표라서 초기화할 필요가 없다.
    public static class JobCatalog
    {
        private static readonly Dictionary<string, MercenaryRole> RoleByJob = new Dictionary<string, MercenaryRole>
        {
            { "Shieldbearer", MercenaryRole.Tank },
            { "Spearman", MercenaryRole.Tank },
            { "Swordsman", MercenaryRole.MeleeDealer },
            { "Axeman", MercenaryRole.MeleeDealer },
            { "Archer", MercenaryRole.SubDealer },
            { "Crossbowman", MercenaryRole.SubDealer },
            { "Scout", MercenaryRole.SubDealer },
            { "Herbalist", MercenaryRole.Healer },
            { "Monk", MercenaryRole.Healer },
        };

        public static IEnumerable<string> Jobs => RoleByJob.Keys;

        public static MercenaryRole GetRole(string job)
        {
            return job != null && RoleByJob.TryGetValue(job, out var role) ? role : MercenaryRole.Unknown;
        }

        /// <summary>분류가 주로 서는 열의 범위 (포함).</summary>
        public static (int first, int last) GetPreferredRanks(MercenaryRole role)
        {
            switch (role)
            {
                case MercenaryRole.Tank:
                case MercenaryRole.MeleeDealer:
                    return (1, 2);
                case MercenaryRole.SubDealer:
                    return (2, 4);
                case MercenaryRole.Healer:
                    return (4, 4);
                default:
                    return (1, 4);
            }
        }

        /// <summary>분류별 체력 칸 수. 한 칸의 체력은 GameRules.HealthPerCell이다.</summary>
        public static int GetHealthCells(MercenaryRole role)
        {
            switch (role)
            {
                case MercenaryRole.Tank: return 10;
                case MercenaryRole.MeleeDealer: return 8;
                default: return 6;
            }
        }

        /// <summary>
        /// 적합한 열을 4칸 표시로 나타낸다. 오른쪽 칸이 1열(최전방)이고 ●가 적합한 열이다.
        /// 예: 1~2열 적합 → "○○●●"
        /// </summary>
        public static string RankPattern(MercenaryRole role)
        {
            var (first, last) = GetPreferredRanks(role);
            var chars = new char[4];
            for (var rank = 4; rank >= 1; rank--)
                chars[4 - rank] = rank >= first && rank <= last ? '●' : '○';
            return new string(chars);
        }

        public static string Label(MercenaryRole role)
        {
            switch (role)
            {
                case MercenaryRole.Tank: return "Tank";
                case MercenaryRole.MeleeDealer: return "Melee DPS";
                case MercenaryRole.SubDealer: return "Support DPS";
                case MercenaryRole.Healer: return "Healer";
                default: return "No role";
            }
        }

        public static string Label(AdventurerCondition condition)
        {
            switch (condition)
            {
                case AdventurerCondition.Injured: return "Injured";
                case AdventurerCondition.Dead: return "Dead";
                default: return "Healthy";
            }
        }
    }
}
