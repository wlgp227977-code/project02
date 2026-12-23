using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 던전 화면의 파티 구성: 오른쪽 보유 용병 목록과 아래쪽 파티 4칸.
    /// 용병을 끌어 칸에 놓아 편성하고, 목록으로 끌어 놓거나 오른쪽 클릭으로 뺀다.
    /// 스테이지 선택 화면에 붙어 있어 탐험하는 동안에는 함께 꺼지고, 돌아오면 다시 그린다.
    /// </summary>
    public class PartySetupView : MonoBehaviour, IMercenaryDragOwner
    {
        [SerializeField] private TMP_Text rosterHeader;
        [SerializeField] private RectTransform rosterContent;
        [SerializeField] private TMP_Text rosterEmptyText;
        [Tooltip("파티 용병을 끄는 동안 목록에 놓을 수 있다고 알리는 표시")]
        [SerializeField] private GameObject rosterDropHighlight;
        [Tooltip("1열부터 4열 순서")]
        [SerializeField] private PartySlotView[] partySlots = new PartySlotView[0];
        [SerializeField] private TMP_Text partyHeader;

        private readonly List<GameObject> _rows = new List<GameObject>();
        private MercenaryDrag _drag;

        private void Awake()
        {
            _drag = new MercenaryDrag((RectTransform)transform);
        }

        private void OnEnable()
        {
            GameSession.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            GameSession.Changed -= Refresh;
            CancelDrag();
        }

        private void LateUpdate()
        {
            if (_drag.IsAbandoned) CancelDrag();
        }

        private void Refresh()
        {
            CancelDrag(); // 목록을 다시 만들면 끌던 줄이 사라져 끌기를 이어 갈 수 없다.
            var state = GameSession.State;
            rosterHeader.text = GameText.Get("common.roster_count", ("count", state.adventurers.Count), ("max", GameRules.MaxRoster));
            partyHeader.text = GameText.Get("camp.party_count", ("count", state.Party.Count()), ("max", GameRules.PartySize));

            foreach (var row in _rows) Destroy(row);
            _rows.Clear();
            rosterEmptyText.gameObject.SetActive(state.adventurers.Count == 0);
            foreach (var adventurer in state.adventurers)
            {
                var row = RosterRow.Create(rosterContent, adventurer).gameObject;
                var dragItem = row.AddComponent<CampDragItem>();
                dragItem.AdventurerId = adventurer.id;
                dragItem.CanDrag = !adventurer.IsInInfirmary; // 치료소에 있는 용병은 캠프의 치료소 창에서만 옮긴다.
                _rows.Add(row);
            }

            foreach (var slot in partySlots) slot.Show(state.GetAtRank(slot.Rank));
        }

        // ------------------------------------------------------------------
        // 끌어 놓기
        // ------------------------------------------------------------------

        public void BeginDrag(string adventurerId, PointerEventData eventData)
        {
            var adventurer = Find(adventurerId);
            if (adventurer == null) return;
            _drag.Begin(adventurer, eventData);
            rosterDropHighlight.SetActive(adventurer.IsInParty);
        }

        public void MoveDrag(PointerEventData eventData) => _drag.Move(eventData);

        public void EndDrag() => CancelDrag();

        /// <summary>끌던 용병을 놓았다. 파티 칸이 차 있으면 자리를 바꾸고, 목록에 놓으면 파티에서 뺀다.</summary>
        public void DropOn(CampDropZone zone, int number)
        {
            var adventurer = Find(_drag.AdventurerId);
            CancelDrag(); // 아래 Commit이 목록을 다시 만들면 끌던 줄의 OnEndDrag가 오지 않는다.
            if (adventurer == null) return;

            if (zone != CampDropZone.Party)
            {
                SendToCamp(adventurer.id);
                return;
            }

            if (adventurer.partyRank == number) return;
            GameSession.State.AssignToParty(adventurer, number);
            GameSession.Commit();
        }

        public void HoverTarget(CampDropZone zone, int number, bool entered)
        {
            if (_drag.AdventurerId == null || zone != CampDropZone.Party) return;
            foreach (var slot in partySlots)
                if (slot.Rank == number) slot.SetHovered(entered);
        }

        /// <summary>파티에 있는 용병을 뺀다.</summary>
        public void SendToCamp(string adventurerId)
        {
            var adventurer = Find(adventurerId);
            if (adventurer == null || !adventurer.IsInParty) return;
            GameSession.State.RemoveFromParty(adventurer);
            GameSession.Commit();
        }

        private void CancelDrag()
        {
            _drag.Cancel();
            rosterDropHighlight.SetActive(false);
            foreach (var slot in partySlots) slot.SetHovered(false);
        }

        private static AdventurerData Find(string id)
            => id == null ? null : GameSession.State.adventurers.FirstOrDefault(a => a.id == id);
    }
}
