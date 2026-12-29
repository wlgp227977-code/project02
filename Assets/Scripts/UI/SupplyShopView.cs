using System;
using System.Linq;
using NotMyCompanion.Core;
using NotMyCompanion.Dungeon;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>던전에 들어가기 직전에 뜨는 보급품 상점. 수량을 정하고 입장을 누르면 한꺼번에 사고 들어간다. 취소하면 아무것도 사지 않는다.</summary>
    public class SupplyShopView : MonoBehaviour
    {
        [Header("SupplyCatalog.All의 순서")]
        [SerializeField] private TMP_Text[] nameTexts = new TMP_Text[0];
        [SerializeField] private TMP_Text[] descriptionTexts = new TMP_Text[0];
        [SerializeField] private TMP_Text[] priceTexts = new TMP_Text[0];
        [SerializeField] private TMP_Text[] amountTexts = new TMP_Text[0];
        [SerializeField] private Button[] minusButtons = new Button[0];
        [SerializeField] private Button[] plusButtons = new Button[0];

        [Header("창")]
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private TMP_Text totalText;
        [SerializeField] private Button enterButton;
        [SerializeField] private Button cancelButton;

        /// <summary>사려는 수량. SupplyKind의 번호 순서다.</summary>
        private readonly int[] _order = new int[SupplyCatalog.All.Count];
        private Action<SupplyBag> _onEnter;
        private Action _onCancel;

        public bool IsOpen => gameObject.activeSelf;

        private void Awake()
        {
            for (var i = 0; i < _order.Length; i++)
            {
                var index = i;
                minusButtons[i].onClick.AddListener(() => Change(index, -1));
                plusButtons[i].onClick.AddListener(() => Change(index, 1));
            }

            enterButton.onClick.AddListener(Enter);
            cancelButton.onClick.AddListener(() =>
            {
                Close();
                _onCancel?.Invoke();
            });
        }

        private void OnEnable()
        {
            GameSession.Changed += Redraw;
            GameSettings.LanguageChanged += Redraw;
        }

        private void OnDisable()
        {
            GameSession.Changed -= Redraw;
            GameSettings.LanguageChanged -= Redraw;
        }

        /// <param name="onEnter">입장을 누르면 산 것을 담아 부른다.</param>
        public void Open(Action<SupplyBag> onEnter, Action onCancel)
        {
            _onEnter = onEnter;
            _onCancel = onCancel;
            Array.Clear(_order, 0, _order.Length);
            gameObject.SetActive(true);
            Redraw();
        }

        public void Close() => gameObject.SetActive(false);

        private void Enter()
        {
            if (!GameSession.State.PayForSupplies(_order)) return;
            Close();
            if (_order.Any(amount => amount > 0)) GameSession.Commit();
            _onEnter(new SupplyBag(_order));
        }

        private void Change(int index, int amount)
        {
            _order[index] = Mathf.Max(0, _order[index] + amount);
            Redraw();
        }

        private void Redraw()
        {
            var state = GameSession.State;
            foreach (var kind in SupplyCatalog.All)
            {
                var i = (int)kind;
                nameTexts[i].text = SupplyCatalog.NameOf(kind);
                descriptionTexts[i].text = SupplyCatalog.DescriptionOf(kind);
                priceTexts[i].text = GameText.Get("shop.price", ("price", SupplyCatalog.PriceOf(kind)));
                amountTexts[i].text = _order[i].ToString();
                minusButtons[i].interactable = _order[i] > 0;
                _order[i]++; // 하나 더 담아도 살 수 있는지 본다.
                plusButtons[i].interactable = state.CanBuySupplies(_order);
                _order[i]--;
            }

            goldText.text = GameText.Get("common.gold", ("gold", state.gold));
            totalText.text = GameText.Get("shop.total", ("total", GameState.CostOf(_order)));
            enterButton.interactable = state.CanBuySupplies(_order);
        }
    }
}
