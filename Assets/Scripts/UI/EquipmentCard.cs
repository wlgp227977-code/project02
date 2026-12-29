using NotMyCompanion.Core;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>누르면 상세 설명(EquipmentDetail)이 나오는 장착 아이템 칸. 작은 칸에는 그림만 있고 등급은 테두리의 색으로 알린다.</summary>
    public class EquipmentCard : MonoBehaviour
    {
        [SerializeField] private Button button;
        [Tooltip("등급의 색으로 칠하는 테두리")]
        [SerializeField] private Outline edge;
        [Tooltip("그림이 들어가는 곳. 비워 둔다")]
        [SerializeField] private RectTransform icon;
        [Tooltip("작은 칸에는 없다")]
        [SerializeField] private TMP_Text rarityText;
        [Tooltip("작은 칸에는 없다")]
        [SerializeField] private TMP_Text nameText;

        private static readonly Color EmptyEdgeColor = new Color(0.34f, 0.25f, 0.18f);
        private static readonly Color NormalColor = new Color(0.13f, 0.10f, 0.09f);
        private static readonly Color SelectedColor = new Color(0.40f, 0.29f, 0.18f);

        public Button Button => button;

        /// <param name="item">없으면 null. 누를 수 없는 빈칸이 된다.</param>
        public void Show(EquipmentItem item, bool selected)
        {
            foreach (Transform part in icon) Destroy(part.gameObject);
            button.interactable = item != null;
            button.image.color = selected ? SelectedColor : NormalColor;
            edge.effectColor = item == null ? EmptyEdgeColor : EquipmentArt.ColorOf(item.rarity);
            if (rarityText != null) rarityText.text = item == null ? "" : EquipmentCatalog.NameOf(item.rarity);
            if (nameText != null) nameText.text = item == null ? "" : EquipmentCatalog.NameOf(item);
            if (item == null) return;
            if (rarityText != null) rarityText.color = EquipmentArt.ColorOf(item.rarity);
            EquipmentArt.Draw(EquipmentCatalog.KindOf(item), item.rarity, icon);
        }
    }
}
