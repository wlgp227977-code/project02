using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Data;
using Unity.Scripting.LifecycleManagement;

namespace NotMyCompanion.Combat
{
    /// <summary>적의 종류. 전투를 시험하기 위한 역할이며 이름과 콘셉트는 미정이다.</summary>
    public enum EnemyKind
    {
        Melee,
        Defender,
        Ranged,
    }

    /// <summary>시험용 적의 능력치와 스킬, 무리 구성 (docs/combat-rules.md 7·8장, 임시값).</summary>
    [NoAutoStaticsCleanup] // 바뀌지 않는 표라서 초기화할 필요가 없다.
    public static class EnemyCatalog
    {
        private sealed class Definition
        {
            public string Name;
            public int Health;
            public CombatStats Stats;
            public CombatSkill[] Skills;
        }

        private static readonly Dictionary<EnemyKind, Definition> Definitions = new Dictionary<EnemyKind, Definition>
        {
            // 능력치: 속도, 최소~최대 공격력, 회피, 치명타, 방어율 / 스킬: 사용 위치, 대상 열, 명중, 피해%
            { EnemyKind.Melee, new Definition
            {
                Name = "Fighter",
                Health = 50,
                Stats = new CombatStats(4, 10, 16, 5, 5, 0),
                Skills = new[]
                {
                    CombatSkill.Attack(new SkillInfo("Slash", "Strike one enemy in ranks 1-2."), 1, 2, 1, 2, 85, 100),
                    CombatSkill.Attack(new SkillInfo("Lunge", "Lightly strike one enemy in ranks 1-3."), 1, 4, 1, 3, 75, 60),
                },
            } },
            { EnemyKind.Defender, new Definition
            {
                Name = "Defender",
                Health = 70,
                Stats = new CombatStats(2, 8, 12, 0, 5, 20),
                Skills = new[]
                {
                    CombatSkill.Attack(new SkillInfo("Smash", "Strike one enemy in ranks 1-2."), 1, 2, 1, 2, 85, 100),
                    CombatSkill.Attack(new SkillInfo("Shove", "Lightly strike one enemy in ranks 1-2."), 1, 4, 1, 2, 75, 70),
                },
            } },
            { EnemyKind.Ranged, new Definition
            {
                Name = "Shooter",
                Health = 35,
                Stats = new CombatStats(6, 9, 14, 10, 5, 0),
                Skills = new[]
                {
                    CombatSkill.Attack(new SkillInfo("Shoot", "Shoot one enemy in ranks 2-4."), 2, 4, 2, 4, 85, 100),
                    CombatSkill.Attack(new SkillInfo("Jab", "Lightly strike one enemy in ranks 1-2."), 1, 2, 1, 2, 80, 60),
                },
            } },
        };

        /// <summary>작은 무리. 1열부터 순서대로.</summary>
        public static readonly IReadOnlyList<EnemyKind> SmallGroup = new[] { EnemyKind.Melee, EnemyKind.Melee, EnemyKind.Ranged };

        /// <summary>큰 무리. 1열부터 순서대로.</summary>
        public static readonly IReadOnlyList<EnemyKind> LargeGroup =
            new[] { EnemyKind.Defender, EnemyKind.Melee, EnemyKind.Ranged, EnemyKind.Ranged };

        /// <summary>체력이 가득 찬 적을 새로 만든다.</summary>
        public static CombatUnit Create(EnemyKind kind) => Create(kind, Definitions[kind].Name);

        /// <summary>무리를 새로 만든다. 같은 종류가 여럿이면 이름 뒤에 번호를 붙인다 (Fighter 1, Fighter 2).</summary>
        public static List<CombatUnit> CreateGroup(IReadOnlyList<EnemyKind> kinds)
        {
            return kinds.Select((kind, index) =>
            {
                var name = Definitions[kind].Name;
                var number = kinds.Take(index + 1).Count(k => k == kind);
                return Create(kind, kinds.Count(k => k == kind) > 1 ? $"{name} {number}" : name);
            }).ToList();
        }

        private static CombatUnit Create(EnemyKind kind, string name)
        {
            var definition = Definitions[kind];
            return new CombatUnit(name, definition.Stats, definition.Skills, definition.Health, definition.Health, enemy: kind);
        }
    }
}
