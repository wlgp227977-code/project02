using System.Collections;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>코루틴으로 쓰는 간단한 UI 이동·페이드·흔들기.</summary>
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

        /// <summary>걷는 느낌을 주기 위해 위아래로 살짝 흔들며 이동한다.</summary>
        public static IEnumerator Walk(RectTransform target, Vector2 to, float duration)
        {
            var from = target.anchoredPosition;
            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                var p = t / duration;
                var bob = Mathf.Abs(Mathf.Sin(p * Mathf.PI * 6f)) * 12f;
                target.anchoredPosition = Vector2.Lerp(from, to, p) + new Vector2(0f, bob);
                yield return null;
            }

            target.anchoredPosition = to;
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

        private static float EaseOut(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t);
        }
    }
}
