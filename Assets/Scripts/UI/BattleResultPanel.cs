using System;
using System.Collections.Generic;
using NotMyCompanion.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>전투가 끝난 뒤의 결과 창: 승패와 용병마다 남은 체력 또는 사망.</summary>
    public class BattleResultPanel : MonoBehaviour
    {
        private const float MemberWidth = 200f;
        private const float FaceSize = 130f;

        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private RectTransform memberArea;
        [SerializeField] private Button continueButton;

        private static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);

        private Action _onContinue;

        private void Awake() => continueButton.onClick.AddListener(() =>
        {
            continueButton.interactable = false; // 두 번 닫히지 않게 한다.
            _onContinue?.Invoke();
        });

        public void Show(BattleOutcome outcome, IReadOnlyList<BattleMemberResult> members, Action onContinue)
        {
            _onContinue = onContinue;
            continueButton.interactable = true;
            switch (outcome)
            {
                case BattleOutcome.Victory:
                    titleText.text = "Victory";
                    summaryText.text = "All enemies have been defeated.";
                    break;
                case BattleOutcome.Escaped:
                    titleText.text = "Escaped";
                    summaryText.text = "The party got away. The enemies are still there.";
                    break;
                default:
                    titleText.text = "Defeat";
                    summaryText.text = "The whole party has fallen.";
                    break;
            }

            foreach (Transform child in memberArea) Destroy(child.gameObject);
            for (var i = 0; i < members.Count; i++)
                AddMember(members[i], (i - (members.Count - 1) * 0.5f) * MemberWidth);
            gameObject.SetActive(true);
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
            if (member.Died) face.gameObject.AddComponent<CanvasGroup>().alpha = 0.3f;

            Label(root, identity.name, -45f, 28f, FontStyles.Bold);
            Label(root, member.Died ? "<color=#EE7361>Died</color>" : RosterRow.HealthText(member.Adventurer), -82f, 26f, FontStyles.Normal);
            var change = member.HealthAfter - member.HealthBefore;
            if (!member.Died && change != 0) Label(root, $"({change:+0;-0})", -114f, 22f, FontStyles.Normal);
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
