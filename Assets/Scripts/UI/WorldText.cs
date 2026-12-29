using TMPro;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>월드에 놓는 글자를 만든다. 위치와 크기는 WorldSprite처럼 UI와 같은 단위로 받는다.</summary>
    public static class WorldText
    {
        /// <summary>월드의 TextMeshPro는 글자 크기 10이 1 단위다.</summary>
        public const float FontScale = 10f / BattleStage.PixelsPerUnit;

        /// <summary>한 줄 글자. 칸보다 길면 조금 작아진다.</summary>
        public static TextMeshPro Create(string name, Transform parent, Vector2 position, Vector2 size, float fontSize, Color color, int sortingOrder)
        {
            var label = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshPro>();
            label.transform.SetParent(parent, false);
            label.rectTransform.sizeDelta = size / BattleStage.PixelsPerUnit;
            label.transform.localPosition = position / BattleStage.PixelsPerUnit;
            label.fontSize = fontSize * FontScale;
            label.enableAutoSizing = true;
            label.fontSizeMax = fontSize * FontScale;
            label.fontSizeMin = fontSize * 0.6f * FontScale;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.sortingOrder = sortingOrder;
            return label;
        }
    }
}
