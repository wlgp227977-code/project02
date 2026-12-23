using System.Collections.Generic;
using NotMyCompanion.Data;
using UnityEngine;

namespace NotMyCompanion.Combat
{
    /// <summary>
    /// 직업 하나의 체력·능력치·스킬 (docs/combat-rules.md 5·6장, 임시값).
    /// 위치: Assets/Resources/Combat/Jobs/{직업 ID}.asset. 파일 이름이 직업 ID(JobCatalog)와 같아야 한다.
    /// </summary>
    [CreateAssetMenu(fileName = "JobCombatData", menuName = "Not my Companion/Job Combat Data")]
    public class JobCombatData : ScriptableObject
    {
        public const string ResourceFolder = "Combat/Jobs/";

        [Tooltip("체력 칸 수. 한 칸은 체력 10이다 (10칸 = 최대 체력 100).")]
        [SerializeField, Min(1)] private int healthCells = 6;
        [SerializeField] private CombatStats stats = new CombatStats();
        [Tooltip("스킬 4개. 순서가 화면의 칸 순서다.")]
        [SerializeField] private CombatSkill[] skills = new CombatSkill[SkillCatalog.SkillsPerJob];

        public int HealthCells => healthCells;
        public CombatStats Stats => stats;
        public IReadOnlyList<CombatSkill> Skills => skills;
    }
}
