using System;
using System.Collections;
using NotMyCompanion.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 전투에 선 한 명: 그림, 이름, 체력 막대, 열 번호, 차례·대상 테두리.
    /// 체력은 연출 순서에 맞춰 SetHealth로만 바꾼다 (CombatUnit의 체력은 행동이 끝난 값이다).
    /// </summary>
    public class BattleUnitView : MonoBehaviour
    {
        public const float Width = 184f;
        public const float Height = 400f;

        private const float PortraitScale = 0.34f;

        /// <summary>전신 그림의 키(발바닥~머리 끝). 직업과 관계없이 같다. 가장 긴 창 끝이 칸 위쪽을 넘지 않는 크기다.</summary>
        private const float BodyHeight = 225f;
        private const float GroundY = -80f;

        private static readonly Color BackColor = new Color(0.09f, 0.07f, 0.11f, 0.75f);
        private static readonly Color CurrentColor = new Color(0.95f, 0.88f, 0.70f);
        private static readonly Color EnemyTargetColor = new Color(0.86f, 0.24f, 0.18f);
        private static readonly Color AllyTargetColor = new Color(0.95f, 0.82f, 0.12f);
        private static readonly Color HealedColor = new Color(0.42f, 0.76f, 0.40f);

        // 외곽선 그림의 금빛에 곱하는 색. 흰색이면 캠프 건물의 외곽선과 같은 금색이다.
        private static readonly Color CurrentTint = Color.white;
        private static readonly Color AllyTargetTint = new Color(1f, 1f, 0.10f);
        private static readonly Color HealedTint = new Color(0.40f, 1f, 0.60f);
        private static readonly Color AttackedTint = new Color(1f, 0.26f, 0.22f);
        private static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);
        private static readonly Color DimText = new Color(0.75f, 0.69f, 0.60f);
        private static readonly Color HealthColor = new Color(0.80f, 0.13f, 0.11f);
        private static readonly Color EmptyHealthColor = new Color(0.07f, 0.04f, 0.04f);

        private Image _frame;
        private Image _outline;
        private RectTransform _healthFill;
        private TMP_Text _healthText;
        private TMP_Text _rankText;
        private TMP_Text _hitText;
        private bool _isCurrent;

        public CombatUnit Unit { get; private set; }
        public bool IsAlly { get; private set; }
        public RectTransform Rect => (RectTransform)transform;
        public CanvasGroup Group { get; private set; }

        public static BattleUnitView Create(Transform parent, CombatUnit unit, bool isAlly, Action<BattleUnitView> onClick)
        {
            var root = NewUi("Unit_" + unit.Name, parent);
            root.sizeDelta = new Vector2(Width, Height);
            var view = root.gameObject.AddComponent<BattleUnitView>();
            view.Unit = unit;
            view.IsAlly = isAlly;
            view.Group = root.gameObject.AddComponent<CanvasGroup>();

            var back = root.gameObject.AddComponent<Image>();
            back.sprite = PlaceholderSprites.Rounded;
            back.type = Image.Type.Sliced;
            back.color = BackColor;
            var button = root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => onClick(view));

            var job = unit.Adventurer?.displayIdentity?.job;
            var artSet = unit.Enemy.HasValue ? null : Resources.Load<PortraitArtSet>(PortraitArtSet.ResourcePath);
            var body = artSet != null ? artSet.FullBody(job) : null;
            if (body != null)
            {
                back.color = Color.clear; // 전신 그림은 바닥에 바로 세운다. 누르는 영역은 그대로 남는다.
                view._outline = AddBody(root, body);
            }
            else
            {
                AddPortrait(root, unit, job);
            }

            view._hitText = Label("HitChance", root, 172f, 34f, 26f, LightText);
            Label("Name", root, -102f, 36f, 26f, LightText).text = unit.Name;

            var bar = NewUi("HealthBar", root);
            bar.anchoredPosition = new Vector2(0f, -136f);
            bar.sizeDelta = new Vector2(Width - 24f, 26f);
            AddImage(bar, EmptyHealthColor);
            view._healthFill = NewUi("Fill", bar);
            AddImage(view._healthFill, HealthColor);
            view._healthText = Label("HealthText", bar, 0f, 26f, 20f, LightText);

            view._rankText = Label("Rank", root, -174f, 32f, 22f, DimText);

            var frame = NewUi("Frame", root);
            Stretch(frame);
            view._frame = AddImage(frame, Color.clear);
            view._frame.sprite = PlaceholderSprites.RoundedFrame;
            view._frame.type = Image.Type.Sliced;

            view.SetHealth(unit.Health);
            view.ClearTarget();
            return view;
        }

        /// <summary>화면에 그릴 전신 그림 전체의 크기. 키가 BodyHeight가 되게 한다. 외곽선 그림도 이 크기로 만든다.</summary>
        public static Vector2 BodySize(PortraitArtSet.FullBodyEntry body)
        {
            var art = body.sprite.rect;
            var height = BodyHeight / (body.headTop - body.feet);
            return new Vector2(height * art.width / art.height, height);
        }

        /// <summary>발바닥을 바닥 선에 맞춰 전신 그림을 세우고, 그 뒤에 꺼 둔 외곽선을 돌려준다. 외곽선 그림이 없으면 null.</summary>
        private static Image AddBody(RectTransform root, PortraitArtSet.FullBodyEntry body)
        {
            var size = BodySize(body);
            var center = new Vector2(0f, GroundY + (0.5f - body.feet) * size.y);

            Image outline = null;
            if (body.outline != null)
            {
                var outlineRect = NewUi("Outline", root);
                outlineRect.sizeDelta = size + Vector2.one * (BuildingHoverGlow.OutlineMargin * 2f);
                outlineRect.anchoredPosition = center;
                outline = AddImage(outlineRect, CurrentTint);
                outline.sprite = body.outline;
                outline.enabled = false;
            }

            var rect = NewUi("Body", root);
            rect.sizeDelta = size;
            rect.anchoredPosition = center;
            AddImage(rect, Color.white).sprite = body.sprite;
            return outline;
        }

        /// <summary>전신 그림이 없는 적과 직업은 상반신 그림을 그린다.</summary>
        private static void AddPortrait(RectTransform root, CombatUnit unit, string job)
        {
            var rect = NewUi("Portrait", root);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(PortraitView.Width, PortraitView.Height);
            rect.localScale = Vector3.one * PortraitScale;
            rect.anchoredPosition = new Vector2(0f, -78f);
            var portrait = rect.gameObject.AddComponent<PortraitView>();
            if (unit.Enemy.HasValue) portrait.ShowEnemy(unit.Enemy.Value);
            else portrait.ShowArmored(job);
            foreach (var graphic in rect.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
        }

        public void SetHealth(int health)
        {
            _healthFill.anchorMin = Vector2.zero;
            _healthFill.anchorMax = new Vector2(health / (float)Unit.MaxHealth, 1f);
            _healthFill.offsetMin = _healthFill.offsetMax = Vector2.zero;
            _healthText.text = $"{health}/{Unit.MaxHealth}";
        }

        public void SetRank(int rank) => _rankText.text = $"Rank {rank}";

        public void SetCurrent(bool isCurrent)
        {
            _isCurrent = isCurrent;
            ClearTarget();
        }

        /// <summary>고른 스킬이 닿는 대상으로 표시한다. 명중률이 없는 스킬(회복)이면 hitChance는 null.</summary>
        public void MarkTarget(int? hitChance)
        {
            Highlight(AllyTargetTint, IsAlly ? AllyTargetColor : EnemyTargetColor);
            _hitText.text = hitChance.HasValue ? $"Hit {hitChance}%" : "";
        }

        public void ClearTarget()
        {
            if (_isCurrent) Highlight(CurrentTint, CurrentColor);
            else ClearHighlight();
            _hitText.text = "";
        }

        /// <summary>적의 공격을 받는 동안 그림 윤곽을 붉은 외곽선으로 감싼다. ClearTarget으로 지운다.</summary>
        public void ShowAttacked() => Highlight(AttackedTint, EnemyTargetColor);

        /// <summary>회복되는 순간을 초록색으로 표시한다. ClearTarget으로 지운다.</summary>
        public void ShowHealed() => Highlight(HealedTint, HealedColor);

        /// <summary>전신 그림은 윤곽을 따라 외곽선으로, 외곽선 그림이 없으면(적) 칸의 테두리로 표시한다.</summary>
        private void Highlight(Color outlineTint, Color frameColor)
        {
            if (_outline == null)
            {
                _frame.color = frameColor;
                return;
            }

            _outline.color = outlineTint;
            _outline.enabled = true;
        }

        private void ClearHighlight()
        {
            _frame.color = Color.clear;
            if (_outline != null) _outline.enabled = false;
        }

        /// <summary>
        /// 그림 위로 떠오르며 사라지는 글자 (피해량, 회복량, 빗나감).
        /// 여기서 돌리므로 도중에 죽어 사라지면 글자의 연출도 함께 멈춘다.
        /// </summary>
        public void ShowFloat(string text, Color color, float size, float duration)
            => StartCoroutine(Float(text, color, size, duration));

        private IEnumerator Float(string text, Color color, float size, float duration)
        {
            var label = Label("Float", transform, 90f, 60f, size, color);
            label.text = text;
            label.fontStyle = FontStyles.Bold;
            label.enableAutoSizing = false;
            var group = label.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            var from = label.rectTransform.anchoredPosition;
            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                var p = t / duration;
                label.rectTransform.anchoredPosition = from + new Vector2(0f, 80f * p);
                group.alpha = Mathf.Clamp01((1f - p) * 2f);
                yield return null;
            }

            Destroy(label.gameObject);
        }

        private static RectTransform NewUi(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static Image AddImage(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Label(string name, Transform parent, float y, float height, float size, Color color)
        {
            var rect = NewUi(name, parent);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(Width - 12f, height);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = size * 0.6f;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return label;
        }
    }
}
