using System;
using System.Collections;
using NotMyCompanion.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 유닛의 머리 위에 뜨는 말풍선. 유닛을 따라다니고, 유닛이 사라지면 함께 사라진다.
    /// 유닛의 자식으로 두면 유닛을 서서히 지우는 연출과 섞이므로 옆에 따로 둔다.
    /// </summary>
    public class SpeechBubble : MonoBehaviour
    {
        // 캔버스 단위
        private const float BottomY = 245f; // 유닛의 기준점에서 말풍선 밑면까지
        private const float TailSize = 20f;
        private const float PaddingX = 22f;
        private const float PaddingY = 12f;
        private const float MaxTextWidth = 380f;
        private const float FontSize = 26f;
        private const float ScreenEdge = 940f; // 화면 가운데에서 말풍선이 넘지 않을 곳까지

        private const float FadeTime = 0.15f;
        private const int Order = 200; // 모든 유닛보다 앞

        private static readonly Color PaperColor = new Color(0.90f, 0.85f, 0.74f);
        private static readonly Color InkColor = new Color(0.13f, 0.09f, 0.08f);

        private Transform _speaker;
        private Func<string> _text;
        private SpriteRenderer _panel;
        private SpriteRenderer _tail;
        private TextMeshPro _label;
        private Vector2 _size;

        /// <param name="text">보여 줄 글자. 언어가 바뀌면 다시 부른다.</param>
        /// <param name="duration">보여 주는 시간. 지나면 스스로 사라진다.</param>
        public static SpeechBubble Create(Transform speaker, Func<string> text, float duration)
        {
            var root = new GameObject("SpeechBubble");
            root.transform.SetParent(speaker.parent, false);
            root.AddComponent<SortingGroup>().sortingOrder = Order;
            var bubble = root.AddComponent<SpeechBubble>();
            bubble._speaker = speaker;
            bubble._text = text;
            bubble._tail = WorldSprite.Create("Tail", root.transform, PlaceholderSprites.Square, Vector2.zero, Vector2.one * TailSize, PaperColor, 0);
            bubble._tail.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            bubble._panel = WorldSprite.Create("Panel", root.transform, PlaceholderSprites.Rounded, Vector2.zero, Vector2.one, PaperColor, 1);

            var label = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshPro>();
            label.transform.SetParent(root.transform, false);
            label.fontSize = FontSize * 10f / BattleStage.PixelsPerUnit; // 월드의 TextMeshPro는 글자 크기 10이 1 단위다.
            label.color = InkColor;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.sortingOrder = 2;
            bubble._label = label;

            bubble.Refresh();
            bubble.Follow();
            bubble.StartCoroutine(bubble.Play(duration));
            return bubble;
        }

        /// <summary>잠시 보여 준 뒤 스스로 사라진다.</summary>
        private IEnumerator Play(float duration)
        {
            yield return Fade(0f, 1f);
            yield return new WaitForSeconds(duration);
            yield return Fade(1f, 0f);
            Destroy(gameObject);
        }

        private void OnEnable() => GameSettings.LanguageChanged += Refresh;

        private void OnDisable() => GameSettings.LanguageChanged -= Refresh;

        private void LateUpdate()
        {
            if (_speaker == null || !_speaker.gameObject.activeSelf) Destroy(gameObject);
            else Follow();
        }

        private void Refresh()
        {
            _label.text = _text();
            var text = _label.GetPreferredValues(_label.text, MaxTextWidth / BattleStage.PixelsPerUnit, 0f) * BattleStage.PixelsPerUnit;
            text.x = Mathf.Min(Mathf.Ceil(text.x) + 2f, MaxTextWidth);
            _label.rectTransform.sizeDelta = text / BattleStage.PixelsPerUnit;
            _size = text + new Vector2(PaddingX, PaddingY) * 2f;
            WorldSprite.Slice(_panel, _size);
        }

        /// <summary>꼬리는 말하는 사람 위에 두고, 말풍선은 화면 밖으로 나가지 않게 민다.</summary>
        private void Follow()
        {
            var origin = _speaker.localPosition;
            transform.localPosition = new Vector3(origin.x, origin.y + BottomY / BattleStage.PixelsPerUnit, 0f);
            var limit = (ScreenEdge - _size.x * 0.5f) / BattleStage.PixelsPerUnit;
            var center = new Vector3(Mathf.Clamp(origin.x, -limit, limit) - origin.x, _size.y * 0.5f / BattleStage.PixelsPerUnit, 0f);
            _panel.transform.localPosition = center;
            _label.transform.localPosition = center;
        }

        private IEnumerator Fade(float from, float to)
        {
            for (var t = 0f; t < FadeTime; t += Time.deltaTime)
            {
                Apply(Mathf.Lerp(from, to, t / FadeTime));
                yield return null;
            }

            Apply(to);

            void Apply(float alpha)
            {
                var paper = PaperColor;
                paper.a = alpha;
                _panel.color = paper;
                _tail.color = paper;
                _label.alpha = alpha;
            }
        }
    }
}
