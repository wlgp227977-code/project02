using NotMyCompanion.Combat;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>탐험 화면 왼쪽 아래에서 용병 한 명의 얼굴, 이름, 능력치를 보여 준다. 장착 아이템은 그림으로만 보이고, 등급은 테두리의 색으로 알린다.</summary>
    public class MemberPanel : MonoBehaviour
    {
        [SerializeField] private RectTransform faceArea;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text jobText;
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private TMP_Text stressText;
        [Tooltip("속도, 공격력, 회피, 치명타, 방어율, 기절 저항 순서")]
        [SerializeField] private TMP_Text[] statTexts = new TMP_Text[0];

        [Header("장착 아이템: 무기, 방어구, 장신구 2개 순서")]
        [Tooltip("그림이 들어가는 곳. 비워 둔다")]
        [SerializeField] private RectTransform[] equipmentIcons = new RectTransform[0];
        [Tooltip("장착하지 않았을 때 보이는 흐린 그림")]
        [SerializeField] private GameObject[] emptyEquipment = new GameObject[0];
        [SerializeField] private Outline[] equipmentEdges = new Outline[0];

        private static readonly Color EmptyEdgeColor = new Color(0.34f, 0.25f, 0.18f);

        private RectTransform _face;
        private (string job, bool isRevealed) _faceOf;

        /// <param name="health">보여 줄 체력. 방에서는 전투용 값(CombatUnit)이 보유 용병보다 늦으므로 따로 받는다.</param>
        /// <param name="stress">보여 줄 스트레스.</param>
        public void Show(CombatUnit unit, int health, int stress)
        {
            var identity = unit.Adventurer.displayIdentity;
            ShowFace(identity.job, unit.IsRevealed);
            nameText.text = unit.Name;
            jobText.text = unit.IsRevealed ? GameText.Get("battle.unit.doppelganger") : identity.JobText;
            healthText.text = $"{health}/{unit.MaxHealth}";
            stressText.text = $"{stress}/{GameRules.MaxStress}";

            var stats = unit.Stats;
            statTexts[0].text = stats.Speed.ToString();
            statTexts[1].text = $"{stats.AttackRange.min}-{stats.AttackRange.max}";
            statTexts[2].text = $"{stats.Dodge}%";
            statTexts[3].text = $"{stats.Critical}%";
            statTexts[4].text = $"{stats.Protection}%";
            statTexts[5].text = $"{stats.StunResistance}%";

            for (var i = 0; i < equipmentIcons.Length; i++)
            {
                var item = i < 2 ? unit.Adventurer.EquippedIn((EquipmentKind)i, 0) : unit.Adventurer.EquippedIn(EquipmentKind.Trinket, i - 2);
                foreach (Transform part in equipmentIcons[i]) Destroy(part.gameObject);
                emptyEquipment[i].SetActive(item == null);
                equipmentEdges[i].effectColor = item == null ? EmptyEdgeColor : EquipmentArt.ColorOf(item.rarity);
                if (item != null) EquipmentArt.Draw(EquipmentCatalog.KindOf(item), item.rarity, equipmentIcons[i]);
            }
        }

        private void ShowFace(string job, bool isRevealed)
        {
            if (_face != null && _faceOf == (job, isRevealed)) return;
            if (_face != null) Destroy(_face.gameObject);
            _faceOf = (job, isRevealed);
            var size = faceArea.rect.height;
            _face = isRevealed ? FaceThumbnail.CreateMonster(faceArea, size) : FaceThumbnail.CreateArmored(faceArea, size, job);
        }
    }
}
