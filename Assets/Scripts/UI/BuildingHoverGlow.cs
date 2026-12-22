using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 캠프 건물에 마우스를 올리면 둘레가 밝은 외곽선으로 빛나게 한다.
    /// 건물 윤곽을 이루는 도형마다 조금 더 큰 사각형을 건물 뒤에 깔아, 바깥으로 삐져나온 부분만 보이게 한다.
    /// 자식 도형의 raycastTarget이 켜져 있어야 마우스를 감지한다.
    /// </summary>
    public class BuildingHoverGlow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const float RimWidth = 5f;
        private const float FadeDuration = 0.12f;

        private static readonly Color RimColor = new Color(1f, 0.88f, 0.55f);
        private static readonly Color GlowColor = new Color(1f, 0.72f, 0.32f, 0.75f);

        [Tooltip("건물의 바깥 윤곽을 이루는 도형 (벽, 지붕 등)")]
        [SerializeField] private Image[] shapes = new Image[0];

        private CanvasGroup _glow;
        private Coroutine _fade;

        private void Awake() => CreateGlow();

        private void OnDisable()
        {
            _fade = null; // 비활성화되면 코루틴도 함께 멈춘다.
            _glow.alpha = 0f;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            // 용병을 끌고 지나가는 중에는 놓을 수 있는 곳처럼 보이지 않게 한다.
            if (!eventData.dragging) FadeTo(1f);
        }

        public void OnPointerExit(PointerEventData eventData) => FadeTo(0f);

        private void FadeTo(float alpha)
        {
            if (!isActiveAndEnabled) return;
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(UiTween.Fade(_glow, alpha, FadeDuration));
        }

        private void CreateGlow()
        {
            var root = new GameObject("HoverGlow", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            root.transform.SetAsFirstSibling(); // 건물 도형보다 뒤에 그린다.
            _glow = root.AddComponent<CanvasGroup>();
            _glow.alpha = 0f;
            _glow.blocksRaycasts = false;
            _glow.interactable = false;

            // 번지는 빛을 모두 깐 뒤 선을 그려야 다른 도형의 빛이 선을 덮지 않는다.
            foreach (var shape in shapes)
            {
                var glow = Expand(shape, "Glow", PlaceholderSprites.GlowRadius, GlowColor);
                glow.sprite = PlaceholderSprites.Glow;
                glow.type = Image.Type.Sliced;
            }

            foreach (var shape in shapes)
                Expand(shape, "Rim", RimWidth, RimColor);
        }

        /// <summary>shape와 같은 자리·각도에서 사방으로 margin만큼 더 큰 사각형.</summary>
        private Image Expand(Image shape, string label, float margin, Color color)
        {
            var source = shape.rectTransform;
            var rt = (RectTransform)new GameObject($"{label}_{shape.name}", typeof(RectTransform)).transform;
            rt.SetParent(_glow.transform, false);
            rt.anchorMin = source.anchorMin;
            rt.anchorMax = source.anchorMax;
            rt.pivot = source.pivot;
            rt.anchoredPosition = source.anchoredPosition;
            rt.localRotation = source.localRotation;
            rt.sizeDelta = source.sizeDelta + Vector2.one * (margin * 2f);

            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    }
}
