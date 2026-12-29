using UnityEngine;
using UnityEngine.EventSystems;

namespace NotMyCompanion.UI
{
    /// <summary>끌어 온 용병을 놓을 수 있는 곳의 종류.</summary>
    public enum CampDropZone
    {
        /// <summary>보유 용병 목록. 놓으면 파티나 치료소에서 빠진다.</summary>
        Roster,
        Party,
        Infirmary,

        /// <summary>훈련소 창. 놓으면 그 용병을 훈련한다. 자리는 그대로다.</summary>
        Training,
    }

    /// <summary>끌어 온 용병을 놓는 곳. number는 파티의 열(1~4)이나 치료소의 칸(1~9)이고, 목록과 훈련소에서는 쓰지 않는다.</summary>
    public class CampDropTarget : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private CampDropZone zone;
        [SerializeField] private int number;

        private IMercenaryDragOwner _owner;
        private IMercenaryDragOwner Owner => _owner ??= GetComponentInParent<IMercenaryDragOwner>();

        public void Set(CampDropZone dropZone, int dropNumber = 0)
        {
            zone = dropZone;
            number = dropNumber;
        }

        public void OnDrop(PointerEventData eventData) => Owner.DropOn(zone, number);

        public void OnPointerEnter(PointerEventData eventData) => Owner.HoverTarget(zone, number, true);

        public void OnPointerExit(PointerEventData eventData) => Owner.HoverTarget(zone, number, false);
    }
}
