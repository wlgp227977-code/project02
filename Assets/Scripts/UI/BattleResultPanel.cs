using System;
using System.Collections.Generic;
using NotMyCompanion.Combat;
using NotMyCompanion.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>전투가 끝난 뒤의 결과 창: 승패와 얻은 골드, 얻거나 잃은 장착 아이템, 용병마다 남은 체력 또는 사망.</summary>
    public class BattleResultPanel : MonoBehaviour
    {
        private const float MemberWidth = 200f;
        private const float FaceSize = 130f;

        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private RectTransform memberArea;
        [SerializeField] private Button continueButton;

        private static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);

        private Action _onContinue;
        private BattleOutcome _outcome;
        private bool _enemiesDefeated;
        private int _earnedGold;
        private BattleReport _report;

        public bool IsOpen => gameObject.activeSelf;

        private void Awake() => continueButton.onClick.AddListener(() =>
        {
            continueButton.interactable = false; // 두 번 닫히지 않게 한다.
            _onContinue?.Invoke();
        });

        private void OnEnable() => GameSettings.LanguageChanged += Redraw;

        private void OnDisable() => GameSettings.LanguageChanged -= Redraw;

        /// <param name="earnedGold">쓰러뜨린 적의 골드를 합한 값. 0이면 보여 주지 않는다.</param>
        public void Show(BattleOutcome outcome, bool enemiesDefeated, int earnedGold, BattleReport report, Action onContinue)
        {
            _onContinue = onContinue;
            _outcome = outcome;
            _enemiesDefeated = enemiesDefeated;
            _earnedGold = earnedGold;
            _report = report;
            continueButton.interactable = true;
            Redraw();
            gameObject.SetActive(true);
        }

        private void Redraw()
        {
            switch (_outcome)
            {
                case BattleOutcome.Victory:
                    titleText.text = GameText.Get("battle.result.victory.title");
                    summaryText.text = GameText.Get("battle.result.victory.summary");
                    break;
                case BattleOutcome.Escaped:
                    titleText.text = GameText.Get("battle.result.escaped.title");
                    summaryText.text = GameText.Get(_enemiesDefeated
                        ? "battle.result.escaped.cleared_summary"
                        : "battle.result.escaped.summary");
                    break;
                default:
                    titleText.text = GameText.Get("battle.result.defeat.title");
                    summaryText.text = GameText.Get("battle.result.defeat.summary");
                    break;
            }

            var rewards = new List<string>();
            if (_earnedGold > 0) rewards.Add(GameText.Get("battle.result.gold", ("amount", _earnedGold)));
            if (_report.Reward != null) rewards.Add(EquipmentArt.ColoredNameOf(_report.Reward));
            if (_report.LostEquipment > 0)
                rewards.Add($"<color=#EE7361>{GameText.Get("battle.result.equipment_lost", ("count", _report.LostEquipment))}</color>");
            goldText.text = string.Join("   ", rewards);

            foreach (Transform child in memberArea) Destroy(child.gameObject);
            var members = _report.Members;
            for (var i = 0; i < members.Count; i++)
                AddMember(members[i], ((members.Count - 1) * 0.5f - i) * MemberWidth); // 전투 화면처럼 오른쪽이 1열이다.
        }

        public void Hide() => gameObject.SetActive(false);

        private void AddMember(BattleMemberResult member, float x)
        {
            var root = new GameObject("Member", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(memberArea, false);
            root.anchoredPosition = new Vector2(x, 0f);

            var identity = member.Adventurer.displayIdentity;
            var face = FaceThumbnail.CreateArmored(root, FaceSize, identity.job);
            face.anchoredPosition = new Vector2(0f, 45f);
            var gone = member.Died || member.Vanished;
            if (gone) face.gameObject.AddComponent<CanvasGroup>().alpha = 0.3f;

            Label(root, identity.NameText, -45f, 28f, FontStyles.Bold);
            Label(root, gone ? $"<color=#EE7361>{GameText.Get(member.Died ? "battle.result.died" : "battle.result.vanished")}</color>" : RosterRow.HealthText(member.Adventurer), -82f, 26f, FontStyles.Normal);
            var change = member.HealthAfter - member.HealthBefore;
            if (!gone && change != 0) Label(root, $"({change:+0;-0})", -114f, 22f, FontStyles.Normal);
        }

        private static void Label(Transform parent, string text, float y, float size, FontStyles style)
        {
            var rect = new GameObject("Label", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(MemberWidth - 12f, 36f);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = size * 0.6f;
            label.fontStyle = style;
            label.color = LightText;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
        }
    }
}
