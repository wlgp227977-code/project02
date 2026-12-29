using System;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>장착 아이템의 임시 그림과 등급의 색. 진짜 그림이 생기기 전까지 종류마다 도형으로 그린다. 가로세로 60 안에 들어온다.</summary>
    public static class EquipmentArt
    {
        private static readonly Color MetalColor = new Color(0.66f, 0.66f, 0.70f);
        private static readonly Color DarkMetalColor = new Color(0.38f, 0.37f, 0.41f);
        private static readonly Color GripColor = new Color(0.45f, 0.29f, 0.17f);
        private static readonly Color GoldColor = new Color(0.86f, 0.66f, 0.28f);
        private static readonly Color HoleColor = new Color(0.13f, 0.10f, 0.09f);

        /// <summary>등급의 색으로 칠한 "유물 뼈 장식" 같은 글.</summary>
        public static string ColoredNameOf(EquipmentItem item)
        {
            var name = GameText.Get("battle.result.item", ("rarity", EquipmentCatalog.NameOf(item.rarity)), ("name", EquipmentCatalog.NameOf(item)));
            return $"<color=#{ColorUtility.ToHtmlStringRGB(ColorOf(item.rarity))}>{name}</color>";
        }

        public static Color ColorOf(EquipmentRarity rarity)
        {
            switch (rarity)
            {
                case EquipmentRarity.Normal: return new Color(0.78f, 0.75f, 0.70f);
                case EquipmentRarity.Unique: return new Color(0.47f, 0.80f, 0.45f);
                case EquipmentRarity.Rare: return new Color(0.42f, 0.67f, 0.98f);
                case EquipmentRarity.Legendary: return new Color(0.98f, 0.66f, 0.24f);
                case EquipmentRarity.Relic: return new Color(0.96f, 0.40f, 0.36f);
                default: throw new ArgumentOutOfRangeException(nameof(rarity));
            }
        }

        /// <summary>보석처럼 눈에 띄는 부분은 등급의 색으로 칠한다.</summary>
        public static void Draw(EquipmentKind kind, EquipmentRarity rarity, RectTransform parent)
        {
            var accent = ColorOf(rarity);
            switch (kind)
            {
                case EquipmentKind.Weapon:
                    Part(PlaceholderSprites.Square, 0f, 10f, 10f, 40f, MetalColor);
                    Part(PlaceholderSprites.Square, 0f, -11f, 32f, 6f, DarkMetalColor);
                    Part(PlaceholderSprites.Square, 0f, -20f, 7f, 14f, GripColor);
                    Part(PlaceholderSprites.Circle, 0f, -11f, 11f, 11f, accent);
                    break;
                case EquipmentKind.Armor:
                    Part(PlaceholderSprites.Circle, -19f, 14f, 20f, 20f, DarkMetalColor);
                    Part(PlaceholderSprites.Circle, 19f, 14f, 20f, 20f, DarkMetalColor);
                    Part(PlaceholderSprites.Square, 0f, 0f, 34f, 46f, MetalColor);
                    Part(PlaceholderSprites.Circle, 0f, 23f, 18f, 14f, HoleColor);
                    Part(PlaceholderSprites.Square, 0f, -14f, 34f, 6f, GripColor);
                    Part(PlaceholderSprites.Circle, 0f, 4f, 13f, 13f, accent);
                    break;
                case EquipmentKind.Trinket:
                    Part(PlaceholderSprites.Circle, 0f, -7f, 42f, 42f, GoldColor);
                    Part(PlaceholderSprites.Circle, 0f, -7f, 28f, 28f, HoleColor);
                    Part(PlaceholderSprites.Square, 0f, 18f, 17f, 17f, accent, 45f);
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }

            void Part(Sprite sprite, float x, float y, float width, float height, Color color, float degrees = 0f)
                => SupplyArt.Part(parent, sprite, x, y, width, height, color, degrees);
        }
    }
}
