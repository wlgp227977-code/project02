using System.Collections;
using NotMyCompanion.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 캠프 건물에 마우스를 올리면 둘레가 밝은 외곽선으로 빛나고 이름판이 나타나게 한다.
    /// 외곽선은 그림 윤곽대로 미리 만들어 건물 그림 뒤에 깔아 둔 것이다 (BuildingOutlineBaker).
    /// 자식의 Collider2D와 카메라의 Physics2DRaycaster가 마우스를 감지한다.
    /// </summary>
    public class BuildingHoverGlow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const float RimWidth = 5f;
        private const float FadeDuration = 0.12f;

        private static readonly Color RimColor = new Color(1f, 0.88f, 0.55f);
        private static readonly Color GlowColor = new Color(1f, 0.72f, 0.32f, 0.75f);

        [Tooltip("건물 그림 뒤의 외곽선")]
        [SerializeField] private SpriteRenderer outline;

        [Tooltip("외곽선과 함께 나타나는 이름판")]
        [SerializeField] private SpriteRenderer nameplate;

        [Tooltip("이름이 그려지지 않은 이름판. 영어가 아닐 때 쓴다")]
        [SerializeField] private Sprite blankNameplate;

        [Tooltip("빈 이름판 위에 쓰는 번역된 이름")]
        [SerializeField] private TextMeshPro nameplateLabel;

        /// <summary>이름판 그림에 그려진 글자의 언어.</summary>
        private const string NameplateArtLanguage = "en";

        /// <summary>외곽선 그림이 건물 그림보다 사방으로 더 큰 폭.</summary>
        public const float OutlineMargin = PlaceholderSprites.GlowRadius;

        private Coroutine _fade;
        private Sprite _paintedNameplate;

        private void Awake()
        {
            if (nameplate != null) _paintedNameplate = nameplate.sprite;
            SetAlpha(0f);
        }

        private void OnEnable()
        {
            GameSettings.LanguageChanged += ShowName;
            ShowName();
        }

        /// <summary>영어면 이름이 그려진 이름판을, 다른 언어면 빈 이름판 위에 번역된 이름을 보여 준다.</summary>
        private void ShowName()
        {
            if (nameplateLabel == null) return;
            var translated = GameSettings.Language.Code != NameplateArtLanguage;
            nameplateLabel.gameObject.SetActive(translated);
            nameplate.sprite = translated ? blankNameplate : _paintedNameplate;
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
            GameSettings.LanguageChanged -= ShowName;
            _fade = null; // 비활성화되면 코루틴도 함께 멈춘다.
            SetAlpha(0f);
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
            _fade = StartCoroutine(Fade(alpha));
        }

        private IEnumerator Fade(float to)
        {
            var from = outline.color.a;
            for (var t = 0f; t < FadeDuration; t += Time.deltaTime)
            {
                SetAlpha(Mathf.Lerp(from, to, t / FadeDuration));
                yield return null;
            }

            SetAlpha(to);
        }

        private void SetAlpha(float alpha)
        {
            // 씬이 닫힐 때는 다른 오브젝트가 먼저 사라졌을 수 있다.
            if (outline != null) outline.color = new Color(1f, 1f, 1f, alpha);
            if (nameplate != null) nameplate.color = new Color(1f, 1f, 1f, alpha);
            if (nameplateLabel != null) nameplateLabel.alpha = alpha;
        }
    }
}
