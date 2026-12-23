using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>SpriteRenderer를 만들고 크기를 맞춘다. 위치와 크기는 UI와 같은 단위로 받는다 (BattleStage.PixelsPerUnit이 월드의 1 단위).</summary>
    public static class WorldSprite
    {
        public static SpriteRenderer Create(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 size, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position / BattleStage.PixelsPerUnit;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            Resize(renderer, size);
            return renderer;
        }

        /// <summary>그림 전체를 늘여 size에 맞춘다.</summary>
        private static void Resize(SpriteRenderer renderer, Vector2 size)
        {
            var original = renderer.sprite.bounds.size;
            renderer.transform.localScale = new Vector3(
                size.x / BattleStage.PixelsPerUnit / original.x, size.y / BattleStage.PixelsPerUnit / original.y, 1f);
        }

        /// <summary>9-슬라이스 그림의 모서리를 지키며 size에 맞춘다. cornerScale은 Image.pixelsPerUnitMultiplier와 같다.</summary>
        public static void Slice(SpriteRenderer renderer, Vector2 size, float cornerScale = 1f)
        {
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = size / BattleStage.PixelsPerUnit * cornerScale;
            renderer.transform.localScale = new Vector3(1f / cornerScale, 1f / cornerScale, 1f);
        }
    }
}
