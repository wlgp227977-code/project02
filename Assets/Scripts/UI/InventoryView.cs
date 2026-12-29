using System;
using System.Linq;
using NotMyCompanion.Core;
using NotMyCompanion.Dungeon;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>탐험 중에 가진 아이템 (지도와 같은 자리의 탭과 보급품 상점). 가진 것만 앞 칸부터 놓고, 누르면 알린다. 얻은 골드는 보급품 다음 칸에 놓이고 누를 수 없다. 캠프의 보관함과는 다르다.</summary>
    public class InventoryView : MonoBehaviour
    {
        [Tooltip("아이템 칸. 아래 배열과 같은 순서")]
        [SerializeField] private Button[] slots = new Button[0];
        [Tooltip("그림과 이름, 개수를 한꺼번에 흐리게 한다")]
        [SerializeField] private CanvasGroup[] contents = new CanvasGroup[0];
        [Tooltip("그림이 들어가는 곳. 비워 둔다")]
        [SerializeField] private RectTransform[] icons = new RectTransform[0];
        [SerializeField] private TMP_Text[] nameTexts = new TMP_Text[0];
        [SerializeField] private TMP_Text[] countTexts = new TMP_Text[0];

        private static readonly Color SlotColor = new Color(0.17f, 0.13f, 0.12f);
        private static readonly Color EmptyColor = new Color(0.08f, 0.065f, 0.08f);
        private static readonly Color SelectedColor = new Color(0.66f, 0.43f, 0.18f);
        private const float UnusableAlpha = 0.45f;

        private SupplyKind?[] _shown; // 칸마다 놓인 보급품. 빈 칸과 골드 칸은 null
        private int _goldSlot = -1; // 골드가 놓인 칸. 없으면 -1
        private SupplyBag _bag;
        private Func<SupplyKind, bool> _canUse;
        private Action<SupplyKind> _onPressed;
        private SupplyKind? _selected;

        private void Awake()
        {
            for (var i = 0; i < slots.Length; i++)
            {
                var index = i;
                slots[i].onClick.AddListener(() =>
                {
                    if (_shown[index] is SupplyKind kind && _canUse(kind)) _onPressed(kind);
                });
                // 임시 도형은 씬에 저장되지 않아 실행할 때 넣는다.
                slots[i].image.sprite = PlaceholderSprites.Rounded;
                slots[i].image.type = Image.Type.Sliced;
            }
        }

        private void OnEnable()
        {
            GameSettings.LanguageChanged += Redraw;
            Redraw();
        }

        private void OnDisable() => GameSettings.LanguageChanged -= Redraw;

        private void OnDestroy()
        {
            if (_bag != null) _bag.Changed -= Redraw;
        }

        /// <summary>새 탐험의 아이템을 보여 준다.</summary>
        /// <param name="canUse">지금 쓸 수 있는 종류인지. 보이는 동안 계속 묻는다.</param>
        /// <param name="onPressed">쓸 수 있는 아이템을 누르면 부른다.</param>
        public void Show(SupplyBag bag, Func<SupplyKind, bool> canUse, Action<SupplyKind> onPressed)
        {
            if (_bag != null) _bag.Changed -= Redraw;
            _bag = bag;
            _bag.Changed += Redraw;
            _canUse = canUse;
            _onPressed = onPressed;
            Redraw();
        }

        /// <summary>골라 둔 아이템을 표시한다. 없으면 null.</summary>
        public void Select(SupplyKind? kind)
        {
            _selected = kind;
            Redraw();
        }

        private void Redraw()
        {
            if (_bag == null) return;
            _shown ??= new SupplyKind?[slots.Length];
            var owned = SupplyCatalog.All.Where(kind => _bag.Count(kind) > 0).ToList();
            var goldSlot = _bag.Gold > 0 ? owned.Count : -1;
            for (var i = 0; i < slots.Length; i++)
            {
                var kind = i < owned.Count ? owned[i] : (SupplyKind?)null;
                var isGold = i == goldSlot;
                if (_shown[i] != kind || isGold != (i == _goldSlot))
                {
                    _shown[i] = kind;
                    foreach (Transform part in icons[i]) Destroy(part.gameObject);
                    if (kind.HasValue) SupplyArt.Draw(kind.Value, icons[i]);
                    else if (isGold) SupplyArt.DrawGold(icons[i]);
                }

                slots[i].image.color = !kind.HasValue && !isGold ? EmptyColor : kind.HasValue && kind == _selected ? SelectedColor : SlotColor;
                nameTexts[i].text = kind.HasValue ? SupplyCatalog.NameOf(kind.Value) : isGold ? GameText.Get("inventory.gold") : "";
                countTexts[i].text = kind.HasValue ? _bag.Count(kind.Value).ToString() : isGold ? _bag.Gold.ToString("N0") : "";
            }

            _goldSlot = goldSlot;
            RedrawUsable();
        }

        /// <summary>쓸 수 있는지는 차례와 밝기에 따라 수시로 바뀐다.</summary>
        private void Update()
        {
            if (_bag != null) RedrawUsable();
        }

        private void RedrawUsable()
        {
            for (var i = 0; i < slots.Length; i++)
            {
                var usable = _shown[i].HasValue && _canUse(_shown[i].Value);
                slots[i].interactable = usable;
                contents[i].alpha = usable || i == _goldSlot ? 1f : UnusableAlpha;
            }
        }
    }
}
