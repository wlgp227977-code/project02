using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Core;
using UnityEngine;

namespace NotMyCompanion.Combat
{
    /// <summary>적의 종류. 테마는 docs/stage-themes.md를 본다. EnemyCombatData 에셋의 파일 이름으로도 쓰고, 무리 에셋에 번호로 저장되므로 새 값은 맨 뒤에 넣는다.</summary>
    public enum EnemyKind
    {
        SkeletonSoldier,
        CoffinBearer,
        SkeletonArcher,

        /// <summary>스테이지 1의 보스, 무덤 파는 자.</summary>
        Gravedigger,

        /// <summary>용병이 산 채로 묻힌 무덤. 행동하지 않는다. 무리에 직접 넣지 않는다.</summary>
        Grave,

        /// <summary>피해는 약하지만 스트레스를 올리는 망령.</summary>
        Wraith,

        // 스테이지 2: 숲속 도적단

        /// <summary>뒤에서 독침을 쏘는 독침 사수.</summary>
        DartShooter,

        /// <summary>앞을 막고 기절시키는 철퇴 돼지.</summary>
        MaceBrute,

        /// <summary>숨었다가 뒷열까지 찌르는 은신 도적.</summary>
        StealthBandit,

        /// <summary>도적을 회복시키고 용병을 저주하는 사이비 샤먼.</summary>
        FakeShaman,

        /// <summary>스테이지 2의 보스, 도적 두목.</summary>
        BanditChief,
    }

    /// <summary>적을 만든다 (docs/combat-rules.md 7장). 체력·능력치·스킬은 EnemyCombatData, 무리 구성은 EnemyGroupData 에셋에 있다.</summary>
    public static class EnemyCatalog
    {
        /// <summary>체력이 가득 찬 적을 새로 만든다.</summary>
        public static CombatUnit Create(EnemyKind kind) => Create(kind, () => NameOf(kind));

        /// <summary>무리를 새로 만든다. 같은 종류가 여럿이면 이름 뒤에 번호를 붙인다 (Skeleton Soldier 1, Skeleton Soldier 2).</summary>
        public static List<CombatUnit> CreateGroup(IReadOnlyList<EnemyKind> kinds)
        {
            var group = kinds.Select((kind, index) =>
            {
                var number = kinds.Take(index + 1).Count(k => k == kind);
                if (kinds.Count(k => k == kind) == 1) return Create(kind);
                return CreateNumbered(kind, number);
            }).ToList();
            if (group.Sum(unit => unit.Size) > EnemyGroupData.MaxSize)
                throw new InvalidOperationException($"적 무리가 {EnemyGroupData.MaxSize}열을 넘습니다: {string.Join(", ", kinds)}");
            return group;
        }

        /// <summary>이름 뒤에 번호가 붙은 적 하나를 만든다.</summary>
        internal static CombatUnit CreateNumbered(EnemyKind kind, int number)
            => Create(kind, () => GameText.Get("enemy.numbered", ("name", NameOf(kind)), ("number", number)));

        /// <summary>용병을 묻은 무덤을 만든다.</summary>
        /// <param name="damagePercent">묻힌 용병이 라운드마다 받는 피해 (최대 체력 대비 %).</param>
        internal static CombatUnit CreateGrave(CombatUnit buried, int damagePercent, int round)
        {
            var grave = Create(EnemyKind.Grave, () => GameText.Get("enemy.grave_of", ("name", buried.Name)));
            grave.Buried = buried;
            grave.BurialDamagePercent = damagePercent;
            grave.BurialRound = round;
            return grave;
        }

        /// <summary>무덤 안에서 죽은 용병이 일어난 해골 병사를 만든다.</summary>
        internal static CombatUnit CreateRisen(CombatUnit dead)
            => Create(EnemyKind.SkeletonSoldier, () => GameText.Get("enemy.risen", ("name", dead.Name)));

        /// <summary>무리의 구성. 1열부터 순서대로.</summary>
        /// <param name="name">EnemyGroupData 에셋의 이름. 스테이지마다 Stage에 정해 둔다.</param>
        public static IReadOnlyList<EnemyKind> LoadGroup(string name)
        {
            var data = Resources.Load<EnemyGroupData>(EnemyGroupData.ResourceFolder + name);
            if (data == null) throw new InvalidOperationException($"적 무리 에셋이 없습니다: Resources/{EnemyGroupData.ResourceFolder}{name}");
            return data.Enemies;
        }

        /// <summary>스테이지의 보스. 보스 무리에서 페이즈 2가 있는 적이다.</summary>
        public static EnemyKind BossOf(Stage stage) => LoadGroup(stage.BossGroup).First(kind => LoadData(kind).PhaseTwoSkills.Count > 0);

        public static string NameOf(EnemyKind kind) => GameText.Get($"enemy.{kind}");

        private static CombatUnit Create(EnemyKind kind, Func<string> name)
        {
            var data = LoadData(kind);
            return new CombatUnit(name, data.Stats, data.Skills.ToArray(), data.Health, data.Health, enemy: kind,
                phaseTwoHealthPercent: data.PhaseTwoHealthPercent, phaseTwoSkills: data.PhaseTwoSkills.ToArray(), size: data.Size)
            {
                BurialDamagePercent = data.BurialDamagePercent,
                SummonCount = data.SummonCount,
                SummonedKind = data.SummonedKind,
                SummonInterval = data.SummonInterval,
                Gold = data.Gold,
            };
        }

        private static EnemyCombatData LoadData(EnemyKind kind)
        {
            var data = Resources.Load<EnemyCombatData>(EnemyCombatData.ResourceFolder + kind);
            if (data == null) throw new InvalidOperationException($"적 데이터 에셋이 없습니다: Resources/{EnemyCombatData.ResourceFolder}{kind}");
            return data;
        }
    }
}
