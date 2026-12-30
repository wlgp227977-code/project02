using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>천막 테이블에서 마우스로 가리킨 물건 바로 위에 뜨는 이름표. 뒤의 물건을 누를 수 있게 클릭은 받지 않는다.</summary>
    public class TableItemLabel : MonoBehaviour
    {
        private const float Height = 52f;
        private const float Padding = 20f;
        private const float Gap = 8f;
        private const float FontSize = 30f;

        private static readonly Color BackColor = new Color(0.05f, 0.03f, 0.05f, 0.9f);
        private static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);

        private RectTransform _rect;
        private TextMeshProUGUI _text;

        /// <summary>숨긴 채로 만든다. table은 물건들이 놓인 칸이다.</summary>
        public static TableItemLabel Create(Transform table)
        {
            var go = new GameObject("TableItemLabel", typeof(RectTransform));
            go.SetActive(false);
            var rect = (RectTransform)go.transform;
            rect.SetParent(table, false); // 맨 뒤에 붙어 물건보다 앞에, 펼친 서류보다는 뒤에 그려진다.
            rect.pivot = new Vector2(0.5f, 0f);
            rect.localScale = Vector3.one * RecruitmentView.UiScale;

            var back = go.AddComponent<Image>();
            back.sprite = PlaceholderSprites.Rounded;
            back.type = Image.Type.Sliced;
            back.color = BackColor;
            back.raycastTarget = false;

            var textRect = (RectTransform)new GameObject("Text", typeof(RectTransform)).transform;
            textRect.SetParent(rect, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            var text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = FontSize;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.color = LightText;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;

            var label = go.AddComponent<TableItemLabel>();
            label._rect = rect;
            label._text = text;
            return label;
        }

        public void Show(RectTransform item, string text)
        {
            gameObject.SetActive(true); // 켜진 뒤에야 글자 폭을 잴 수 있다.
            _text.text = text;
            _rect.sizeDelta = new Vector2(_text.GetPreferredValues(text).x + Padding * 2f, Height);
            _rect.anchorMin = _rect.anchorMax = item.anchorMin;
            _rect.anchoredPosition = item.anchoredPosition + new Vector2(0f, item.rect.height * item.localScale.y * 0.5f + Gap);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
