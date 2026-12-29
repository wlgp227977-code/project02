using System;
using NotMyCompanion.Core;
using TMPro;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 캠프의 상점 창. 구매 탭에는 진열된 물건이, 판매 탭에는 가진 장착 아이템이 나온다.
    /// 물건을 누르면 옆에 상세 설명이 나오고, 그 아래의 버튼을 눌러야 거래한다. 거래의 처리는 CampView가 한다.
    /// </summary>
    public class ShopPanel : CampWindow
    {
        [Tooltip("구매, 판매")]
        [SerializeField] private PanelTabs tabs;

        [Header("구매: GameState.shopGoods의 순서")]
        [SerializeField] private EquipmentCard[] goodsCards = new EquipmentCard[0];
        [Tooltip("팔린 물건을 흐리게 한다")]
        [SerializeField] private CanvasGroup[] contents = new CanvasGroup[0];
        [SerializeField] private TMP_Text[] priceTexts = new TMP_Text[0];
        [SerializeField] private EquipmentDetail goodsDetail;
        [Tooltip("물건이 바뀔 때까지 남은 날. 인벤토리가 가득 차면 그것을 알린다")]
        [SerializeField] private TMP_Text buyNotice;

        [Header("판매: GameState.equipment의 순서")]
        [SerializeField] private EquipmentCard[] ownedCards = new EquipmentCard[0];
        [SerializeField] private EquipmentDetail ownedDetail;
        [Tooltip("파는 값의 안내. 가진 것이 없으면 그것을 알린다")]
        [SerializeField] private TMP_Text sellNotice;

        private const float SoldAlpha = 0.35f;
        private const int None = -1;

        private GameState _state;
        private int _goods = None; // 구매 탭에서 고른 물건
        private int _owned = None; // 판매 탭에서 고른 아이템

        /// <summary>구매 버튼을 눌렀다. 진열된 물건의 번호를 알린다.</summary>
        public event Action<int> BuyClicked;

        /// <summary>판매 버튼을 눌렀다. 가진 아이템의 번호를 알린다.</summary>
        public event Action<int> SellClicked;

        private void Awake()
        {
            for (var i = 0; i < goodsCards.Length; i++)
            {
                var index = i;
                goodsCards[i].Button.onClick.AddListener(() =>
                {
                    _goods = index;
                    ShowGoods();
                });
            }

            for (var i = 0; i < ownedCards.Length; i++)
            {
                var index = i;
                ownedCards[i].Button.onClick.AddListener(() =>
                {
                    _owned = index;
                    ShowOwned();
                });
            }

            goodsDetail.TradeButton.onClick.AddListener(() => BuyClicked?.Invoke(_goods));
            ownedDetail.TradeButton.onClick.AddListener(() =>
            {
                var index = _owned;
                _owned = None; // 팔면 뒤의 번호가 밀려 다른 아이템을 가리키게 된다.
                SellClicked?.Invoke(index);
            });
        }

        /// <summary>열 때마다 아무것도 고르지 않은 구매 탭부터 보여 준다.</summary>
        public override void SetOpen(bool open)
        {
            _goods = _owned = None;
            base.SetOpen(open);
            if (open) tabs.Open(0);
        }

        public void Show(GameState state)
        {
            _state = state;
            ShowGoods();
            ShowOwned();
        }

        private void ShowGoods()
        {
            for (var i = 0; i < goodsCards.Length; i++)
            {
                var goods = _state.shopGoods[i];
                var price = EquipmentCatalog.PriceOf(goods.item);
                goodsCards[i].Show(goods.item, i == _goods);
                contents[i].alpha = goods.isSold ? SoldAlpha : 1f;
                priceTexts[i].text = goods.isSold ? GameText.Get("camp.shop.sold") : EquipmentDetail.GoldText(price);
                priceTexts[i].color = EquipmentDetail.PriceColorOf(goods.isSold || _state.gold >= price);
            }

            buyNotice.text = _state.IsEquipmentFull ? GameText.Get("camp.shop.full")
                : GameText.Get("camp.shop.restock", ("days", _state.DaysUntilRestock));

            var selected = _goods == None ? null : _state.shopGoods[_goods];
            goodsDetail.Show(selected?.item);
            if (selected == null) return;
            var cost = EquipmentCatalog.PriceOf(selected.item);
            goodsDetail.ShowTrade(GameText.Get(selected.isSold ? "camp.shop.sold" : "camp.shop.buy"), cost,
                _state.CanBuyEquipment(_goods), selected.isSold || _state.gold >= cost);
        }

        private void ShowOwned()
        {
            var items = _state.equipment;
            if (_owned >= items.Count) _owned = None;
            for (var i = 0; i < ownedCards.Length; i++) ownedCards[i].Show(i < items.Count ? items[i] : null, i == _owned);

            sellNotice.text = items.Count == 0 ? GameText.Get("camp.inventory.empty")
                : GameText.Get("camp.shop.sell_hint", ("percent", GameRules.EquipmentSellPercent));

            var selected = _owned == None ? null : items[_owned];
            ownedDetail.Show(selected);
            if (selected != null) ownedDetail.ShowTrade(GameText.Get("camp.shop.sell"), EquipmentCatalog.SellPriceOf(selected), true, true);
        }
    }
}
