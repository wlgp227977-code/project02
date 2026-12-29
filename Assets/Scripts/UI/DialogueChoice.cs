using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 대화창 오른쪽에 뜨는 질문 버튼 하나. 버튼이 있는 대화에서는 글이 버튼과 겹치지 않게 글 칸을 줄인다.
    /// </summary>
    public class DialogueChoice : MonoBehaviour
    {
        private const float Width = 330f;
        private const float Height = 84f;
        private const float Margin = 22f;
        private const float FontSize = 28f;

        private static readonly Color BackColor = new Color(0.40f, 0.30f, 0.21f);
        private static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);

        private RectTransform _textArea;
        private float _textRight;
        private TextMeshProUGUI _label;

        /// <summary>숨긴 채로 만든다. textArea는 대화창의 글 칸이다.</summary>
        public static DialogueChoice Create(RectTransform dialogue, RectTransform textArea, UnityAction onClick)
        {
            var go = new GameObject("DialogueChoice", typeof(RectTransform));
            go.SetActive(false);
            var rect = (RectTransform)go.transform;
            rect.SetParent(dialogue, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(Width, Height);
            rect.anchoredPosition = new Vector2(-Margin, 0f);

            var back = go.AddComponent<Image>();
            back.sprite = PlaceholderSprites.Rounded;
            back.type = Image.Type.Sliced;
            back.color = BackColor;
            var button = go.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(onClick);

            var labelRect = (RectTransform)new GameObject("Label", typeof(RectTransform)).transform;
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(12f, 6f);
            labelRect.offsetMax = new Vector2(-12f, -6f);
            var label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
            label.fontSize = FontSize; // 정하지 않으면 켜질 때 글자 크기 범위가 기본값으로 돌아간다.
            label.enableAutoSizing = true;
            label.fontSizeMax = FontSize;
            label.fontSizeMin = FontSize * 0.65f;
            label.color = LightText;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;

            var choice = go.AddComponent<DialogueChoice>();
            choice._textArea = textArea;
            choice._textRight = textArea.offsetMax.x;
            choice._label = label;
            return choice;
        }

        /// <summary>text가 null이면 버튼을 숨긴다. keepSpace면 숨겨도 글 칸을 줄인 채로 두어 글이 움직이지 않는다.</summary>
        public void Show(string text, bool keepSpace)
        {
            gameObject.SetActive(text != null);
            if (text != null) _label.text = text;
            var right = keepSpace ? _textRight - Width - Margin : _textRight;
            _textArea.offsetMax = new Vector2(right, _textArea.offsetMax.y);
        }
    }
}
