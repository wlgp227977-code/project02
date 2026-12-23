using System.Collections;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>코루틴으로 쓰는 월드 오브젝트의 이동·흔들기. UI에는 UiTween을 쓴다.</summary>
    public static class WorldTween
    {
        public static IEnumerator Move(Transform target, Vector3 to, float duration)
        {
            var from = target.localPosition;
            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                target.localPosition = Vector3.LerpUnclamped(from, to, UiTween.EaseOut(t / duration));
                yield return null;
            }

            target.localPosition = to;
        }

        public static IEnumerator Shake(Transform target, float strength, float duration)
        {
            var origin = target.localPosition;
            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                target.localPosition = origin + (Vector3)(Random.insideUnitCircle * strength);
                yield return null;
            }

            target.localPosition = origin;
        }
    }
}
