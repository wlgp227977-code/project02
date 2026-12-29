using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 대장간 창. 인벤토리의 아이템이나 용병이 장착한 아이템을 골라 골드를 내고 다음 등급으로 강화한다.
    /// 확률과 바뀔 수치는 오른쪽에, 강화한 결과는 아래쪽에 나온다. 강화의 처리는 CampView가 한다.
    /// </summary>
    public class BlacksmithPanel : CampWindow
    {
        [Tooltip("인벤토리, 장착 중")]
        [SerializeField] private PanelTabs tabs;
        [SerializeField] private EquipmentCard[] cards = new EquipmentCard[0];
        [SerializeField] private EquipmentDetail detail;
        [Tooltip("강화한 결과. 강화하기 전에는 규칙을 알린다")]
        [SerializeField] private TMP_Text notice;

        [Header("칸보다 아이템이 많을 때만 보인다")]
        [SerializeField] private GameObject pager;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text pageText;

        /// <summary>성공한 뒤 버튼을 잠그는 시간 (초). 잇달아 누르다가 다음 등급까지 강화하지 않게 한다.</summary>
        private const float SuccessPause = 0.8f;

        private const string GoodColor = "#9ED18C";
        private const string BadColor = "#EE7361";

        private GameState _state;
        private bool _showsEquipped;
        private int _page;
        private EquipmentItem _selected;
        private bool? _succeeded; // 고른 아이템을 방금 강화한 결과. 아직 강화하지 않았으면 null이다.
        private bool _isPaused;

        /// <summary>강화 버튼을 눌렀다. 고른 아이템을 알린다.</summary>
        public event Action<EquipmentItem> UpgradeClicked;

        private void Awake()
        {
            for (var i = 0; i < cards.Length; i++)
            {
                var index = i;
                cards[i].Button.onClick.AddListener(() =>
                {
                    Select(Items[_page * cards.Length + index]);
                    Redraw();
                });
            }

            tabs.Opened += index =>
            {
                _showsEquipped = index == 1;
                _page = 0;
                Select(null);
                if (_state != null) Redraw();
            };
            previousButton.onClick.AddListener(() => Turn(-1));
            nextButton.onClick.AddListener(() => Turn(1));
            detail.TradeButton.onClick.AddListener(() => UpgradeClicked?.Invoke(_selected));
        }

        /// <summary>열 때마다 아무것도 고르지 않은 인벤토리 탭부터 보여 준다.</summary>
        public override void SetOpen(bool open)
        {
            base.SetOpen(open);
            if (open) tabs.Open(0);
        }

        public void Show(GameState state)
        {
            _state = state;
            Redraw();
        }

        /// <summary>고른 아이템을 강화한 결과를 알린다. 이어서 Show를 불러야 화면에 나온다.</summary>
        public void SetResult(bool succeeded)
        {
            _succeeded = succeeded;
            if (succeeded) StartCoroutine(Pause());
        }

        private IReadOnlyList<EquipmentItem> Items
            => _showsEquipped ? _state.adventurers.SelectMany(a => a.equipped).ToList() : _state.equipment;

        private void Select(EquipmentItem item)
        {
            StopAllCoroutines();
            _isPaused = false;
            _succeeded = null;
            _selected = item;
        }

        private void Turn(int pages)
        {
            _page += pages;
            Redraw();
        }

        private IEnumerator Pause()
        {
            _isPaused = true;
            yield return new WaitForSeconds(SuccessPause);
            _isPaused = false;
            Redraw();
        }

        private void Redraw()
        {
            var items = Items;
            if (_selected != null && !items.Contains(_selected)) Select(null);

            var pageCount = Math.Max(1, (items.Count + cards.Length - 1) / cards.Length);
            _page = Math.Min(_page, pageCount - 1);
            for (var i = 0; i < cards.Length; i++)
            {
                var item = items.ElementAtOrDefault(_page * cards.Length + i);
                cards[i].Show(item, item != null && item == _selected);
            }

            pager.SetActive(pageCount > 1);
            pageText.text = $"{_page + 1}/{pageCount}";
            previousButton.interactable = _page > 0;
            nextButton.interactable = _page < pageCount - 1;

            notice.text = NoticeText(items.Count == 0);
            if (_selected == null) detail.Show(null);
            else DrawSelected();
        }

        private void DrawSelected()
        {
            var wearer = _state.WearerOf(_selected);
            if (EquipmentCatalog.IsMaxRarity(_selected))
            {
                detail.ShowUpgrade(_selected, wearer, EquipmentCatalog.DescriptionOf(_selected));
                detail.ShowAction(GameText.Get("camp.blacksmith.max"), false);
                return;
            }

            var chance = EquipmentCatalog.UpgradeChanceOf(_selected);
            var chanceText = GameText.Get("camp.blacksmith.chance", ("chance", chance));
            var nextText = chance >= 100 ? GameText.Get("camp.blacksmith.guaranteed")
                : GameText.Get("camp.blacksmith.step", ("step", GameRules.EquipmentUpgradeChanceStep(_selected.rarity)));
            detail.ShowUpgrade(_selected, wearer, $"<size=130%><b>{chanceText}</b></size>\n{nextText}");

            var cost = GameRules.EquipmentUpgradeCost(_selected.rarity);
            detail.ShowTrade(GameText.Get("camp.blacksmith.upgrade"), cost,
                !_isPaused && _state.CanUpgradeEquipment(_selected), _state.gold >= cost);
        }

        private string NoticeText(bool isEmpty)
        {
            if (isEmpty) return GameText.Get(_showsEquipped ? "camp.blacksmith.none_equipped" : "camp.inventory.empty");
            switch (_succeeded)
            {
                case true: return $"<color={GoodColor}>{GameText.Get("camp.blacksmith.success")}</color> {EquipmentArt.ColoredNameOf(_selected)}";
                case false: return $"<color={BadColor}>{GameText.Get("camp.blacksmith.failure", ("chance", EquipmentCatalog.UpgradeChanceOf(_selected)))}</color>";
                default: return GameText.Get("camp.blacksmith.hint");
            }
        }
    }
}
