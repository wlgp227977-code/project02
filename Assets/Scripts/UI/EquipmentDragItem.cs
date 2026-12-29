using UnityEngine;
using UnityEngine.EventSystems;

namespace NotMyCompanion.UI
{
    /// <summary>용병 상세 창에서 장착 아이템을 끌고 놓는 칸. 장착한 칸과 인벤토리의 칸에 EquipPanel이 붙인다.</summary>
    public class EquipmentDragItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler,
        IPointerEnterHandler, IPointerExitHandler
    {
        private EquipPanel _owner;
        private bool _isSlot;
        private int _index;

        /// <param name="isSlot">장착한 칸이면 true, 인벤토리의 칸이면 false.</param>
        public void Set(EquipPanel owner, bool isSlot, int index)
        {
            _owner = owner;
            _isSlot = isSlot;
            _index = index;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) _owner.BeginDrag(_isSlot, _index, eventData);
        }

        public void OnDrag(PointerEventData eventData) => _owner.MoveDrag(eventData);

        public void OnEndDrag(PointerEventData eventData) => _owner.CancelDrag();

        public void OnDrop(PointerEventData eventData) => _owner.DropOn(_isSlot, _index);

        public void OnPointerEnter(PointerEventData eventData) => _owner.HoverDrag(_isSlot, _index);

        public void OnPointerExit(PointerEventData eventData) => _owner.LeaveDrag();
    }
}
