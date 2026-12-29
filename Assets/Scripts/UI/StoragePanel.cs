using System.Collections.Generic;
using NotMyCompanion.Data;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>캠프의 인벤토리 창. 가진 장착 아이템을 얻은 순서로 앞 칸부터 놓고, 누른 것의 설명을 보여 준다. 탐험 중의 인벤토리(InventoryView)와는 다르다.</summary>
    public class StoragePanel : CampWindow
    {
        [Tooltip("GameRules.MaxEquipment개")]
        [SerializeField] private EquipmentCard[] slots = new EquipmentCard[0];
        [SerializeField] private EquipmentDetail detail;
        [Tooltip("가진 것이 없을 때의 안내")]
        [SerializeField] private GameObject emptyNotice;

        private const int None = -1;

        private IReadOnlyList<EquipmentItem> _items;
        private int _selected = None;

        private void Awake()
        {
            for (var i = 0; i < slots.Length; i++)
            {
                var index = i;
                slots[i].Button.onClick.AddListener(() =>
                {
                    _selected = index;
                    Show(_items);
                });
            }
        }

        /// <summary>열 때마다 아무것도 고르지 않은 채로 시작한다.</summary>
        public override void SetOpen(bool open)
        {
            _selected = None;
            base.SetOpen(open);
        }

        public void Show(IReadOnlyList<EquipmentItem> items)
        {
            _items = items;
            if (_selected >= items.Count) _selected = None;
            for (var i = 0; i < slots.Length; i++) slots[i].Show(i < items.Count ? items[i] : null, i == _selected);
            detail.Show(_selected == None ? null : items[_selected]);
            emptyNotice.SetActive(items.Count == 0);
        }
    }
}
