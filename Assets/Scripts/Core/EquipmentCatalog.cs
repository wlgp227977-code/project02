using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Data;
using Unity.Scripting.LifecycleManagement;

namespace NotMyCompanion.Core
{
    /// <summary>장착 아이템의 목록과 이름, 등급별 가격과 확률. 아이템의 효과는 아직 없다.</summary>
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
