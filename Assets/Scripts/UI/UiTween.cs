using System.Collections;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>코루틴으로 쓰는 간단한 UI 이동·크기·페이드·흔들기.</summary>
    public static class UiTween
    {
        public static IEnumerator Move(RectTransform target, Vector2 to, float duration)
        {
            var from = target.anchoredPosition;
            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                target.anchoredPosition = Vector2.LerpUnclamped(from, to, EaseOut(t / duration));
                yield return null;
            }

            target.anchoredPosition = to;
        }

        /// <summary>크기와 투명도를 함께 바꾼다. 멀리서 다가오거나 멀어지는 느낌을 준다.</summary>
        public static IEnumerator ScaleFade(RectTransform target, CanvasGroup group, float toScale, float toAlpha, float duration)
        {
            var fromScale = target.localScale.x;
            var fromAlpha = group.alpha;
            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                var p = Mathf.SmoothStep(0f, 1f, t / duration);
                target.localScale = Vector3.one * Mathf.Lerp(fromScale, toScale, p);
                group.alpha = Mathf.Lerp(fromAlpha, toAlpha, p);
                yield return null;
            }

            target.localScale = Vector3.one * toScale;
            group.alpha = toAlpha;
        }

        public static IEnumerator Fade(CanvasGroup group, float to, float duration)
        {
            var from = group.alpha;
            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / duration);
                yield return null;
            }

            group.alpha = to;
        }

        public static IEnumerator Shake(RectTransform target, float strength, float duration)
        {
            var origin = target.anchoredPosition;
            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                target.anchoredPosition = origin + Random.insideUnitCircle * strength;
                yield return null;
            }

            target.anchoredPosition = origin;
        }

        internal static float EaseOut(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t);
        }
    }
}
