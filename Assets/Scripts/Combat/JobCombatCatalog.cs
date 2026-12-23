using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NotMyCompanion.Combat
{
    /// <summary>직업별 체력·능력치·스킬을 JobCombatData 에셋에서 가져온다.</summary>
    public static class JobCombatCatalog
    {
        /// <summary>에셋이 없는 직업은 체력과 능력치를 이 직업과 같게 둔다.</summary>
        private const string FallbackJob = "Monk";

        /// <summary>직업의 체력 칸 수. 한 칸의 체력은 GameRules.HealthPerCell이다.</summary>
        public static int GetHealthCells(string job) => FindOrFallback(job).HealthCells;

        public static CombatStats GetStats(string job) => FindOrFallback(job).Stats;

        /// <summary>직업의 스킬. 정해지지 않은 직업이면 빈 목록.</summary>
        public static IReadOnlyList<CombatSkill> GetSkills(string job)
        {
            var data = Find(job);
            return data != null ? data.Skills.ToArray() : Array.Empty<CombatSkill>();
        }

        private static JobCombatData Find(string job)
        {
            return string.IsNullOrEmpty(job) ? null : Resources.Load<JobCombatData>(JobCombatData.ResourceFolder + job);
        }

        private static JobCombatData FindOrFallback(string job)
        {
            var data = Find(job);
            if (data == null) data = Find(FallbackJob);
            if (data == null) throw new InvalidOperationException($"직업 데이터 에셋이 없습니다: Resources/{JobCombatData.ResourceFolder}{FallbackJob}");
            return data;
        }
    }
}
