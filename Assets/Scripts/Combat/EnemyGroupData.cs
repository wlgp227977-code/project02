using System;
using System.Collections.Generic;
using UnityEngine;

namespace NotMyCompanion.Combat
{
    /// <summary>
    /// 전투에 나오는 적 무리 하나의 구성 (docs/dungeon-structure.md, 임시값).
    /// 위치: Assets/Resources/Combat/Groups/{이름}.asset. 이름은 EnemyCatalog에서 쓴다.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyGroupData", menuName = "Not my Companion/Enemy Group Data")]
    public class EnemyGroupData : ScriptableObject
    {
        public const string ResourceFolder = "Combat/Groups/";

        /// <summary>한쪽이 설 수 있는 열의 수.</summary>
        public const int MaxSize = 4;

        [Tooltip("나오는 적. 위에서부터 1열(최전방)이며 1~4마리까지 넣을 수 있다. 2열을 차지하는 보스는 둘로 센다.")]
        [SerializeField] private EnemyKind[] enemies = new EnemyKind[1];

        public IReadOnlyList<EnemyKind> Enemies => enemies;

        private void OnValidate()
        {
            // 적이 없거나 열보다 많으면 전투를 할 수 없다.
            if (enemies == null || enemies.Length < 1 || enemies.Length > MaxSize)
                Array.Resize(ref enemies, Mathf.Clamp(enemies?.Length ?? 0, 1, MaxSize));
        }
    }
}
