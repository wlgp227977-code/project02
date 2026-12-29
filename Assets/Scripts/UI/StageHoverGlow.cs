using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 던전의 스테이지 원에 마우스를 올리면 둘레가 캠프 건물(BuildingHoverGlow)과 같은 외곽선으로 빛나게 한다.
    /// 원의 Image에 붙이며, 그 Image의 raycastTarget이 켜져 있어야 한다. 사각형 모서리는 마우스를 감지하지 않는다.
    /// </summary>
    public class StageHoverGlow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ICanvasRaycastFilter
    {
        private const float FadeDuration = 0.12f;

        /// <summary>마우스가 올라오면 true, 벗어나면 false.</summary>
        public event Action<bool> Hovered;

        private CanvasGroup _glow;
        private Coroutine _fade;

        private void Awake()
        {
            var circle = (RectTransform)transform;
            var rt = (RectTransform)new GameObject("HoverGlow", typeof(RectTransform)).transform;
            rt.SetParent(circle, false);
            rt.SetAsFirstSibling(); // 스테이지 번호보다 뒤에 그린다.
            rt.sizeDelta = circle.rect.size * PlaceholderSprites.CircleOutlineScale;

            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = PlaceholderSprites.CircleOutline;
            image.raycastTarget = false;
            _glow = rt.gameObject.AddComponent<CanvasGroup>();
            _glow.alpha = 0f;
            _glow.blocksRaycasts = false;
        }

        private void OnDisable()
        {
            _fade = null; // 비활성화되면 코루틴도 함께 멈춘다.
            _glow.alpha = 0f;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            FadeTo(1f);
            Hovered?.Invoke(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            FadeTo(0f);
            Hovered?.Invoke(false);
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            var circle = (RectTransform)transform;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(circle, screenPoint, eventCamera, out var local)
                && Vector2.Distance(local, circle.rect.center) <= circle.rect.width * 0.5f;
        }

        private void FadeTo(float alpha)
        {
            if (!isActiveAndEnabled) return;
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(UiTween.Fade(_glow, alpha, FadeDuration));
        }
    }
}
