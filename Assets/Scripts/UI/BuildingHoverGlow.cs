using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 캠프 건물에 마우스를 올리면 둘레가 밝은 외곽선으로 빛나고 이름판이 나타나게 한다.
    /// 건물 윤곽을 이루는 도형마다 조금 더 큰 사각형을 건물 뒤에 깔아, 바깥으로 삐져나온 부분만 보이게 한다.
    /// 그림으로 된 건물은 그림 윤곽대로 미리 만들어 둔 외곽선(outline)을 뒤에 깐다.
    /// 자식 도형의 raycastTarget이 켜져 있어야 마우스를 감지한다.
    /// </summary>
    public class BuildingHoverGlow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const float RimWidth = 5f;
        private const float SolidAlpha = 0.5f;
        private const float FadeDuration = 0.12f;

        private static readonly Color RimColor = new Color(1f, 0.88f, 0.55f);
        private static readonly Color GlowColor = new Color(1f, 0.72f, 0.32f, 0.75f);

        [Tooltip("건물의 바깥 윤곽을 이루는 도형 (벽, 지붕 등)")]
        [SerializeField] private Image[] shapes = new Image[0];

        [Tooltip("그림으로 된 건물의 외곽선. 있으면 shapes의 첫 그림 뒤에 이것만 깐다")]
        [SerializeField] private Sprite outline;

        [Tooltip("외곽선과 함께 나타나는 이름판")]
        [SerializeField] private CanvasGroup nameplate;

        /// <summary>외곽선 그림이 건물 그림보다 사방으로 더 큰 폭.</summary>
        public const float OutlineMargin = PlaceholderSprites.GlowRadius;

        private CanvasGroup _glow;
        private Coroutine _fade;
        private Coroutine _nameplateFade;

        private void Awake()
        {
            CreateGlow();
            // 그림의 투명한 곳은 마우스를 감지하지 않게 한다. 이 값은 씬에 저장되지 않아 실행할 때 넣는다.
            if (outline != null) shapes[0].alphaHitTestMinimumThreshold = SolidAlpha;
        }

        /// <summary>건물 윤곽에서 distance만큼 떨어진 곳의 외곽선 색. 선 바깥으로 갈수록 빛이 사라진다.</summary>
        public static Color OutlineColorAt(float distance, float softness)
        {
            var rim = Mathf.Clamp01((RimWidth - distance) / softness + 0.5f);
            var fade = Mathf.Clamp01(1f - distance / OutlineMargin);
            var glow = GlowColor.a * fade * fade;
            var alpha = rim + glow * (1f - rim);
            var color = Color.Lerp(GlowColor, RimColor, alpha > 0f ? rim / alpha : 0f);
            color.a = alpha;
            return color;
        }

        private void OnDisable()
        {
            _fade = null; // 비활성화되면 코루틴도 함께 멈춘다.
            _nameplateFade = null;
            _glow.alpha = 0f;
            if (nameplate != null) nameplate.alpha = 0f;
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

            if (nameplate == null) return;
            if (_nameplateFade != null) StopCoroutine(_nameplateFade);
            _nameplateFade = StartCoroutine(UiTween.Fade(nameplate, alpha, FadeDuration));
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

            if (outline != null)
            {
                Expand(shapes[0], "Outline", OutlineMargin, Color.white).sprite = outline;
                return;
            }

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
