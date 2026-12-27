using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>용병이 든 칸(파티, 치료소)을 눌렀을 때 칸 위에 나오는 버튼.</summary>
    public static class SlotButton
    {
        public static readonly Color RemoveColor = new Color(0.62f, 0.18f, 0.16f);
        public static readonly Color NormalColor = new Color(0.40f, 0.29f, 0.21f);
        private static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);

        /// <param name="position">칸 한가운데 기준.</param>
        public static GameObject Create(string name, Transform slot, string text, Color color, Vector2 position, Vector2 size,
            float fontSize, UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)go.transform;
            rect.SetParent(slot, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.sprite = PlaceholderSprites.Rounded;
            image.type = Image.Type.Sliced;
            image.color = color;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);

            var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(rect, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.text = text;
            label.fontSize = fontSize;
            label.fontStyle = FontStyles.Bold;
            label.color = LightText;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return go;
        }

        public static void SetLabel(GameObject button, string text) => button.GetComponentInChildren<TMP_Text>(true).text = text;
    }
}
