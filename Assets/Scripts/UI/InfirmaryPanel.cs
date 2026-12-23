using System.Collections.Generic;
using NotMyCompanion.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 치료소 창 (3칸씩 3줄). 열려 있어도 용병 목록과 파티 칸은 가리지 않아 서로 끌어 옮길 수 있다.
    /// 끌어 놓기와 빼기는 CampView가 처리한다.
    /// </summary>
    public class InfirmaryPanel : MonoBehaviour
    {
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

        /// <param name="selectedId">상세 창이 열려 있는 용병.</param>
        /// <param name="removeId">칸 가운데에 빼기 버튼을 보여 줄 용병.</param>
        public void Show(GameState state, string selectedId, string removeId)
        {
            foreach (var slot in slots)
            {
                var patient = state.GetAtInfirmarySlot(slot.Slot);
                var showRemove = patient != null && patient.id == removeId;
                slot.Show(patient, showRemove || (patient != null && patient.id == selectedId),
                    slot.Slot <= state.OpenInfirmarySlots, showRemove);
            }

            openSlotsText.text = GameText.Get("camp.infirmary.open_beds",
                ("open", state.OpenInfirmarySlots), ("max", GameRules.InfirmarySlots));
            upgradeButton.interactable = state.CanUpgradeInfirmary;
            // 골드가 모자라면 비용을 붉게 보여 준다.
            var cost = GameText.Get("camp.infirmary.upgrade_cost", ("cost", state.InfirmaryUpgradeCost));
            if (!state.CanUpgradeInfirmary) cost = $"<color=#EE7361>{cost}</color>";
            upgradeLabel.text = state.IsInfirmaryFullyUpgraded
                ? GameText.Get("camp.infirmary.fully_upgraded")
                : $"{GameText.Get("camp.infirmary.upgrade")}\n<size=80%>{cost}</size>";
        }

        private void OnEnable() => CampPanelFit.Fit((RectTransform)transform);
    }
}
