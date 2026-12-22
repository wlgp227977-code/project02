using System.Collections.Generic;
using NotMyCompanion.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 치료소 창 (3칸씩 3줄). 열려 있어도 용병 목록과 파티 칸은 가리지 않아 서로 끌어 옮길 수 있다.
    /// 끌어 놓기와 상세 열기는 CampView가 처리한다.
    /// </summary>
    public class InfirmaryPanel : MonoBehaviour
    {
        private const float RosterWidth = 430f;
        private const float EdgeMargin = 10f;

        [Tooltip("왼쪽 위부터 오른쪽 아래 순서")]
        [SerializeField] private InfirmarySlotView[] slots = new InfirmarySlotView[0];
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text openSlotsText;
        [SerializeField] private Button upgradeButton;
        [SerializeField] private TMP_Text upgradeLabel;

        public IReadOnlyList<InfirmarySlotView> Slots => slots;
        public Button CloseButton => closeButton;
        public Button UpgradeButton => upgradeButton;
        public bool IsOpen => gameObject.activeSelf;

        public void SetOpen(bool open) => gameObject.SetActive(open);

        public void Show(GameState state, string selectedId)
        {
            foreach (var slot in slots)
            {
                var patient = state.GetAtInfirmarySlot(slot.Slot);
                slot.Show(patient, patient != null && patient.id == selectedId, slot.Slot <= state.OpenInfirmarySlots);
            }

            openSlotsText.text = $"Open Beds  <b>{state.OpenInfirmarySlots}/{GameRules.InfirmarySlots}</b>";
            upgradeButton.interactable = state.CanUpgradeInfirmary;
            // 골드가 모자라면 비용을 붉게 보여 준다.
            var cost = $"{state.InfirmaryUpgradeCost:N0} Gold";
            if (!state.CanUpgradeInfirmary) cost = $"<color=#EE7361>{cost}</color>";
            upgradeLabel.text = state.IsInfirmaryFullyUpgraded ? "Fully Upgraded" : $"Upgrade\n<size=80%>{cost}</size>";
        }

        /// <summary>화면 비율이 달라 자리가 모자라면 목록과 화면 위쪽을 넘지 않게 창을 줄인다.</summary>
        private void OnEnable()
        {
            var panel = (RectTransform)transform;
            var screen = ((RectTransform)GetComponentInParent<Canvas>().transform).rect;
            var bottom = ((RectTransform)panel.parent).anchoredPosition.y + panel.anchoredPosition.y;
            var heightRoom = screen.height - bottom - EdgeMargin;
            var rightRoom = screen.width / 2f - RosterWidth - EdgeMargin - panel.anchoredPosition.x;
            var scale = Mathf.Min(1f, heightRoom / panel.sizeDelta.y, rightRoom / (panel.sizeDelta.x / 2f));
            panel.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
