using System.Collections.Generic;
using UnityEngine;

namespace NotMyCompanion.Combat
{
    /// <summary>
    /// 적 한 종류의 체력·능력치·스킬 (docs/combat-rules.md 7장, 임시값).
    /// 위치: Assets/Resources/Combat/Enemies/{EnemyKind}.asset. 파일 이름이 EnemyKind와 같아야 한다.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyCombatData", menuName = "Not my Companion/Enemy Combat Data")]
    public class EnemyCombatData : ScriptableObject
    {
        public const string ResourceFolder = "Combat/Enemies/";

        [Tooltip("최대 체력")]
        [SerializeField, Min(1)] private int health = 50;
        [SerializeField] private CombatStats stats = new CombatStats();
        [SerializeField] private CombatSkill[] skills = new CombatSkill[0];

        public int Health => health;
        public CombatStats Stats => stats;
        public IReadOnlyList<CombatSkill> Skills => skills;
    }
}
