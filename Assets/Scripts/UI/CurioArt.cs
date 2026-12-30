using System;
using NotMyCompanion.Dungeon;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>조사할 물건의 임시 그림: 시체. 상자와 제단은 SceneryArtSet의 그림을 쓴다. 도형마다 검은 외곽선을 두른다. 그림이 생기면 바꾼다.</summary>
    public static class CurioArt
    {
        private const float Outline = 0.05f;

        // 전투 중에 아군과 적의 1열 사이(폭 약 1.2)에 들어가는 크기로 줄인다.
        private const float CorpseScale = 0.68f;
        private const float CorpseCenter = 0.155f; // 시체 그림의 가운데

        private static readonly Color OutlineColor = new Color(0.01f, 0.006f, 0.015f);
        private static readonly Color WoodColor = new Color(0.36f, 0.22f, 0.13f);
        private static readonly Color BoneColor = new Color(0.72f, 0.68f, 0.58f);
        private static readonly Color ClothColor = new Color(0.27f, 0.17f, 0.31f);

        /// <param name="x">부모에서의 가로 위치. 물건의 가운데다.</param>
        /// <param name="floorY">물건이 놓인 바닥의 높이.</param>
        /// <param name="firstOrder">그리는 순서의 시작. 이 값부터 6개를 쓴다.</param>
        public static GameObject Create(Transform parent, Curio curio, float x, float floorY, int firstOrder)
        {
            var root = new GameObject("Curio").transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(x - CorpseCenter * CorpseScale, floorY, 0f);
            root.localScale = new Vector3(CorpseScale, CorpseScale, 1f);
            switch (curio.Kind)
            {
                case CurioKind.Corpse:
                    Corpse();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(curio));
            }

            return root.gameObject;

            void Corpse()
            {
                Box(0.2f, 0f, 1.1f, 0.26f, ClothColor, 0);
                Shape(PlaceholderSprites.Circle, 0.05f, 0.24f, 0.7f, 0.42f, ClothColor, 0);
                Box(0.82f, 0.02f, 0.42f, 0.1f, BoneColor, 2);
                Box(-0.15f, 0.04f, 0.5f, 0.09f, BoneColor, 2);
                Shape(PlaceholderSprites.Circle, -0.5f, 0.24f, 0.44f, 0.44f, BoneColor, 2);
                Shape(PlaceholderSprites.Circle, -0.59f, 0.25f, 0.11f, 0.13f, OutlineColor, 4, false);
                Shape(PlaceholderSprites.Circle, -0.42f, 0.25f, 0.11f, 0.13f, OutlineColor, 4, false);
                if (!curio.IsUsed) Box(0.32f, 0.3f, 0.34f, 0.26f, WoodColor, 4); // 뒤지지 않은 가방
            }

            void Box(float centerX, float bottom, float width, float height, Color color, int order, bool outlined = true)
                => Shape(PlaceholderSprites.Square, centerX, bottom + height * 0.5f, width, height, color, order, outlined);

            void Shape(Sprite sprite, float centerX, float centerY, float width, float height, Color color, int order, bool outlined = true)
            {
                if (outlined) Layer("Outline", width + Outline * 2f, height + Outline * 2f, OutlineColor, order);
                Layer("Fill", width, height, color, order + 1);

                void Layer(string name, float w, float h, Color layerColor, int layerOrder)
                    => WorldSprite.Create(name, root, sprite, new Vector2(centerX, centerY) * BattleStage.PixelsPerUnit,
                        new Vector2(w, h) * BattleStage.PixelsPerUnit, layerColor, firstOrder + layerOrder);
            }
        }
    }
}
