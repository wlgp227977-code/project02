using NotMyCompanion.Core;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>고른 장착 아이템의 상세 설명. 상점에서는 아래쪽에 가격과 거래 버튼이 있다.</summary>
    public class EquipmentDetail : MonoBehaviour
    {
        [Tooltip("고른 것이 있을 때만 보인다")]
        [SerializeField] private GameObject content;
        [Tooltip("고른 것이 없을 때의 안내")]
        [SerializeField] private GameObject hint;
        [Tooltip("그림이 들어가는 곳. 비워 둔다")]
        [SerializeField] private RectTransform icon;
        [SerializeField] private TMP_Text rarityText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text kindText;
        [SerializeField] private TMP_Text descriptionText;

        [Header("상점에만 있다")]
        [SerializeField] private TMP_Text priceText;
        [SerializeField] private Button tradeButton;
        [SerializeField] private TMP_Text tradeLabel;

        private static readonly Color PriceColor = new Color(0.98f, 0.84f, 0.56f);
        private static readonly Color TooExpensiveColor = new Color(0.93f, 0.45f, 0.38f);

        public Button TradeButton => tradeButton;

        /// <param name="item">고른 것이 없으면 null.</param>
        public void Show(EquipmentItem item)
        {
            content.SetActive(item != null);
            hint.SetActive(item == null);
            foreach (Transform part in icon) Destroy(part.gameObject);
            if (item == null) return;

            var kind = EquipmentCatalog.KindOf(item);
            EquipmentArt.Draw(kind, item.rarity, icon);
            rarityText.text = EquipmentCatalog.NameOf(item.rarity);
            rarityText.color = EquipmentArt.ColorOf(item.rarity);
            nameText.text = EquipmentCatalog.NameOf(item);
            kindText.text = EquipmentCatalog.NameOf(kind);
            descriptionText.text = EquipmentCatalog.DescriptionOf(item);
        }

        /// <summary>가격과 거래 버튼을 바꾼다.</summary>
        /// <param name="label">버튼의 글자.</param>
        /// <param name="affordable">골드가 충분한지. 모자라면 가격이 빨갛다.</param>
        public void ShowTrade(string label, int price, bool canTrade, bool affordable)
        {
            tradeLabel.text = label;
            tradeButton.interactable = canTrade;
            priceText.text = GoldText(price);
            priceText.color = PriceColorOf(affordable);
        }

        public static string GoldText(int amount) => GameText.Get("camp.infirmary.upgrade_cost", ("cost", amount));

        public static Color PriceColorOf(bool affordable) => affordable ? PriceColor : TooExpensiveColor;
    }
}
