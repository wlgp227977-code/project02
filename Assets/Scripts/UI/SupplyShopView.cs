using System;
using System.Linq;
using NotMyCompanion.Core;
using NotMyCompanion.Dungeon;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 던전에 들어가기 직전에 스테이지 선택 화면 위에 뜨는 보급품 상점 창. 진열대의 물건을 누르면 하나 담고, 인벤토리의 물건을 누르면 하나 되돌린다.
    /// 골드는 입장을 누를 때 한꺼번에 낸다. 취소하면 아무것도 사지 않는다.
    /// </summary>
    public class SupplyShopView : MonoBehaviour
    {
        [Header("진열대: SupplyCatalog.All의 순서")]
        [SerializeField] private Button[] goodsButtons = new Button[0];
        [Tooltip("그림과 글자를 한꺼번에 흐리게 한다")]
        [SerializeField] private CanvasGroup[] goodsContents = new CanvasGroup[0];
        [Tooltip("그림이 들어가는 곳. 비워 둔다")]
        [SerializeField] private RectTransform[] goodsIcons = new RectTransform[0];
        [SerializeField] private TMP_Text[] nameTexts = new TMP_Text[0];
        [Tooltip("더 살 수 있는 개수")]
        [SerializeField] private TMP_Text[] stockTexts = new TMP_Text[0];
        [SerializeField] private TMP_Text[] priceTexts = new TMP_Text[0];
        [Tooltip("가격 옆의 금화가 들어가는 곳. 비워 둔다")]
        [SerializeField] private RectTransform[] priceIcons = new RectTransform[0];

        [Header("창")]
        [SerializeField] private RectTransform titleIcon;
        [SerializeField] private RectTransform goldIcon;
        [Tooltip("가리킨 물건의 설명. 가리킨 것이 없으면 사는 방법을 알려 준다")]
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private InventoryView inventory;
        [Tooltip("파티의 얼굴이 들어가는 칸. 편성 화면처럼 왼쪽부터 4열, 오른쪽 끝이 1열이다")]
        [SerializeField] private RectTransform[] faceAreas = new RectTransform[0];
        [Tooltip("담은 것을 사고 남을 골드")]
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private TMP_Text totalText;
        [SerializeField] private Button enterButton;
        [SerializeField] private Button cancelButton;

        private static readonly Color GoodsColor = new Color(0.13f, 0.10f, 0.09f);
        private const float SoldOutAlpha = 0.4f;

        /// <summary>사려는 수량. SupplyKind의 번호 순서다.</summary>
        private readonly int[] _order = new int[SupplyCatalog.All.Count];
        private SupplyKind? _hovered;
        private Action<SupplyBag> _onEnter;
        private Action _onCancel;

        public bool IsOpen => gameObject.activeSelf;

        private void Awake()
        {
            foreach (var kind in SupplyCatalog.All)
            {
                var i = (int)kind;
                // 임시 도형은 씬에 저장되지 않아 실행할 때 넣는다.
                SupplyArt.Draw(kind, goodsIcons[i]);
                SupplyArt.DrawGold(priceIcons[i]);
                goodsButtons[i].image.sprite = PlaceholderSprites.Rounded;
                goodsButtons[i].image.type = Image.Type.Sliced;
                goodsButtons[i].image.color = GoodsColor;
                goodsButtons[i].onClick.AddListener(() => Change(kind, 1));
                goodsButtons[i].gameObject.AddComponent<PointerHover>().Changed += entered => Hover(kind, entered);
            }

            SupplyArt.Draw(SupplyKind.Bandage, titleIcon);
            SupplyArt.DrawGold(goldIcon);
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
            _hovered = null;
            Array.Clear(_order, 0, _order.Length);
            gameObject.SetActive(true);
            ShowParty();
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

        private void Change(SupplyKind kind, int amount)
        {
            _order[(int)kind] = Mathf.Max(0, _order[(int)kind] + amount);
            Redraw();
        }

        private void Hover(SupplyKind kind, bool entered)
        {
            if (entered) _hovered = kind;
            else if (_hovered == kind) _hovered = null;
            RedrawDetail();
        }

        private void ShowParty()
        {
            foreach (var area in faceAreas)
                foreach (Transform old in area) Destroy(old.gameObject);
            foreach (var member in GameSession.State.Party)
            {
                var area = faceAreas[faceAreas.Length - member.partyRank];
                FaceThumbnail.CreateArmored(area, area.rect.height, member.displayIdentity.job);
            }
        }

        private void Redraw()
        {
            var state = GameSession.State;
            foreach (var kind in SupplyCatalog.All)
            {
                var i = (int)kind;
                nameTexts[i].text = SupplyCatalog.NameOf(kind);
                priceTexts[i].text = SupplyCatalog.PriceOf(kind).ToString("N0");
                stockTexts[i].text = (GameRules.MaxSupplyCount - _order[i]).ToString();
                _order[i]++; // 하나 더 담아도 살 수 있는지 본다.
                var canBuy = state.CanBuySupplies(_order);
                _order[i]--;
                goodsButtons[i].interactable = canBuy;
                goodsContents[i].alpha = canBuy ? 1f : SoldOutAlpha;
            }

            var cost = GameState.CostOf(_order);
            inventory.Show(new SupplyBag(_order), _ => true, kind => Change(kind, -1));
            goldText.text = (state.gold - cost).ToString("N0");
            totalText.text = GameText.Get("shop.total", ("total", cost));
            enterButton.interactable = state.CanBuySupplies(_order);
            RedrawDetail();
        }

        private void RedrawDetail()
            => detailText.text = _hovered is SupplyKind kind
                ? $"<b>{SupplyCatalog.NameOf(kind)}</b>\n{SupplyCatalog.DescriptionOf(kind)}"
                : GameText.Get("shop.hint");
    }
}
