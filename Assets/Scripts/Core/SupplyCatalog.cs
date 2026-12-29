using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace NotMyCompanion.Core
{
    /// <summary>던전에 가져가는 소모 아이템.</summary>
    public enum SupplyKind
    {
        /// <summary>던전의 밝기를 더한다.</summary>
        Torch,

        /// <summary>한 명의 체력을 회복한다.</summary>
        Food,

        /// <summary>한 명의 출혈을 없앤다.</summary>
        Bandage,

        /// <summary>한 명의 독을 없앤다.</summary>
        Antidote,
    }

    /// <summary>보급품의 종류와 가격, 이름.</summary>
    public static class SupplyCatalog
    {
        /// <summary>상점과 인벤토리에 놓이는 순서. SupplyKind의 번호와 같다.</summary>
        [NoAutoStaticsCleanup]
        public static readonly IReadOnlyList<SupplyKind> All = (SupplyKind[])Enum.GetValues(typeof(SupplyKind));

        public static int PriceOf(SupplyKind kind)
        {
            switch (kind)
            {
                case SupplyKind.Torch: return GameRules.TorchPrice;
                case SupplyKind.Food: return GameRules.FoodPrice;
                case SupplyKind.Bandage: return GameRules.BandagePrice;
                case SupplyKind.Antidote: return GameRules.AntidotePrice;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public static string NameOf(SupplyKind kind) => GameText.Get($"supply.{kind}.name");

        public static string DescriptionOf(SupplyKind kind)
        {
            var key = $"supply.{kind}.description";
            switch (kind)
            {
                case SupplyKind.Torch: return GameText.Get(key, ("amount", GameRules.TorchBrightness));
                case SupplyKind.Food: return GameText.Get(key, ("amount", GameRules.FoodHeal));
                default: return GameText.Get(key);
            }
        }
    }
}
