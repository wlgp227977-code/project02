using UnityEngine;
using UnityEngine.EventSystems;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 끌어서 파티나 치료소에 넣거나 뺄 수 있는 용병(목록의 줄, 파티 칸, 치료소 칸). 오른쪽 클릭은 파티·치료소에서 빼기.
    /// </summary>
    public class CampDragItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public string AdventurerId { get; set; }

        /// <summary>false면 끌 수 없다. 누르기와 오른쪽 클릭은 그대로 된다.</summary>
        public bool CanDrag { get; set; } = true;

        private CampView _owner;
        private CampView Owner => _owner != null ? _owner : _owner = GetComponentInParent<CampView>();

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || string.IsNullOrEmpty(AdventurerId) || !CanDrag) return;
            Owner.BeginDrag(AdventurerId, eventData);
        }

        public void OnDrag(PointerEventData eventData) => Owner.MoveDrag(eventData);

        public void OnEndDrag(PointerEventData eventData) => Owner.EndDrag();

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right && !string.IsNullOrEmpty(AdventurerId))
                Owner.SendToCamp(AdventurerId);
        }
    }
}
