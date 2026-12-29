using System.Linq;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>고른 장착 아이템의 상세 설명. 상점과 대장간에서는 아래쪽에 가격과 버튼이, 용병 상세 창에서는 장착·해제 버튼이 있다.</summary>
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
        [SerializeField] private TMP_Text effectText;
        [SerializeField] private TMP_Text descriptionText;

        [Tooltip("상점과 대장간에만 있다")]
        [SerializeField] private TMP_Text priceText;
        [Header("인벤토리 창에는 없다")]
        [SerializeField] private Button tradeButton;
        [SerializeField] private TMP_Text tradeLabel;

        private static readonly Color PriceColor = new Color(0.98f, 0.84f, 0.56f);
        private static readonly Color TooExpensiveColor = new Color(0.93f, 0.45f, 0.38f);

        private const string GoodColor = "#9ED18C";
        private const string BadColor = "#EE7361";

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
            effectText.text = string.Join("\n", EquipmentCatalog.EffectsOf(item)
                .Select(effect => $"<color={(effect.Amount > 0 ? GoodColor : BadColor)}>{EquipmentCatalog.TextOf(effect)}</color>"));
            descriptionText.text = EquipmentCatalog.DescriptionOf(item);
        }

        /// <summary>대장간에서 고른 아이템. 등급과 효과를 "지금→다음"으로 보여 준다. 가장 높은 등급이면 지금 것만 보여 준다.</summary>
        /// <param name="wearer">장착한 용병. 없으면 null.</param>
        /// <param name="description">아이템의 설명 대신 보여 줄 글.</param>
        public void ShowUpgrade(EquipmentItem item, AdventurerData wearer, string description)
        {
            Show(item);
            if (wearer != null) kindText.text += " · " + GameText.Get("camp.blacksmith.wearer", ("name", wearer.displayIdentity.NameText));
            descriptionText.text = description;
            priceText.text = "";
            if (EquipmentCatalog.IsMaxRarity(item)) return;

            var next = EquipmentCatalog.Upgraded(item);
            rarityText.text = $"{EquipmentCatalog.NameOf(item.rarity)}→<color=#{ColorUtility.ToHtmlStringRGB(EquipmentArt.ColorOf(next.rarity))}>{EquipmentCatalog.NameOf(next.rarity)}</color>";
            effectText.text = string.Join("\n", EquipmentCatalog.EffectsOf(item).Zip(EquipmentCatalog.EffectsOf(next), (now, then) =>
                $"<color={(now.Amount > 0 ? GoodColor : BadColor)}>{EquipmentCatalog.TextOf(now, then)}</color>"));
        }

        /// <summary>가격과 거래 버튼을 바꾼다.</summary>
        /// <param name="label">버튼의 글자.</param>
        /// <param name="affordable">골드가 충분한지. 모자라면 가격이 빨갛다.</param>
        public void ShowTrade(string label, int price, bool canTrade, bool affordable)
        {
            ShowAction(label, canTrade);
            priceText.text = GoldText(price);
            priceText.color = PriceColorOf(affordable);
        }

        /// <summary>설명 아래의 버튼을 바꾼다.</summary>
        public void ShowAction(string label, bool canUse)
        {
            tradeLabel.text = label;
            tradeButton.interactable = canUse;
        }

        public static string GoldText(int amount) => GameText.Get("camp.infirmary.upgrade_cost", ("cost", amount));

        public static Color PriceColorOf(bool affordable) => affordable ? PriceColor : TooExpensiveColor;
    }
}
