using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Core;
using UnityEngine;

namespace NotMyCompanion.Combat
{
    /// <summary>적의 종류. 전투를 시험하기 위한 역할이며 이름과 콘셉트는 미정이다. EnemyCombatData 에셋의 파일 이름으로도 쓰고, 무리 에셋에 번호로 저장되므로 새 값은 맨 뒤에 넣는다.</summary>
    public enum EnemyKind
    {
        Melee,
        Defender,
        Ranged,
    }

    /// <summary>시험용 적을 만든다 (docs/combat-rules.md 7장). 체력·능력치·스킬은 EnemyCombatData, 무리 구성은 EnemyGroupData 에셋에 있다.</summary>
    public static class EnemyCatalog
    {
        /// <summary>작은 무리. 1열부터 순서대로.</summary>
        public static IReadOnlyList<EnemyKind> SmallGroup => LoadGroup("Small");

        /// <summary>큰 무리. 1열부터 순서대로.</summary>
        public static IReadOnlyList<EnemyKind> LargeGroup => LoadGroup("Large");

        /// <summary>체력이 가득 찬 적을 새로 만든다.</summary>
        public static CombatUnit Create(EnemyKind kind) => Create(kind, NameOf(kind));

        /// <summary>무리를 새로 만든다. 같은 종류가 여럿이면 이름 뒤에 번호를 붙인다 (Fighter 1, Fighter 2).</summary>
        public static List<CombatUnit> CreateGroup(IReadOnlyList<EnemyKind> kinds)
        {
            return kinds.Select((kind, index) =>
            {
                var name = NameOf(kind);
                var number = kinds.Take(index + 1).Count(k => k == kind);
                return Create(kind, kinds.Count(k => k == kind) > 1 ? GameText.Get("enemy.numbered", ("name", name), ("number", number)) : name);
            }).ToList();
        }

        private static IReadOnlyList<EnemyKind> LoadGroup(string name)
        {
            var data = Resources.Load<EnemyGroupData>(EnemyGroupData.ResourceFolder + name);
            if (data == null) throw new InvalidOperationException($"적 무리 에셋이 없습니다: Resources/{EnemyGroupData.ResourceFolder}{name}");
            return data.Enemies;
        }

        private static string NameOf(EnemyKind kind) => GameText.Get($"enemy.{kind}");

        private static CombatUnit Create(EnemyKind kind, string name)
        {
            var data = Resources.Load<EnemyCombatData>(EnemyCombatData.ResourceFolder + kind);
            if (data == null) throw new InvalidOperationException($"적 데이터 에셋이 없습니다: Resources/{EnemyCombatData.ResourceFolder}{kind}");
            return new CombatUnit(name, data.Stats, data.Skills.ToArray(), data.Health, data.Health, enemy: kind);
        }
    }
}
