using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 용병 상세 창의 장착 아이템 탭. 위에는 장착한 칸, 왼쪽 아래에는 인벤토리, 오른쪽 아래에는 고른 아이템의 설명과 장착·해제 버튼이 있다.
    /// 인벤토리의 아이템을 장착한 칸으로 끌어 놓으면 장착하고, 장착한 것을 인벤토리로 끌어 놓으면 해제한다.
    /// 캠프와 던전의 파티 구성이 함께 쓰므로 장착은 여기서 바로 처리한다.
    /// </summary>
    public class EquipPanel : MonoBehaviour
    {
        [Tooltip("무기, 방어구, 장신구 2개 순서")]
        [SerializeField] private EquipmentCard[] slots = new EquipmentCard[0];
        [Tooltip("GameRules.MaxEquipment개")]
        [SerializeField] private EquipmentCard[] ownedCards = new EquipmentCard[0];
        [SerializeField] private EquipmentDetail detail;

        private const int None = -1;

        private AdventurerData _shown;
        private int _slot = None; // 고른 장착 칸. 인벤토리의 아이템을 골랐으면 그것이 들어갈 칸이다.
        private int _owned = None; // 고른 인벤토리의 아이템

        // 끌고 있는 칸. 끌고 있지 않으면 _ghost가 null이다.
        private bool _dragsSlot;
        private int _dragged;
        private RectTransform _ghost;

        private void Awake()
        {
            for (var i = 0; i < slots.Length; i++)
            {
                var index = i;
                slots[i].gameObject.AddComponent<EquipmentDragItem>().Set(this, true, index);
                slots[i].Button.onClick.AddListener(() =>
                {
                    _slot = index;
                    _owned = None;
                    Redraw();
                });
            }

            for (var i = 0; i < ownedCards.Length; i++)
            {
                var index = i;
                ownedCards[i].gameObject.AddComponent<EquipmentDragItem>().Set(this, false, index);
                ownedCards[i].Button.onClick.AddListener(() =>
                {
                    SelectOwned(index);
                    Redraw();
                });
            }

            detail.TradeButton.onClick.AddListener(EquipOrUnequip);
        }

        /// <summary>용병이 장착한 것과 인벤토리를 보여 준다. 같은 용병을 다시 그릴 때는 고른 것을 유지한다.</summary>
        public void Show(AdventurerData adventurer)
        {
            if (_shown == null || _shown.id != adventurer.id) ClearSelection();
            _shown = adventurer;
            Redraw();
        }

        public void ClearSelection() => _slot = _owned = None;

        private void SelectOwned(int index)
        {
            _slot = SlotFor(EquipmentCatalog.KindOf(OwnedIn(index)));
            _owned = index;
        }

        private void OnDisable()
        {
            CancelDrag();
            ClearSelection();
            // 다른 탭에서는 미리 보기를 남기지 않는다. 창이 닫히거나 씬이 사라지는 중이면 알리지 않는다.
            if (transform.parent.gameObject.activeInHierarchy) SelectionChanged?.Invoke();
        }

        /// <summary>고른 것이 바뀌었다. Preview도 바뀐다.</summary>
        public event Action SelectionChanged;

        /// <summary>지금 버튼을 누르면 장착하고 있게 될 것. 고른 것이 없으면 null.</summary>
        public IReadOnlyList<EquipmentItem> Preview
        {
            get
            {
                if (_owned == None && _slot == None) return null;
                var items = _shown.equipped.Where(item => item != ItemIn(_slot));
                return (_owned == None ? items : items.Append(OwnedIn(_owned))).ToList();
            }
        }

        /// <summary>창 밖에서 버튼을 떼면 OnEndDrag가 오지 않는다. 놓기는 Update에서 먼저 처리되므로 여기서 확인한다 (MercenaryDrag.IsAbandoned).</summary>
        private void LateUpdate()
        {
            if (_ghost != null && Pointer.current?.press.isPressed != true) CancelDrag();
        }

        /// <summary>아이템을 끌기 시작한다. 누른 것처럼 설명과 들어갈 칸도 보여 준다. 빈칸은 끌 수 없다.</summary>
        internal void BeginDrag(bool isSlot, int index, PointerEventData eventData)
        {
            CancelDrag();
            var item = isSlot ? ItemIn(index) : OwnedIn(index);
            if (item == null) return;
            eventData.eligibleForClick = false; // 끌다가 제자리에 놓아도 클릭으로 처리되지 않게 한다.
            (_dragsSlot, _dragged) = (isSlot, index);

            _ghost = (RectTransform)new GameObject("DragGhost", typeof(RectTransform)).transform;
            _ghost.SetParent(transform.parent, false); // 상세 창의 맨 위에 그린다.
            _ghost.sizeDelta = Vector2.one * 60f;
            EquipmentArt.Draw(EquipmentCatalog.KindOf(item), item.rarity, _ghost);
            var group = _ghost.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; // 아래의 칸에 놓을 수 있게 한다.
            group.alpha = 0.85f;
            MoveDrag(eventData);
            LeaveDrag();
        }

        internal void MoveDrag(PointerEventData eventData)
        {
            if (_ghost == null) return;
            RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)transform, eventData.position, eventData.pressEventCamera, out var point);
            _ghost.position = point;
        }

        /// <summary>놓으면 바뀔 칸을 미리 보여 준다.</summary>
        internal void HoverDrag(bool isSlot, int index)
        {
            if (_ghost == null) return;
            Aim(isSlot, index);
            Redraw();
        }

        /// <summary>놓을 곳에서 벗어났으면 끌고 있는 것만 고른 상태로 돌아간다.</summary>
        internal void LeaveDrag()
        {
            if (_ghost == null) return;
            SelectDragged();
            Redraw();
        }

        internal void DropOn(bool isSlot, int index)
        {
            if (_ghost == null) return;
            CancelDrag();
            if (Aim(isSlot, index)) EquipOrUnequip();
            else Redraw();
        }

        internal void CancelDrag()
        {
            if (_ghost != null) Destroy(_ghost.gameObject);
            _ghost = null;
        }

        private void SelectDragged()
        {
            if (_dragsSlot) (_slot, _owned) = (_dragged, None);
            else SelectOwned(_dragged);
        }

        /// <summary>끌고 있는 것을 그 칸에 놓았을 때 바뀔 칸을 고른다. 장착한 것을 같은 종류 위에 놓으면 서로 바꾸고, 다른 칸에 놓으면 해제한다.</summary>
        /// <returns>놓을 수 있는 곳인지. 아니면 끌고 있는 것만 고른다.</returns>
        private bool Aim(bool isSlot, int index)
        {
            SelectDragged();
            if (isSlot == _dragsSlot) return false;
            if (_dragsSlot)
            {
                var other = OwnedIn(index);
                if (other != null && EquipmentCatalog.KindOf(other) == KindOf(_dragged).kind) _owned = index;
                return true;
            }

            if (KindOf(index).kind != EquipmentCatalog.KindOf(OwnedIn(_dragged))) return false;
            if (ItemIn(index) != null) _slot = index; // 빈 장신구 칸은 앞에서부터 채우므로 SelectOwned가 고른 칸을 그대로 쓴다.
            return true;
        }

        private void EquipOrUnequip()
        {
            var state = GameSession.State;
            if (_owned != None)
            {
                var kind = EquipmentCatalog.KindOf(OwnedIn(_owned));
                state.Equip(_shown, _owned, ItemIn(_slot));
                SoundPlayer.PlayEquip(kind);
            }
            else
            {
                if (!state.Unequip(_shown, ItemIn(_slot))) return;
            }

            ClearSelection(); // 미리 보기를 끝내고 바뀐 능력치를 보여 준다.

            GameSession.Commit();
        }

        private void Redraw()
        {
            var state = GameSession.State;
            var items = state.equipment;
            if (_owned >= items.Count) ClearSelection();
            if (_owned == None && _slot != None && ItemIn(_slot) == null) _slot = None;

            for (var i = 0; i < slots.Length; i++) slots[i].Show(ItemIn(i), i == _slot);
            for (var i = 0; i < ownedCards.Length; i++) ownedCards[i].Show(i < items.Count ? items[i] : null, i == _owned);

            var current = _slot == None ? null : ItemIn(_slot);
            detail.Show(_owned == None ? current : items[_owned]);
            if (_owned != None)
                detail.ShowAction(current == null ? GameText.Get("camp.equip.equip")
                    : GameText.Get("camp.equip.replace", ("name", EquipmentCatalog.NameOf(current))), true);
            else if (current != null)
                detail.ShowAction(GameText.Get(state.IsEquipmentFull ? "camp.equip.full" : "camp.equip.unequip"), !state.IsEquipmentFull);
            SelectionChanged?.Invoke();
        }

        /// <summary>아이템이 들어갈 칸. 빈칸이 없으면 보고 있던 칸, 그것도 다른 종류면 첫 칸의 것과 바꾼다.</summary>
        private int SlotFor(EquipmentKind kind)
        {
            var same = Enumerable.Range(0, slots.Length).Where(slot => KindOf(slot).kind == kind).ToList();
            var empty = same.FindIndex(slot => ItemIn(slot) == null);
            if (empty >= 0) return same[empty];
            return same.Contains(_slot) ? _slot : same[0];
        }

        /// <summary>인벤토리의 칸에 있는 아이템. 빈칸이면 null.</summary>
        private static EquipmentItem OwnedIn(int index) => GameSession.State.equipment.ElementAtOrDefault(index);

        private EquipmentItem ItemIn(int slot)
        {
            var (kind, number) = KindOf(slot);
            return _shown.EquippedIn(kind, number);
        }

        /// <summary>칸에 들어가는 종류와, 같은 종류의 칸 중 몇 번째인지 (0부터).</summary>
        private static (EquipmentKind kind, int number) KindOf(int slot)
            => slot < (int)EquipmentKind.Trinket ? ((EquipmentKind)slot, 0) : (EquipmentKind.Trinket, slot - (int)EquipmentKind.Trinket);
    }
}
