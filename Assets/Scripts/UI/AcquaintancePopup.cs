using System.Collections;
using NotMyCompanion.Core;
using NotMyCompanion.Recruitment;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 지원자가 지인이라고 댄 보유 용병이 화면 오른쪽에 작게 나와 맞는지 답하는 창.
    /// 누를 것이 없어 아래에 있는 목록과 서류를 막지 않는다.
    /// </summary>
    public class AcquaintancePopup : MonoBehaviour
    {
        private const float Width = 430f; // 오른쪽 보유 용병 목록과 같은 폭
        private const float Height = 172f;
        private const float Bottom = 364f; // 테이블 바로 위. 도장을 가리지 않는다.
        private const float Padding = 12f;
        private const float FaceSize = 148f;
        private const float NameHeight = 36f;

        private const float SlideDistance = 60f;
        private const float AppearSeconds = 0.25f;

        private static readonly Color BackColor = new Color(0.05f, 0.03f, 0.05f, 0.95f);
        private static readonly Color NameColor = new Color(0.86f, 0.62f, 0.22f);
        private static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);

        private RectTransform _rect;
        private CanvasGroup _group;
        private TextMeshProUGUI _name;
        private TextMeshProUGUI _reply;
        private RectTransform _face;
        private Acquaintance _acquaintance;

        /// <summary>숨긴 채로 만든다. above 바로 앞에 그린다.</summary>
        public static AcquaintancePopup Create(Transform above)
        {
            var go = new GameObject("AcquaintancePopup", typeof(RectTransform));
            go.SetActive(false);
            var rect = (RectTransform)go.transform;
            rect.SetParent(above.parent, false);
            rect.SetSiblingIndex(above.GetSiblingIndex() + 1);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(Width, Height);
            rect.anchoredPosition = new Vector2(0f, Bottom);
            rect.localScale = Vector3.one * RecruitmentView.UiScale;

            var back = go.AddComponent<Image>();
            back.sprite = PlaceholderSprites.Rounded;
            back.type = Image.Type.Sliced;
            back.color = BackColor;

            var popup = go.AddComponent<AcquaintancePopup>();
            popup._rect = rect;
            popup._group = go.AddComponent<CanvasGroup>();
            popup._group.blocksRaycasts = false;
            popup._name = Label("Name", rect, 28f, NameColor, FontStyles.Bold, Padding, Height - Padding - NameHeight);
            popup._reply = Label("Reply", rect, 24f, LightText, FontStyles.Normal, Padding + NameHeight, Padding);
            return popup;
        }

        public void Show(Acquaintance acquaintance)
        {
            Hide();
            _acquaintance = acquaintance;
            if (_face != null) Destroy(_face.gameObject);
            _face = FaceThumbnail.CreateArmored(_rect, FaceSize, acquaintance.Adventurer.displayIdentity.job);
            _face.anchorMin = _face.anchorMax = _face.pivot = new Vector2(0f, 0.5f);
            _face.anchoredPosition = new Vector2(Padding, 0f);
            RefreshTexts();

            _group.alpha = 0f;
            gameObject.SetActive(true);
            StartCoroutine(Appear());
        }

        public void Hide()
        {
            StopAllCoroutines();
            gameObject.SetActive(false);
        }

        /// <summary>언어가 바뀌면 글자만 다시 쓴다.</summary>
        public void RefreshTexts()
        {
            if (_acquaintance == null) return;
            _name.text = _acquaintance.Adventurer.displayIdentity.NameText;
            _reply.text = GameText.Get("ask.exchange", ("question", GameText.Get("ask.acquaintance.question")), ("answer", _acquaintance.ReplyText));
        }

        private IEnumerator Appear()
        {
            _rect.anchoredPosition = new Vector2(SlideDistance, Bottom);
            StartCoroutine(UiTween.Fade(_group, 1f, AppearSeconds));
            yield return UiTween.Move(_rect, new Vector2(0f, Bottom), AppearSeconds);
        }

        /// <summary>얼굴 오른쪽에 놓는 글자. top과 bottom은 창 가장자리에서의 거리다.</summary>
        private static TextMeshProUGUI Label(string name, Transform parent, float size, Color color, FontStyles style, float top, float bottom)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(Padding * 2f + FaceSize, bottom);
            rect.offsetMax = new Vector2(-Padding, -top);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.fontSize = size; // 가장 긴 대답도 칸에 들어가는 크기다.
            label.textWrappingMode = TextWrappingModes.Normal; // 꺼진 채로 만들면 기본값을 받지 못한다.
            label.color = color;
            label.fontStyle = style;
            label.alignment = TextAlignmentOptions.Left;
            label.raycastTarget = false;
            return label;
        }
    }
}
