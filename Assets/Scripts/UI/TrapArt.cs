using NotMyCompanion.Dungeon;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>바닥에 깔린 가시 함정의 임시 그림. 작동하면 구멍에서 가시가 솟는다. 그림이 생기면 바꾼다.</summary>
    public static class TrapArt
    {
        private const float Width = 1.1f;
        private const float Depth = 1.6f;
        private const float Border = 0.05f;
        private const float PressMargin = 0.15f;
        private const float SpikeHeight = 0.34f;

        /// <summary>누를 수 있는 범위. 그림보다 조금 넓다.</summary>
        public static readonly Rect PressArea = new Rect(-Width * 0.5f - PressMargin, -Depth - PressMargin, Width + PressMargin * 2f, Depth + PressMargin * 2f);

        private static readonly Color OutlineColor = new Color(0.01f, 0.006f, 0.015f);
        private static readonly Color HiddenPlateColor = new Color(0.14f, 0.105f, 0.17f); // 바닥과 비슷해 눈여겨봐야 보인다.
        private static readonly Color PlateColor = new Color(0.25f, 0.20f, 0.27f);
        private static readonly Color HoleColor = new Color(0.03f, 0.02f, 0.035f);
        private static readonly Color BlockedColor = new Color(0.42f, 0.30f, 0.19f);
        private static readonly Color SpikeColor = new Color(0.70f, 0.71f, 0.76f);

        /// <param name="x">부모에서의 가로 위치. 함정의 가운데다.</param>
        /// <param name="backY">함정의 안쪽(위쪽) 끝의 높이. 여기서 화면 앞쪽으로 깔린다.</param>
        /// <param name="firstOrder">그리는 순서의 시작. 이 값부터 5개를 쓴다.</param>
        public static GameObject Create(Transform parent, TrapState state, float x, float backY, int firstOrder)
        {
            var root = new GameObject("Trap").transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(x, backY, 0f);

            var center = new Vector2(0f, -Depth * 0.5f);
            Shape(PlaceholderSprites.Square, center, new Vector2(Width + Border * 2f, Depth + Border * 2f), OutlineColor, 0);
            Shape(PlaceholderSprites.Square, center, new Vector2(Width, Depth), state == TrapState.Armed ? HiddenPlateColor : PlateColor, 1);
            for (var row = 0; row < 3; row++)
            for (var column = -1; column <= 1; column++)
            {
                var hole = new Vector2(column * 0.33f, -0.33f - row * 0.48f);
                Shape(PlaceholderSprites.Circle, hole, new Vector2(0.2f, 0.13f), state == TrapState.Disarmed ? BlockedColor : HoleColor, 2);
                if (state != TrapState.Sprung) continue;
                var spike = hole + Vector2.up * (SpikeHeight * 0.5f);
                Shape(PlaceholderSprites.Circle, spike, new Vector2(0.15f, SpikeHeight + 0.05f), OutlineColor, 3);
                Shape(PlaceholderSprites.Circle, spike, new Vector2(0.09f, SpikeHeight), SpikeColor, 4);
            }

            return root.gameObject;

            void Shape(Sprite sprite, Vector2 position, Vector2 size, Color color, int order)
                => WorldSprite.Create("Part", root, sprite, position * BattleStage.PixelsPerUnit, size * BattleStage.PixelsPerUnit, color, firstOrder + order);
        }
    }
}
