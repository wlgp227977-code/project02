using NotMyCompanion.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>보급품의 임시 그림. 진짜 그림이 생기기 전까지 도형으로 그린다. 가로세로 60 안에 들어온다.</summary>
    public static class SupplyArt
    {
        private static readonly Color WoodColor = new Color(0.50f, 0.32f, 0.18f);
        private static readonly Color MetalColor = new Color(0.45f, 0.41f, 0.39f);
        private static readonly Color OuterFlameColor = new Color(0.96f, 0.42f, 0.12f);
        private static readonly Color InnerFlameColor = new Color(1f, 0.84f, 0.42f);
        private static readonly Color BreadColor = new Color(0.76f, 0.52f, 0.27f);
        private static readonly Color CrustColor = new Color(0.52f, 0.32f, 0.15f);
        private static readonly Color ClothColor = new Color(0.86f, 0.82f, 0.74f);
        private static readonly Color BloodColor = new Color(0.66f, 0.16f, 0.14f);
        private static readonly Color GlassColor = new Color(0.36f, 0.66f, 0.38f);
        private static readonly Color CorkColor = new Color(0.50f, 0.35f, 0.21f);
        private static readonly Color CoinColor = new Color(0.95f, 0.76f, 0.28f);
        private static readonly Color CoinEdgeColor = new Color(0.62f, 0.42f, 0.12f);

        /// <summary>쌓인 금화.</summary>
        public static void DrawGold(RectTransform parent)
        {
            foreach (var (x, y) in new[] { (-13f, -10f), (13f, -10f), (0f, 10f) })
            {
                Part(parent, PlaceholderSprites.Circle, x, y, 32f, 32f, CoinEdgeColor);
                Part(parent, PlaceholderSprites.Circle, x, y + 1f, 24f, 24f, CoinColor);
            }
        }

        public static void Draw(SupplyKind kind, RectTransform parent)
        {
            switch (kind)
            {
                case SupplyKind.Torch:
                    Part(PlaceholderSprites.Square, 0f, -14f, 9f, 32f, WoodColor);
                    Part(PlaceholderSprites.Square, 0f, 1f, 22f, 7f, MetalColor);
                    Part(PlaceholderSprites.Circle, 0f, 16f, 20f, 28f, OuterFlameColor);
                    Part(PlaceholderSprites.Circle, 0f, 12f, 11f, 17f, InnerFlameColor);
                    break;
                case SupplyKind.Food:
                    Part(PlaceholderSprites.Circle, 0f, 0f, 56f, 36f, CrustColor);
                    Part(PlaceholderSprites.Circle, 0f, 4f, 48f, 26f, BreadColor);
                    for (var i = -1; i <= 1; i++) Part(PlaceholderSprites.Square, i * 12f, 5f, 4f, 16f, CrustColor, -20f);
                    break;
                case SupplyKind.Bandage:
                    Part(PlaceholderSprites.Square, 0f, 0f, 52f, 34f, ClothColor, 15f);
                    Part(PlaceholderSprites.Square, 0f, 0f, 22f, 7f, BloodColor, 15f);
                    Part(PlaceholderSprites.Square, 0f, 0f, 7f, 22f, BloodColor, 15f);
                    break;
                case SupplyKind.Antidote:
                    Part(PlaceholderSprites.Square, 0f, 14f, 14f, 22f, GlassColor);
                    Part(PlaceholderSprites.Circle, 0f, -8f, 42f, 40f, GlassColor);
                    Part(PlaceholderSprites.Square, 0f, 26f, 18f, 9f, CorkColor);
                    Part(PlaceholderSprites.Circle, -8f, -3f, 8f, 12f, ClothColor);
                    break;
            }

            void Part(Sprite sprite, float x, float y, float width, float height, Color color, float degrees = 0f)
                => SupplyArt.Part(parent, sprite, x, y, width, height, color, degrees);
        }

        internal static void Part(RectTransform parent, Sprite sprite, float x, float y, float width, float height, Color color, float degrees = 0f)
        {
            var image = new GameObject("Part", typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.rectTransform.anchoredPosition = new Vector2(x, y);
            image.rectTransform.sizeDelta = new Vector2(width, height);
            image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, degrees);
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
        }
    }
}
