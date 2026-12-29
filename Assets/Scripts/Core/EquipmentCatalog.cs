using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Data;
using Unity.Scripting.LifecycleManagement;

namespace NotMyCompanion.Core
{
    /// <summary>장착 아이템의 목록과 이름, 효과, 등급별 가격과 확률.</summary>
    public static class EquipmentCatalog
    {
        [NoAutoStaticsCleanup]
        public static readonly IReadOnlyList<EquipmentKind> Kinds = (EquipmentKind[])Enum.GetValues(typeof(EquipmentKind));

        [NoAutoStaticsCleanup]
        public static readonly IReadOnlyList<EquipmentRarity> Rarities = (EquipmentRarity[])Enum.GetValues(typeof(EquipmentRarity));

        /// <summary>종류마다의 아이템 ID (임시). 저장에 쓰이므로 바꾸지 않는다.</summary>
        [NoAutoStaticsCleanup]
        private static readonly string[][] Ids =
        {
            new[] { "Longsword", "BattleAxe", "Shortbow", "Mace", "Dagger", "Staff" },
            new[] { "LeatherArmor", "ChainMail", "PlateArmor", "Gambeson", "Robe", "Cloak" },
            new[] { "SilverRing", "Amulet", "BoneCharm", "Brooch", "Rosary", "PocketWatch" },
        };

        /// <summary>아이템마다 바꾸는 수치 하나와 등급마다의 양 (노말부터 유물까지), 등급과 관계없는 단점 (임시값, docs/equipment.md 3장).</summary>
        [NoAutoStaticsCleanup]
        private static readonly Dictionary<string, (EquipmentStat stat, int[] amounts, EquipmentEffect? drawback)> Effects =
            new Dictionary<string, (EquipmentStat, int[], EquipmentEffect?)>
            {
                { "Longsword", (EquipmentStat.Attack, new[] { 5, 8, 12, 16, 20 }, null) },
                { "BattleAxe", (EquipmentStat.Attack, new[] { 8, 12, 17, 23, 30 }, new EquipmentEffect(EquipmentStat.Accuracy, -5)) },
                { "Shortbow", (EquipmentStat.Accuracy, new[] { 3, 5, 7, 9, 12 }, null) },
                { "Mace", (EquipmentStat.StunChance, new[] { 5, 8, 12, 16, 20 }, null) },
                { "Dagger", (EquipmentStat.Critical, new[] { 3, 5, 7, 10, 13 }, null) },
                { "Staff", (EquipmentStat.Healing, new[] { 10, 15, 20, 30, 40 }, null) },
                { "LeatherArmor", (EquipmentStat.Dodge, new[] { 2, 3, 5, 7, 9 }, null) },
                { "ChainMail", (EquipmentStat.Protection, new[] { 3, 5, 7, 10, 13 }, null) },
                { "PlateArmor", (EquipmentStat.Protection, new[] { 5, 8, 12, 16, 20 }, new EquipmentEffect(EquipmentStat.Speed, -2)) },
                { "Gambeson", (EquipmentStat.MaxHealth, new[] { 5, 8, 12, 16, 20 }, null) },
                { "Robe", (EquipmentStat.StressReduction, new[] { 5, 8, 12, 16, 20 }, null) },
                { "Cloak", (EquipmentStat.Speed, new[] { 1, 2, 3, 4, 5 }, null) },
                { "SilverRing", (EquipmentStat.Critical, new[] { 2, 3, 4, 6, 8 }, null) },
                { "Amulet", (EquipmentStat.StunResistance, new[] { 5, 10, 15, 20, 30 }, null) },
                { "BoneCharm", (EquipmentStat.Attack, new[] { 2, 4, 6, 8, 10 }, null) },
                { "Brooch", (EquipmentStat.Dodge, new[] { 1, 2, 3, 4, 6 }, null) },
                { "Rosary", (EquipmentStat.StressReduction, new[] { 3, 5, 8, 11, 15 }, null) },
                { "PocketWatch", (EquipmentStat.CampRest, new[] { 5, 8, 12, 16, 20 }, null) },
            };

        /// <summary>아이템의 효과. 단점이 있으면 뒤에 온다.</summary>
        public static IEnumerable<EquipmentEffect> EffectsOf(EquipmentItem item)
        {
            var (stat, amounts, drawback) = Effects[item.id];
            yield return new EquipmentEffect(stat, amounts[(int)item.rarity]);
            if (drawback.HasValue) yield return drawback.Value;
        }

        /// <summary>용병 한 명이 그 종류를 장착할 수 있는 개수.</summary>
        public static int SlotsOf(EquipmentKind kind) => kind == EquipmentKind.Trinket ? 2 : 1;

        public static IReadOnlyList<string> IdsOf(EquipmentKind kind) => Ids[(int)kind];

        /// <summary>목록에 있는 아이템이고 등급도 올바른지. 저장 파일을 확인할 때 쓴다.</summary>
        public static bool IsValid(EquipmentItem item)
            => item != null && Ids.Any(ids => ids.Contains(item.id)) && Enum.IsDefined(typeof(EquipmentRarity), item.rarity);

        public static EquipmentKind KindOf(EquipmentItem item) => (EquipmentKind)Array.FindIndex(Ids, ids => ids.Contains(item.id));

        public static int PriceOf(EquipmentItem item) => GameRules.EquipmentPrice(item.rarity);

        /// <summary>상점에 팔 때 받는 골드.</summary>
        public static int SellPriceOf(EquipmentItem item) => PriceOf(item) * GameRules.EquipmentSellPercent / 100;

        public static string NameOf(EquipmentKind kind) => GameText.Get($"equipment.{kind.ToString().ToLowerInvariant()}");

        public static string NameOf(EquipmentItem item) => GameText.Get($"equipment.{item.id}.name");

        /// <summary>"공격력 +5%"처럼 보여 주는 글.</summary>
        public static string TextOf(EquipmentEffect effect)
            => GameText.Get($"equipment.effect.{effect.Stat}", ("amount", effect.Amount.ToString("+0;-0")));

        public static string DescriptionOf(EquipmentItem item) => GameText.Get($"equipment.{item.id}.description");

        public static string NameOf(EquipmentRarity rarity) => GameText.Get($"equipment.rarity.{rarity}");

        /// <summary>GameRules의 비중에 따라 등급을 뽑는다.</summary>
        public static EquipmentRarity RollRarity(Random rng)
        {
            var roll = rng.Next(Rarities.Sum(GameRules.EquipmentRarityWeight));
            foreach (var rarity in Rarities)
            {
                roll -= GameRules.EquipmentRarityWeight(rarity);
                if (roll < 0) return rarity;
            }

            throw new InvalidOperationException("등급의 비중이 올바르지 않습니다.");
        }

        /// <summary>스테이지 1의 보스를 처음 쓰러뜨리면 얻는 아이템. 스테이지마다 유물 하나로 정해 둔다 (docs/equipment.md 7장).</summary>
        public static EquipmentItem StageReward => new EquipmentItem { id = "BoneCharm", rarity = EquipmentRarity.Relic };

        /// <summary>치트: 아이템과 등급을 모두 같은 확률로 뽑는다.</summary>
        public static EquipmentItem RollAny(Random rng)
        {
            var ids = Ids.SelectMany(each => each).ToList();
            return new EquipmentItem { id = ids[rng.Next(ids.Count)], rarity = Rarities[rng.Next(Rarities.Count)] };
        }

        /// <summary>종류와 관계없이 서로 다른 아이템을 정해진 수만큼 뽑는다. 등급은 하나씩 따로 정한다.</summary>
        public static List<ShopGoods> RollShopGoods(Random rng)
        {
            var goods = new List<ShopGoods>();
            var ids = Ids.SelectMany(each => each).ToList();
            for (var i = 0; i < GameRules.ShopGoodsCount; i++)
            {
                var index = rng.Next(ids.Count);
                goods.Add(new ShopGoods { item = new EquipmentItem { id = ids[index], rarity = RollRarity(rng) } });
                ids.RemoveAt(index);
            }

            return goods;
        }
    }
}
