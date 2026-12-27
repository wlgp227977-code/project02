using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 던전 화면의 파티 구성: 오른쪽 보유 용병 목록과 아래쪽 파티 4칸.
    /// 용병을 끌어 칸에 놓아 편성하고, 목록으로 끌어 놓거나 오른쪽 클릭으로 뺀다.
    /// 목록의 용병을 누르면 세부창이 열리고, 파티 칸을 누르면 칸 위에 세부창과 빼기 버튼이 나온다.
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
        [SerializeField] private MercenaryDetailPanel detail;

        private readonly List<(string id, Image background)> _rows = new List<(string id, Image background)>();
        private MercenaryDrag _drag;

        /// <summary>칸 위에 버튼이 나와 있는 용병의 id.</summary>
        private string _menuId;

        /// <summary>세부창에 보이는 용병의 id.</summary>
        private string _detailId;

        private void Awake()
        {
            _drag = new MercenaryDrag((RectTransform)transform);
            detail.CloseButton.onClick.AddListener(() => Select(null, null));
            foreach (var slot in partySlots)
            {
                var s = slot;
                // 버튼이 나와 있으면 숨긴다. 빈칸을 눌러도 숨긴다.
                s.Button.onClick.AddListener(() => Select(_menuId == s.AdventurerId ? null : s.AdventurerId, null));
                s.DetailsClicked += () => Select(null, s.AdventurerId);
                s.RemoveClicked += () => SendToCamp(s.AdventurerId);
            }
        }

        private void OnEnable()
        {
            GameSession.Changed += Refresh;
            GameSettings.LanguageChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            GameSession.Changed -= Refresh;
            GameSettings.LanguageChanged -= Refresh;
            _menuId = _detailId = null; // 탐험에서 돌아왔을 때는 모두 닫혀 있다.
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

            foreach (var row in _rows) Destroy(row.background.gameObject);
            _rows.Clear();
            rosterEmptyText.gameObject.SetActive(state.adventurers.Count == 0);
            foreach (var adventurer in state.adventurers)
            {
                var row = RosterRow.Create(rosterContent, adventurer);
                var id = adventurer.id;
                var button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = row;
                button.onClick.AddListener(() => Select(null, _detailId == id ? null : id)); // 다시 누르면 닫는다.
                var dragItem = row.gameObject.AddComponent<CampDragItem>();
                dragItem.AdventurerId = id;
                dragItem.CanDrag = !adventurer.IsInInfirmary; // 치료소에 있는 용병은 캠프의 치료소 창에서만 옮긴다.
                _rows.Add((id, row));
            }

            ShowSelection();
        }

        /// <summary>칸 위의 버튼을 보여 줄 용병과 세부창을 열 용병을 바꾼다. null이면 닫는다.</summary>
        private void Select(string menuId, string detailId)
        {
            _menuId = menuId;
            _detailId = detailId;
            ShowSelection();
        }

        private void ShowSelection()
        {
            foreach (var slot in partySlots)
            {
                var member = GameSession.State.GetAtRank(slot.Rank);
                slot.Show(member, member != null && member.id == _menuId);
            }

            foreach (var row in _rows)
                row.background.color = row.id == _detailId ? RosterRow.SelectedColor : RosterRow.RowColor;

            var shown = Find(_detailId);
            if (shown != null) detail.Show(shown);
            else detail.Close();
        }

        // ------------------------------------------------------------------
        // 끌어 놓기
        // ------------------------------------------------------------------

        public void BeginDrag(string adventurerId, PointerEventData eventData)
        {
            var adventurer = Find(adventurerId);
            if (adventurer == null) return;
            Select(null, null);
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
            _menuId = _detailId = null;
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
