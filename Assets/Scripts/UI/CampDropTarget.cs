using UnityEngine;
using UnityEngine.EventSystems;

namespace NotMyCompanion.UI
{
    /// <summary>끌어 온 용병을 놓는 곳. rank 1~4는 파티 칸, 0은 보유 용병 목록(파티에서 빼기).</summary>
    public class CampDropTarget : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public const int Roster = 0;

        [SerializeField] private int rank;

        public int Rank
        {
            get => rank;
            set => rank = value;
        }

        private CampView _owner;
        private CampView Owner => _owner != null ? _owner : _owner = GetComponentInParent<CampView>();

        public void OnDrop(PointerEventData eventData) => Owner.DropOn(rank);

        public void OnPointerEnter(PointerEventData eventData) => Owner.HoverTarget(rank, true);

        public void OnPointerExit(PointerEventData eventData) => Owner.HoverTarget(rank, false);
    }
}
