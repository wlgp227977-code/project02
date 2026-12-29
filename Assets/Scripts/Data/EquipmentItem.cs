using System;

namespace NotMyCompanion.Data
{
    /// <summary>장착 아이템의 종류. 던전 화면의 장착 아이템 칸과 같다.</summary>
    public enum EquipmentKind
    {
        Weapon,
        Armor,
        Trinket,
    }

    /// <summary>장착 아이템의 등급. 뒤로 갈수록 귀하다. 번호로 저장하므로 순서를 바꾸지 않는다.</summary>
    public enum EquipmentRarity
    {
        Normal,
        Unique,
        Rare,
        Legendary,
        Relic,
    }

    /// <summary>장착 아이템 하나. 같은 아이템도 등급이 다를 수 있다.</summary>
    [Serializable]
    public class EquipmentItem
    {
        /// <summary>EquipmentCatalog의 ID.</summary>
        public string id;
        public EquipmentRarity rarity;

        /// <summary>지금 등급에서 대장간의 강화에 실패한 횟수. 그만큼 다음 확률이 높고, 성공하면 0으로 돌아간다.</summary>
        public int upgradeFailures;
    }

    /// <summary>상점에 진열된 물건 하나. 팔려도 다음에 물건이 바뀔 때까지 자리가 남는다.</summary>
    [Serializable]
    public class ShopGoods
    {
        public EquipmentItem item;
        public bool isSold;
    }
}
