using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Combat;
using NotMyCompanion.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 전투에 선 한 명: 그림, 이름, 체력 막대, 스트레스 막대(용병만), 차례·대상 테두리.
    /// 체력과 스트레스는 연출 순서에 맞춰 SetHealth, SetStress로만 바꾼다 (CombatUnit에는 행동이 끝난 값이 있다).
    /// UI가 아니라 월드(BattleStage)에 선다. 크기와 위치의 숫자는 UI와 같은 단위이고 WorldSprite가 월드 단위로 바꾼다.
    /// </summary>
    public class BattleUnitView : MonoBehaviour, IPointerClickHandler
    {
        private const float Height = 450f;
        private const float PanelY = 25f; // 칸의 가운데. 키가 큰 그림에 맞춰 위로 치우친다.

        // 열 사이의 간격. 용병은 적보다 촘촘히 선다.
        private const float AllyRankPitch = 165f;
        private const float EnemyRankPitch = 200f;
        private const float RankGap = 16f; // 이웃한 칸 사이의 틈

        private const float BarMargin = 24f;
        private const float BarY = -128f;
        private const float BarHeight = 10f;
        private const float StressBarY = -139f;
        private const float StressBarHeight = 6f;
        private const float FloatRise = 80f;

        // 유닛 안에서 그리는 순서. 유닛끼리의 순서는 SortingGroup이 정한다.
        private const int GlowOrder = -1;
        private const int BackOrder = 0;
        private const int OutlineOrder = 1;
        private const int BodyOrder = 2; // 임시 도형은 부품마다 1씩 커진다.
        private const int BarOrder = 100;
        private const int TextOrder = 102;
        private const int FrameOrder = 103;
        private const int PickOrder = 104;
        private const int FloatOrder = 105;

        private const float PortraitScale = 0.34f;

        // 걸린 효과는 그림 왼쪽에 위에서부터 한 줄씩 쌓는다.
        private static readonly Vector2 BadgeSize = new Vector2(84f, 24f);
        // 칸의 왼쪽 끝에서 효과 가운데까지. 용병은 칸이 좁아 그림을 덜 가리게 끝에 건다.
        private const float AllyBadgeInset = 0f;
        private const float EnemyBadgeInset = 16f;
        private const float BadgeTop = 120f;
        private const float BadgeSpacing = 27f;

        /// <summary>그림을 구울 때 기준으로 삼는 키(발바닥~머리 끝). 직업과 관계없이 같고, 큰 적만 배율(FullBodyEntry.scale)을 곱한다. 바꾸면 외곽선과 움직이는 그림을 다시 구워야 한다.</summary>
        public const float BodyHeight = 225f;

        /// <summary>구운 크기에 곱해 화면에 보이는 크기를 정하는 배율. 용병과 적에게 똑같이 쓰고, 그림을 다시 굽지 않아도 된다.</summary>
        public const float DisplayScale = 1.2f;
        private const float GroundY = -80f;

        /// <summary>유닛의 가운데에서 발바닥까지의 높이 (월드 단위).</summary>
        public const float FeetY = GroundY / BattleStage.PixelsPerUnit;

        private const float HiddenAlpha = 0.35f;

        // 붕괴하거나 각성한 용병을 확대했을 때 (ResolveCloseup) 그림 뒤의 빛과 머리 위의 큰 글자. 확대하기 전의 크기다.
        private static readonly Vector2 ResolveGlowSize = new Vector2(420f, 460f);
        private const float ResolveGlowAlpha = 0.6f;
        private const float ResolveTextGap = 20f; // 머리 끝에서 글자 가운데까지
        private const float ResolveTextSize = 30f;

        private static readonly Color BackColor = new Color(0.09f, 0.07f, 0.11f, 0.75f);
        private static readonly Color CurrentColor = new Color(0.95f, 0.88f, 0.70f);
        private static readonly Color EnemyTargetColor = new Color(0.86f, 0.24f, 0.18f);
        private static readonly Color AllyTargetColor = new Color(0.95f, 0.82f, 0.12f);
        private static readonly Color PickableColor = new Color(1f, 1f, 1f, 0.35f);
        private static readonly Color PickedColor = new Color(1f, 0.16f, 0.12f);
        private static readonly Color HealedColor = new Color(0.42f, 0.76f, 0.40f);

        // 외곽선 그림의 금빛에 곱하는 색. 흰색이면 캠프 건물의 외곽선과 같은 금색이다.
        private static readonly Color CurrentTint = Color.white;
        private static readonly Color AllyTargetTint = new Color(1f, 1f, 0.10f);
        private static readonly Color HealedTint = new Color(0.40f, 1f, 0.60f);
        private static readonly Color AttackedTint = new Color(1f, 0.26f, 0.22f);
        private static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);
        private static readonly Color HungryColor = new Color(1f, 0.66f, 0.24f);
        private static readonly Color RevealedColor = new Color(0.95f, 0.36f, 0.26f);
        private static readonly Color RevealedBodyTint = new Color(0.72f, 0.48f, 0.66f);
        private static readonly Color CollapsedColor = new Color(0.80f, 0.55f, 1f);
        private static readonly Color AwakenedColor = new Color(1f, 0.90f, 0.45f);
        private static readonly Color PhaseTwoColor = new Color(0.55f, 0.95f, 0.45f);
        private static readonly Color PhaseTwoBodyTint = new Color(0.72f, 0.95f, 0.70f);
        private static readonly Color BadgeColor = new Color(0.07f, 0.05f, 0.08f, 0.85f);
        private static readonly Color StunColor = new Color(1f, 0.88f, 0.40f);
        private static readonly Color BleedingColor = new Color(1f, 0.42f, 0.36f);
        private static readonly Color PoisonColor = new Color(0.62f, 0.86f, 0.32f);
        private static readonly Color BuffColor = new Color(0.55f, 0.80f, 1f);
        private static readonly Color DebuffColor = new Color(0.90f, 0.58f, 0.95f);
        private static readonly Color HealthColor = new Color(0.80f, 0.13f, 0.11f);
        private static readonly Color StressColor = new Color(0.46f, 0.32f, 0.72f);
        private static readonly Color EmptyHealthColor = new Color(0.07f, 0.04f, 0.04f);

        private SpriteRenderer _frame;
        private SpriteRenderer _pickFrame; // 치트로 죽일 대상을 고를 때만 보인다.
        private SpriteRenderer _outline;
        private SpriteRenderer _body; // 전신 그림이 없으면 null
        private BodyAnimator _animator; // 움직이는 그림이 없으면 null
        private Transform _healthFill;
        private Action<BattleUnitView> _onClick;
        private Transform _stressFill; // 적이면 null
        private TMP_Text _nameText;
        private TMP_Text _hitText;
        private TMP_Text _statusText;
        private readonly List<GameObject> _badges = new List<GameObject>();
        private string _badgeText = "";

        // 언어가 바뀌면 글자를 다시 쓰도록 보여 주고 있는 값을 기억한다.
        private int? _hitChance;
        private Func<string> _status;
        private CombatStatus[] _shownStatuses = Array.Empty<CombatStatus>();
        private bool _isHidden; // 숨은 적이라 그림이 흐린지

        private bool _isCurrent;

        // 공격 연출에서 확대하는 동안에는 그림과 떠오르는 글자만 남긴다.
        private Transform _details; // 이름, 막대, 효과처럼 그림이 아닌 것
        private SortingGroup _sorting;
        private int _sortingOrder;
        private PortraitArtSet _artSet;
        private SpriteRenderer _resolveGlow; // 붕괴나 각성을 확대해 보여 주는 동안에만 있다.
        private TMP_Text _resolveText;
        private string _resolveKey;
        private SpriteRenderer _pose; // 공격·피격 그림. 보이지 않을 때는 null
        private Color _bodyTint = Color.white; // 정체를 드러냈거나 단계가 바뀐 유닛의 색
        private float _brightness = 1f; // 확대한 동안의 밝기. 평소에는 StageLight가 덮어서 어둡게 한다.

        /// <summary>화면에 보이는 체력이나 효과가 바뀌었다.</summary>
        public event Action Changed;

        /// <summary>화면에 보이는 체력. 연출 중에는 CombatUnit의 값이 앞서 있다.</summary>
        public int ShownHealth { get; private set; }

        /// <summary>화면에 보이는 효과.</summary>
        public IReadOnlyList<CombatStatus> ShownStatuses => _shownStatuses;

        public CombatUnit Unit { get; private set; }
        public bool IsAlly { get; private set; }

        /// <summary>용병의 키에 대한 전신 그림의 배율.</summary>
        public float BodyScale { get; private set; } = 1f;

        /// <summary>유닛의 가운데에서 머리 끝까지의 높이 (월드 단위, 확대하기 전).</summary>
        public float HeadHeight => FeetY + BodyHeight * BodyScale * DisplayScale / BattleStage.PixelsPerUnit;

        /// <param name="sortingOrder">유닛끼리 겹칠 때 클수록 앞에 보인다.</param>
        public static BattleUnitView Create(Transform parent, CombatUnit unit, bool isAlly, int sortingOrder, Action<BattleUnitView> onClick)
        {
            var root = new GameObject("Unit_" + unit.Name).transform;
            root.SetParent(parent, false);
            var sorting = root.gameObject.AddComponent<SortingGroup>();
            sorting.sortingOrder = sortingOrder;
            var width = WidthOf(unit, isAlly);
            var area = root.gameObject.AddComponent<BoxCollider2D>();
            area.size = new Vector2(width, Height) / BattleStage.PixelsPerUnit;
            area.offset = new Vector2(0f, PanelY) / BattleStage.PixelsPerUnit;
            var view = root.gameObject.AddComponent<BattleUnitView>();
            view.Unit = unit;
            view.IsAlly = isAlly;
            view._onClick = onClick;
            view._sorting = sorting;
            view._sortingOrder = sortingOrder;
            var details = view._details = new GameObject("Details").transform;
            details.SetParent(root, false);

            var job = unit.Adventurer?.displayIdentity?.job;
            var artSet = Resources.Load<PortraitArtSet>(PortraitArtSet.ResourcePath);
            var body = artSet == null ? null : unit.Enemy.HasValue ? artSet.EnemyBody(unit.Enemy.Value) : artSet.FullBody(job);
            view._artSet = artSet;
            if (body != null)
            {
                view.BodyScale = body.scale;
                (view._body, view._outline) = AddBody(root, body); // 전신 그림은 판 없이 바닥에 바로 세운다.
                var motion = unit.Enemy.HasValue ? artSet.EnemyMotion(unit.Enemy.Value) : artSet.Motion(job);
                if (motion != null) view._animator = Animate(root, motion, view._body, view._outline);
            }
            else
            {
                AddPanel("Back", root, width, PlaceholderSprites.Rounded, BackColor, BackOrder);
                AddPortrait(root, unit, job);
            }

            view._hitText = Label("HitChance", details, width, 217f, 34f, 26f, LightText);
            view._statusText = Label("Status", details, width, 187f, 30f, 24f, HungryColor);
            view._nameText = Label("Name", details, width, -102f, 36f, 26f, LightText);
            view._nameText.text = unit.Name;

            view._healthFill = AddBar("HealthBar", details, width, BarY, BarHeight, HealthColor);

            if (unit.Adventurer != null)
                view._stressFill = AddBar("StressBar", details, width, StressBarY, StressBarHeight, StressColor);

            view._frame = AddPanel("Frame", details, width, PlaceholderSprites.RoundedFrame, Color.clear, FrameOrder);
            view._pickFrame = AddPanel("PickFrame", details, width, PlaceholderSprites.RoundedFrame, Color.clear, PickOrder);

            view.SetHealth(unit.Health);
            view.SetStress(unit.Stress);
            if (unit.IsCollapsed) view.ShowCollapsed();
            else if (unit.IsAwakened) view.ShowAwakened();
            view.ClearTarget();
            return view;
        }

        /// <summary>차지하는 열을 모두 덮는 칸의 폭.</summary>
        private static float WidthOf(CombatUnit unit, bool isAlly) => RankPitch(isAlly) * unit.Size - RankGap;

        private static float RankPitch(bool isAlly) => isAlly ? AllyRankPitch : EnemyRankPitch;

        /// <summary>한 편의 열 사이의 간격 (월드 단위).</summary>
        public static float RankSpacing(bool isAlly) => RankPitch(isAlly) / BattleStage.PixelsPerUnit;

        /// <summary>DisplayScale을 곱하기 전의 전신 그림 전체의 크기. 키가 BodyHeight에 배율을 곱한 값이 되게 한다. 외곽선 그림도 이 크기로 만든다.</summary>
        public static Vector2 BodySize(PortraitArtSet.FullBodyEntry body)
        {
            var art = body.sprite.rect;
            var height = BodyHeight * body.scale / (body.headTop - body.feet);
            return new Vector2(height * art.width / art.height, height);
        }

        /// <summary>발바닥을 바닥 선에 맞춰 전신 그림을 세우고, 그 그림과 뒤에 꺼 둔 외곽선을 돌려준다. 외곽선 그림이 없으면 외곽선은 null.</summary>
        private static (SpriteRenderer body, SpriteRenderer outline) AddBody(Transform root, PortraitArtSet.FullBodyEntry body)
        {
            var size = BodySize(body);
            var center = new Vector2(0f, GroundY + (0.5f - body.feet) * size.y * DisplayScale);

            SpriteRenderer outline = null;
            if (body.outline != null)
            {
                outline = WorldSprite.Create("Outline", root, body.outline, center,
                    (size + Vector2.one * (BuildingHoverGlow.OutlineMargin * 2f)) * DisplayScale, CurrentTint, OutlineOrder);
                outline.enabled = false;
            }

            return (WorldSprite.Create("Body", root, body.sprite, center, size * DisplayScale, Color.white, BodyOrder), outline);
        }

        /// <summary>정지 그림 대신 움직이는 그림을 보인다. 장면마다 발바닥이 기준점이라 바닥 선에 그대로 놓는다.</summary>
        private static BodyAnimator Animate(Transform root, PortraitArtSet.MotionEntry motion, SpriteRenderer body, SpriteRenderer outline)
        {
            foreach (var part in new[] { body, outline })
            {
                part.transform.localPosition = new Vector3(0f, GroundY / BattleStage.PixelsPerUnit, 0f);
                part.transform.localScale = new Vector3(DisplayScale, DisplayScale, 1f);
            }

            var animator = root.gameObject.AddComponent<BodyAnimator>();
            animator.Show(motion, body, outline);
            return animator;
        }

        /// <summary>자리를 옮기는 동안 걷는다. 멈추면 Stand를 부른다.</summary>
        public void Walk(bool toRight)
        {
            if (_animator != null) _animator.Walk(toRight); // 용병 그림은 오른쪽을 본다.
        }

        public void Stand()
        {
            if (_animator != null) _animator.Stand();
        }

        // ------------------------------------------------------------------
        // 확대 연출 (AttackCloseup, ResolveCloseup)
        // ------------------------------------------------------------------

        /// <summary>확대해서 보여 주는 동안 그림만 남기고, 흐린 배경보다 앞에 세운다. 자리와 크기는 부르는 쪽에서 바꾼다.</summary>
        /// <param name="toRight">상대가 오른쪽에 있는지. 같은 편을 공격할 때는 그림을 뒤집어 마주 보게 한다.</param>
        /// <param name="brightness">그림의 밝기 (0~1). 확대한 유닛은 화면을 덮는 어둠보다 앞에 서므로 그림을 직접 어둡게 한다.</param>
        public void EnterCloseup(int sortingOrder, bool toRight, float brightness)
        {
            _sorting.sortingOrder = sortingOrder;
            _details.gameObject.SetActive(false);
            if (_outline != null) _outline.forceRenderingOff = true;
            if (_body != null) _body.flipX = toRight != IsAlly; // 용병 그림은 오른쪽, 적 그림은 왼쪽을 본다.
            _brightness = brightness;
            TintBody(_bodyTint);
        }

        public void LeaveCloseup()
        {
            ClearPose();
            ClearResolve();
            _sorting.sortingOrder = _sortingOrder;
            _details.gameObject.SetActive(true);
            if (_outline != null) _outline.forceRenderingOff = false;
            if (_body != null) _body.flipX = false;
            _brightness = 1f;
            TintBody(_bodyTint);
        }

        /// <summary>확대한 용병 뒤에 빛을, 머리 위에 붕괴·각성 글자를 놓는다. SetResolveAlpha로 서서히 나타나게 하고, LeaveCloseup이 지운다.</summary>
        public void ShowResolve(bool isAwakened)
        {
            ClearResolve();
            var color = isAwakened ? AwakenedColor : CollapsedColor;
            var head = HeadHeight * BattleStage.PixelsPerUnit;
            _resolveGlow = WorldSprite.Create("ResolveGlow", transform, PlaceholderSprites.Glow, new Vector2(0f, (head + GroundY) * 0.5f), ResolveGlowSize, color, GlowOrder);
            _resolveText = WorldText.Create("ResolveText", transform, new Vector2(0f, head + ResolveTextGap), new Vector2(300f, 40f), ResolveTextSize, color, FloatOrder);
            _resolveText.fontStyle = FontStyles.Bold;
            _resolveKey = isAwakened ? "battle.unit.awakened" : "battle.unit.collapsed";
            _resolveText.text = GameText.Get(_resolveKey);
            SetResolveAlpha(0f);
        }

        public void SetResolveAlpha(float alpha)
        {
            var color = _resolveGlow.color;
            color.a = ResolveGlowAlpha * alpha;
            _resolveGlow.color = color;
            _resolveText.alpha = alpha;
        }

        private void ClearResolve()
        {
            if (_resolveGlow == null) return;
            Destroy(_resolveGlow.gameObject);
            Destroy(_resolveText.gameObject);
            _resolveGlow = null;
            _resolveText = null;
        }

        private void TintBody(Color tint)
        {
            _bodyTint = tint;
            if (_body == null) return;
            var color = tint * _brightness;
            color.a = _body.color.a; // 서서히 사라지는 중일 수 있다.
            _body.color = color;
            if (_pose != null) _pose.color = color;
        }

        /// <summary>공격하는 그림으로 바꾼다. 그림이 없으면 평소 그림을 그대로 둔다.</summary>
        public void ShowAttackPose(CombatSkill skill) => ShowPose(_artSet == null ? null : _artSet.AttackPose(ArtKey, skill.Info.Id));

        /// <summary>맞는 그림으로 바꾼다. 그림이 없으면 평소 그림을 그대로 둔다.</summary>
        public void ShowHitPose() => ShowPose(_artSet == null ? null : _artSet.HitPose(ArtKey));

        /// <summary>평소 그림으로 되돌린다.</summary>
        public void ClearPose()
        {
            if (_pose == null) return;
            Destroy(_pose.gameObject);
            _pose = null;
            _body.enabled = true;
        }

        private void ShowPose(PortraitArtSet.PoseEntry pose)
        {
            if (pose == null || _body == null) return;
            ClearPose();
            (_pose, _) = AddBody(transform, pose);
            _pose.color = _body.color;
            _pose.flipX = _body.flipX;
            _body.enabled = false;
        }

        /// <summary>그림 묶음에서 이 유닛을 찾는 이름: 직업이나 적의 종류.</summary>
        private string ArtKey => Unit.Enemy.HasValue ? Unit.Enemy.Value.ToString() : Unit.Adventurer?.displayIdentity?.job;

        /// <summary>전신 그림이 없는 적과 직업은 상반신 그림을 그린다.</summary>
        private static void AddPortrait(Transform root, CombatUnit unit, string job)
        {
            var portrait = new GameObject("Portrait").AddComponent<PortraitView>();
            portrait.transform.SetParent(root, false);
            portrait.transform.localScale = Vector3.one * PortraitScale;
            portrait.transform.localPosition = new Vector3(0f, -78f, 0f) / BattleStage.PixelsPerUnit;
            portrait.FirstSortingOrder = BodyOrder;
            if (unit.Enemy.HasValue) portrait.ShowEnemy(unit.Enemy.Value);
            else portrait.ShowArmored(job);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) _onClick(this);
        }

        public void SetHealth(int health)
        {
            ShownHealth = health;
            Fill(_healthFill, health / (float)Unit.MaxHealth);
            Changed?.Invoke();
        }

        /// <summary>적에게는 스트레스 막대가 없으므로 아무 일도 하지 않는다.</summary>
        public void SetStress(int stress)
        {
            if (_stressFill == null) return;
            Fill(_stressFill, stress / (float)GameRules.MaxStress);
        }

        private static void Fill(Transform fill, float ratio)
        {
            fill.localScale = new Vector3(ratio, 1f, 1f);
            fill.localPosition = new Vector3((ratio - 1f) * 0.5f, 0f, 0f); // 왼쪽 끝에 붙인다.
        }

        /// <summary>언어가 바뀌었을 때 보이는 글자를 다시 쓴다. 떠오르는 글자는 곧 사라지므로 그대로 둔다.</summary>
        public void RefreshTexts()
        {
            _nameText.text = Unit.Name;
            ShowHitChance(_hitChance);
            if (_status != null) _statusText.text = _status();
            if (_resolveText != null) _resolveText.text = GameText.Get(_resolveKey);

            // 사라지는 연출(FadeOut)이 쓰고 있을 수 있으므로 새로 만들지 않고 글자만 바꾼다.
            for (var i = 0; i < _badges.Count; i++)
                _badges[i].GetComponentInChildren<TMP_Text>(true).text = BadgeText(_shownStatuses[i]);
            _badgeText = string.Join("\n", _shownStatuses.Select(BadgeText));
        }

        public void SetCurrent(bool isCurrent)
        {
            _isCurrent = isCurrent;
            ClearTarget();
        }

        /// <summary>고른 스킬이 닿는 대상으로 표시한다. 명중률이 없는 스킬(회복)이면 hitChance는 null.</summary>
        public void MarkTarget(int? hitChance)
        {
            var isHostile = !IsAlly || Unit.IsRevealed;
            Highlight(isHostile ? AttackedTint : AllyTargetTint, isHostile ? EnemyTargetColor : AllyTargetColor);
            ShowHitChance(hitChance);
        }

        private void ShowHitChance(int? hitChance)
        {
            _hitChance = hitChance;
            _hitText.text = hitChance.HasValue ? GameText.Get("battle.unit.hit_chance", ("chance", hitChance.Value)) : "";
        }

        public void ClearTarget()
        {
            if (_isCurrent) Highlight(CurrentTint, CurrentColor);
            else ClearHighlight();
            ShowHitChance(null);
        }

        /// <summary>치트로 죽일 대상 표시. 차례·스킬 표시와 따로 그려서 서로 지우지 않는다.</summary>
        public void ShowPick(bool isPickable, bool isPicked)
        {
            if (_pickFrame == null) return; // 고르는 중에 씬이 닫히면 치트 창보다 먼저 지워져 있을 수 있다.
            _pickFrame.color = isPicked ? PickedColor : isPickable ? PickableColor : Color.clear;
        }

        /// <summary>적의 공격을 받는 동안 그림 윤곽을 붉은 외곽선으로 감싼다. ClearTarget으로 지운다.</summary>
        public void ShowAttacked() => Highlight(AttackedTint, EnemyTargetColor);

        /// <summary>회복되는 순간을 초록색으로 표시한다. ClearTarget으로 지운다.</summary>
        public void ShowHealed() => Highlight(HealedTint, HealedColor);

        /// <summary>배고파하는 도플갱어 표시. 정체를 드러내거나 전투가 끝날 때까지 머리 위에 남는다.</summary>
        public void ShowHungry() => ShowStatus("battle.unit.hungry", HungryColor);

        /// <summary>정체를 드러낸 도플갱어 표시. 머리 위 글자와 그림의 색을 바꾼다.</summary>
        public void ShowRevealed()
        {
            ShowStatus("battle.unit.doppelganger", RevealedColor);
            TintBody(RevealedBodyTint);
        }

        /// <summary>붕괴한 용병 표시. 붕괴가 풀릴 때까지 머리 위에 남는다.</summary>
        public void ShowCollapsed() => ShowStatus("battle.unit.collapsed", CollapsedColor);

        /// <summary>각성한 용병 표시. 전투가 끝날 때까지 머리 위에 남는다.</summary>
        public void ShowAwakened() => ShowStatus("battle.unit.awakened", AwakenedColor);

        /// <summary>머리 위의 표시를 지운다.</summary>
        public void ClearStatus()
        {
            _status = null;
            _statusText.text = "";
        }

        /// <summary>무덤 위에 묻힌 용병의 이름과 남은 체력을 보여 준다.</summary>
        public void ShowBuried(int health)
        {
            ShowStatus(() => GameText.Get("battle.unit.buried", ("name", Unit.Buried.Name), ("health", health), ("max", Unit.Buried.MaxHealth)), HungryColor);
        }

        /// <summary>페이즈 2가 된 보스 표시. 페이즈 2 그림이 생길 때까지 머리 위 글자와 그림의 색으로 보여 준다.</summary>
        public void ShowPhaseTwo()
        {
            ShowStatus("battle.unit.phase_two", PhaseTwoColor);
            TintBody(PhaseTwoBodyTint);
        }

        private void ShowStatus(string key, Color color) => ShowStatus(() => GameText.Get(key), color);

        private void ShowStatus(Func<string> text, Color color)
        {
            _status = text;
            _statusText.text = text();
            _statusText.color = color;
        }

        /// <summary>걸려 있는 효과의 이름과 남은 차례를 보여 준다. 차례로 세지 않는 효과는 이름만 나온다.</summary>
        public void SetStatuses(IReadOnlyList<CombatStatus> statuses)
        {
            SetHidden(!IsAlly && statuses.Any(status => status.Kind == StatusKind.Stealth));
            var texts = statuses.Select(BadgeText).ToArray();
            var all = string.Join("\n", texts);
            if (all == _badgeText) return;
            _badgeText = all;
            _shownStatuses = statuses.ToArray();

            foreach (var badge in _badges)
            {
                badge.SetActive(false); // 지워지기 전에 FadeOut이 찾지 않게 한다.
                Destroy(badge);
            }

            _badges.Clear();
            for (var i = 0; i < texts.Length; i++)
            {
                var badge = new GameObject("Status");
                badge.transform.SetParent(_details, false);
                badge.transform.localPosition = new Vector3((IsAlly ? AllyBadgeInset : EnemyBadgeInset) - WidthOf(Unit, IsAlly) * 0.5f, BadgeTop - BadgeSpacing * i, 0f) / BattleStage.PixelsPerUnit;
                WorldSprite.Create("Back", badge.transform, PlaceholderSprites.Square, Vector2.zero, BadgeSize, BadgeColor, BarOrder);
                var label = Label("Text", badge.transform, BadgeSize.x, 0f, BadgeSize.y, 19f, ColorOf(statuses[i]));
                label.rectTransform.sizeDelta = (BadgeSize - new Vector2(6f, 0f)) / BattleStage.PixelsPerUnit;
                label.text = texts[i];
                _badges.Add(badge);
            }

            Changed?.Invoke();
        }

        /// <summary>숨은 적의 그림을 흐리게 한다. 체력과 글자는 그대로 보인다.</summary>
        private void SetHidden(bool isHidden)
        {
            if (_isHidden == isHidden) return;
            _isHidden = isHidden;
            var change = isHidden ? HiddenAlpha : 1f / HiddenAlpha;
            foreach (var sprite in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sprite == _outline || sprite.transform.IsChildOf(_details)) continue; // 외곽선의 색은 Highlight가 정한다.
                var color = sprite.color;
                color.a *= change;
                sprite.color = color;
            }
        }

        /// <summary>효과의 이름과 남은 차례.</summary>
        public static string BadgeText(CombatStatus status) => status.IsOpenEnded ? NameOf(status) : $"{NameOf(status)} {status.Turns}";

        public static string NameOf(CombatStatus status)
        {
            switch (status.Kind)
            {
                case StatusKind.DamageDealt: return GameText.Get(status.IsHarmful ? "effect.AttackDown" : "effect.AttackUp");
                case StatusKind.DamageTaken: return GameText.Get(status.IsHarmful ? "effect.Marked" : "effect.Guarded");
                default: return GameText.Get($"effect.{status.Kind}");
            }
        }

        public static Color ColorOf(CombatStatus status)
        {
            switch (status.Kind)
            {
                case StatusKind.Stun: return StunColor;
                case StatusKind.Bleeding: return BleedingColor;
                case StatusKind.Poison: return PoisonColor;
                default: return status.IsHarmful ? DebuffColor : BuffColor;
            }
        }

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
            var label = Label("Float", transform, WidthOf(Unit, IsAlly), 120f, 60f, size, color);
            label.text = text;
            label.fontStyle = FontStyles.Bold;
            label.enableAutoSizing = false;
            label.fontSize = size * WorldText.FontScale;
            label.sortingOrder = FloatOrder;
            var from = label.transform.localPosition;
            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                var p = t / duration;
                label.transform.localPosition = from + new Vector3(0f, FloatRise * p / BattleStage.PixelsPerUnit, 0f);
                label.alpha = Mathf.Clamp01((1f - p) * 2f);
                yield return null;
            }

            Destroy(label.gameObject);
        }

        /// <summary>그림과 글자를 모두 서서히 지운다.</summary>
        public IEnumerator FadeOut(float duration) => Fade(1f, 0f, duration);

        /// <summary>보이지 않는 상태에서 서서히 나타난다.</summary>
        public IEnumerator FadeIn(float duration) => Fade(0f, 1f, duration);

        private IEnumerator Fade(float from, float to, float duration)
        {
            var sprites = GetComponentsInChildren<SpriteRenderer>();
            var texts = GetComponentsInChildren<TMP_Text>();
            var spriteAlphas = Array.ConvertAll(sprites, sprite => sprite.color.a);
            var textAlphas = Array.ConvertAll(texts, text => text.alpha);
            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                Apply(Mathf.Lerp(from, to, t / duration));
                yield return null;
            }

            Apply(to);

            void Apply(float alpha)
            {
                for (var i = 0; i < sprites.Length; i++)
                {
                    var color = sprites[i].color;
                    color.a = spriteAlphas[i] * alpha;
                    sprites[i].color = color;
                }

                for (var i = 0; i < texts.Length; i++)
                    if (texts[i] != null) texts[i].alpha = textAlphas[i] * alpha; // 떠오르던 글자는 먼저 사라질 수 있다.
            }
        }

        /// <summary>빈 막대를 만들고 채운 막대를 돌려준다. 채운 막대는 빈 막대의 자식이라 빈 막대에 대한 비율(0~1)로 크기를 정한다.</summary>
        private static Transform AddBar(string name, Transform root, float width, float y, float height, Color color)
        {
            var bar = WorldSprite.Create(name, root, PlaceholderSprites.Square, new Vector2(0f, y),
                new Vector2(width - BarMargin, height), EmptyHealthColor, BarOrder);
            return WorldSprite.Create("Fill", bar.transform, PlaceholderSprites.Square, Vector2.zero, Vector2.one, color, BarOrder + 1).transform;
        }

        /// <summary>유닛의 칸을 꽉 채우는 둥근 판이나 테두리.</summary>
        private static SpriteRenderer AddPanel(string name, Transform root, float width, Sprite sprite, Color color, int order)
        {
            var size = new Vector2(width, Height);
            var panel = WorldSprite.Create(name, root, sprite, new Vector2(0f, PanelY), size, color, order);
            WorldSprite.Slice(panel, size);
            return panel;
        }

        private static TextMeshPro Label(string name, Transform parent, float width, float y, float height, float size, Color color)
            => WorldText.Create(name, parent, new Vector2(0f, y), new Vector2(width - 12f, height), size, color, TextOrder);
    }
}
