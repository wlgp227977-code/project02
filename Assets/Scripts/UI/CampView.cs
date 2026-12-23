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
    /// 캠프 메인 화면: 마을 건물(왼쪽 아래 모집 천막 + 치료소·던전·상점 등),
    /// 오른쪽 보유 용병 목록, 누르면 열리는 용병 상세, 아래쪽 바(골드·모집).
    /// 치료소를 누르면 9칸짜리 창이 열린다. 용병을 끌어 칸에 놓아 넣고, 목록으로 끌어 놓거나 오른쪽 클릭으로 뺀다. 칸을 누르면 칸 가운데에 빼기 버튼이 나온다.
    /// 던전을 누르면 입구로 확대되며(DungeonEntrance) 던전 씬으로 넘어간다. 파티는 거기서 편성한다 (PartySetupView).
    /// </summary>
    public class CampView : MonoBehaviour, IMercenaryDragOwner
    {
        [Header("Bottom Bar")]
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private Button[] recruitButtons = new Button[0];
        [SerializeField] private ExpeditionResultView expeditionResult;

        [Header("Roster")]
        [SerializeField] private TMP_Text rosterHeader;
        [SerializeField] private RectTransform rosterContent;
        [SerializeField] private TMP_Text rosterEmptyText;
        [SerializeField] private GameObject rosterDropHighlight;

        [Header("Infirmary")]
        [SerializeField] private Button infirmaryButton;
        [SerializeField] private InfirmaryPanel infirmary;

        [Header("Dungeon")]
        [SerializeField] private Button dungeonButton;
        [SerializeField] private DungeonEntrance dungeonEntrance;

        [Header("Detail")]
        [SerializeField] private GameObject detailPanel;
        [SerializeField] private PortraitView detailPortrait;
        [SerializeField] private TMP_Text detailNameText;
        [SerializeField] private TMP_Text detailInfoText;
        [SerializeField] private Button detailCloseButton;
        [SerializeField] private Button dismissButton;
        [SerializeField] private TMP_Text dismissLabel;
        [SerializeField] private Button bareFaceButton;
        [SerializeField] private TMP_Text bareFaceLabel;
        [SerializeField] private SkillPanel detailSkills;
        [Tooltip("치료소에 있는 용병일 때만 보인다")]
        [SerializeField] private Button detailInfirmaryButton;

        private static readonly Color RowSelectedColor = new Color(0.36f, 0.25f, 0.17f);

        private readonly List<GameObject> _rows = new List<GameObject>();
        private string _selectedId;
        private MercenaryDrag _drag;

        /// <summary>치료소 칸 가운데에 빼기 버튼이 나와 있는 용병의 id.</summary>
        private string _removeId;

        private void Awake()
        {
            _drag = new MercenaryDrag((RectTransform)transform);
            foreach (var button in recruitButtons)
                button.onClick.AddListener(() =>
                {
                    if (!expeditionResult.IsOpen) SceneFlow.GoToRecruitment();
                });

            detailCloseButton.onClick.AddListener(CloseDetail);
            dismissButton.onClick.AddListener(OnDismissClicked);
            bareFaceButton.onClick.AddListener(OnBareFaceClicked);
            detailInfirmaryButton.onClick.AddListener(() => SetInfirmaryOpen(true));
            detailPanel.SetActive(false);
            rosterDropHighlight.SetActive(false);

            dungeonButton.onClick.AddListener(OnDungeonClicked);
            infirmaryButton.onClick.AddListener(OnInfirmaryClicked);
            infirmary.CloseButton.onClick.AddListener(() => infirmary.SetOpen(false));
            infirmary.UpgradeButton.onClick.AddListener(() =>
            {
                if (GameSession.State.UpgradeInfirmary()) GameSession.Commit();
            });
            infirmary.SetOpen(false);
            foreach (var slot in infirmary.Slots)
            {
                var s = slot;
                s.Button.onClick.AddListener(() => ToggleRemoveButton(s.AdventurerId));
                s.RemoveClicked += () => SendToCamp(s.AdventurerId);
            }
        }

        /// <summary>치료소 칸을 눌렀다. 빼기 버튼을 보여 주거나, 이미 나와 있으면 숨긴다. 빈칸이면 숨기기만 한다.</summary>
        private void ToggleRemoveButton(string adventurerId)
        {
            _removeId = _removeId == adventurerId ? null : adventurerId;
            CloseDetail();
            ShowInfirmary();
        }

        private void ShowInfirmary()
        {
            if (infirmary.IsOpen) infirmary.Show(GameSession.State, _selectedId, _removeId);
        }

        private void OnDungeonClicked()
        {
            if (expeditionResult.IsOpen || dungeonEntrance.IsEntering) return;
            CloseDetail();
            infirmary.SetOpen(false);
            dungeonEntrance.Enter(SceneFlow.GoToDungeon);
        }

        private void OnInfirmaryClicked() => SetInfirmaryOpen(!infirmary.IsOpen);

        private void SetInfirmaryOpen(bool open)
        {
            if (expeditionResult.IsOpen) return;
            CloseDetail(); // 상세 창이 치료소 칸을 가리지 않게 한다.
            _removeId = null;
            infirmary.SetOpen(open);
            ShowInfirmary();
        }

        private void OnEnable()
        {
            GameSession.Changed += Refresh;
            Refresh();
        }

        private void Start()
        {
            // 던전에서 돌아온 결과 화면에서 범인을 처리하기 전에 게임을 껐으면, 다시 켰을 때 처리부터 하게 한다.
            if (Expedition.PendingCulprits(GameSession.State).Count > 0)
                expeditionResult.Show(null);
        }

        private void OnDisable()
        {
            GameSession.Changed -= Refresh;
        }

        private void Refresh()
        {
            CancelDrag(); // 목록을 다시 만들면 끌던 줄이 사라져 끌기를 이어 갈 수 없다.
            var state = GameSession.State;
            goldText.text = GameText.Get("common.gold", ("gold", state.gold));
            rosterHeader.text = GameText.Get("common.roster_count", ("count", state.adventurers.Count), ("max", GameRules.MaxRoster));
            RebuildRows(state.adventurers);
            ShowInfirmary();

            var selected = state.adventurers.FirstOrDefault(a => a.id == _selectedId);
            if (selected == null) CloseDetail();
            else ShowDetail(selected);
        }

        // ------------------------------------------------------------------
        // 목록
        // ------------------------------------------------------------------

        private void RebuildRows(IReadOnlyList<AdventurerData> adventurers)
        {
            foreach (var row in _rows) Destroy(row);
            _rows.Clear();

            rosterEmptyText.gameObject.SetActive(adventurers.Count == 0);
            foreach (var adventurer in adventurers)
                _rows.Add(CreateRow(adventurer));
        }

        private GameObject CreateRow(AdventurerData adventurer)
        {
            var background = RosterRow.Create(rosterContent, adventurer);
            if (adventurer.id == _selectedId) background.color = RowSelectedColor;

            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var id = adventurer.id;
            button.onClick.AddListener(() => ToggleDetail(id));
            var dragItem = background.gameObject.AddComponent<CampDragItem>();
            dragItem.AdventurerId = id;
            dragItem.CanDrag = !adventurer.IsInInfirmary; // 치료소에 있는 용병은 치료소 창에서만 옮긴다.
            return background.gameObject;
        }

        // ------------------------------------------------------------------
        // 상세
        // ------------------------------------------------------------------

        private void ToggleDetail(string id)
        {
            _selectedId = _selectedId == id ? null : id;
            _dismissArmedId = null;
            _removeId = null;
            Refresh();
        }

        // 해고는 되돌릴 수 없으므로 두 번 눌러야 한다. 첫 번째 누름에서 이 용병 id를 기억한다.
        private string _dismissArmedId;

        /// <summary>세부사항 창에서 맨얼굴을 보고 있는 용병의 id. 기본은 무장한 모습이다.</summary>
        private string _bareFaceId;

        private void OnBareFaceClicked()
        {
            var adventurer = Find(_selectedId);
            if (adventurer == null) return;
            _bareFaceId = _bareFaceId == adventurer.id ? null : adventurer.id;
            ShowDetail(adventurer);
        }

        /// <summary>상세 창의 [해고]. 한 번 누르면 확인 문구로 바뀌고, 다시 누르면 보유 목록에서 내보낸다.</summary>
        private void OnDismissClicked()
        {
            var adventurer = Find(_selectedId);
            if (adventurer == null) return;

            if (_dismissArmedId != adventurer.id)
            {
                _dismissArmedId = adventurer.id;
                dismissLabel.text = GameText.Get("camp.detail.dismiss_confirm");
                return;
            }

            // 도플갱어를 해고해도 아무 일도 일어나지 않고 그냥 빠진다.
            _dismissArmedId = null;
            _selectedId = null;
            GameSession.State.RemoveAdventurer(adventurer);
            GameSession.Commit();
        }

        private void ShowDetail(AdventurerData adventurer)
        {
            if (_dismissArmedId != adventurer.id)
            {
                _dismissArmedId = null;
                dismissLabel.text = GameText.Get("camp.detail.dismiss");
            }

            // 다른 용병을 열면 무장한 모습부터 보여 준다.
            if (_bareFaceId != adventurer.id) _bareFaceId = null;
            var bare = _bareFaceId == adventurer.id;

            detailPanel.SetActive(true);
            CampPanelFit.Fit((RectTransform)detailPanel.transform);
            detailSkills.Show(adventurer);
            if (bare)
                detailPortrait.Show(adventurer.appearance);
            else
                detailPortrait.ShowArmored(adventurer.displayIdentity.job);
            bareFaceLabel.text = GameText.Get(bare ? "camp.detail.show_armor" : "camp.detail.show_bare_face");
            detailInfirmaryButton.gameObject.SetActive(adventurer.IsInInfirmary);

            var identity = adventurer.displayIdentity;
            var role = JobCatalog.GetRole(identity.job);

            // 실제 정체는 보여 주지 않는다 (기획서 4.1). 보이는 정보는 제출 서류 기준이다.
            detailNameText.text = identity.name;
            // <pos>는 첫 줄만 옮긴다. 긴 값이 줄바꿈돼도 오른쪽 칸에 맞도록 <indent>를 쓴다.
            detailInfoText.text =
                InfoLine("identity.job", identity.JobText) +
                InfoLine("camp.detail.role", JobCatalog.Label(role)) +
                // 오른쪽 칸이 1열, ●가 적합한 열
                InfoLine("camp.detail.ranks", $"<mspace=0.9em>{JobCatalog.RankPattern(role)}</mspace>") +
                InfoLine("identity.affiliation", identity.AffiliationText) +
                InfoLine("identity.origin", identity.OriginText) +
                InfoLine("camp.detail.health", RosterRow.HealthText(adventurer)) +
                InfoLine("camp.detail.location", RosterRow.PlaceText(adventurer)).TrimEnd();
        }

        private static string InfoLine(string labelKey, string value) => $"{GameText.Get(labelKey)}<indent=4.6em>{value}</indent>\n";

        private void CloseDetail()
        {
            if (_selectedId != null)
            {
                _selectedId = null;
                _dismissArmedId = null;
                _bareFaceId = null;
                ShowInfirmary();
                foreach (var row in _rows)
                    row.GetComponent<Image>().color = RosterRow.RowColor;
            }

            detailPanel.SetActive(false);
        }

        // ------------------------------------------------------------------
        // 치료소 배치 (끌어 놓기)
        // ------------------------------------------------------------------

        public void BeginDrag(string adventurerId, PointerEventData eventData)
        {
            var adventurer = Find(adventurerId);
            // 캠프에서 놓을 곳은 치료소뿐이라 창이 열려 있을 때만 끈다.
            if (adventurer == null || !infirmary.IsOpen) return;

            CancelDrag();
            _removeId = null;
            CloseDetail(); // 상세 창이 치료소 칸을 가리지 않게 한다.
            ShowInfirmary();
            _drag.Begin(adventurer, eventData);
            rosterDropHighlight.SetActive(adventurer.IsInInfirmary);
        }

        public void MoveDrag(PointerEventData eventData) => _drag.Move(eventData);

        public void EndDrag() => CancelDrag();

        private void LateUpdate()
        {
            if (_drag.IsAbandoned) CancelDrag();
        }

        /// <summary>끌던 용병을 놓았다. 치료소 칸이 차 있으면 자리를 바꾸고, 목록에 놓으면 치료소에서 뺀다.</summary>
        public void DropOn(CampDropZone zone, int number)
        {
            var adventurer = Find(_drag.AdventurerId);
            CancelDrag(); // 아래 Commit이 목록을 다시 만들면 끌던 줄의 OnEndDrag가 오지 않는다.
            if (adventurer == null) return;

            if (zone != CampDropZone.Infirmary)
            {
                SendToCamp(adventurer.id);
                return;
            }

            if (adventurer.infirmarySlot == number || number > GameSession.State.OpenInfirmarySlots) return;
            GameSession.State.AssignToInfirmary(adventurer, number);
            GameSession.Commit();
        }

        public void HoverTarget(CampDropZone zone, int number, bool entered)
        {
            if (_drag.AdventurerId == null || zone != CampDropZone.Infirmary) return;
            foreach (var slot in infirmary.Slots)
                if (slot.Slot == number) slot.SetHovered(entered);
        }

        /// <summary>치료소에 있는 용병을 빼서 캠프로 돌려보낸다. 파티에서 빼는 것은 던전 화면에서 한다.</summary>
        public void SendToCamp(string adventurerId)
        {
            var adventurer = Find(adventurerId);
            if (adventurer == null || !adventurer.IsInInfirmary) return;
            _removeId = null;
            GameSession.State.RemoveFromInfirmary(adventurer);
            GameSession.Commit();
        }

        private void CancelDrag()
        {
            _drag.Cancel();
            rosterDropHighlight.SetActive(false);
            foreach (var slot in infirmary.Slots) slot.SetHovered(false);
        }

        private static AdventurerData Find(string id)
            => id == null ? null : GameSession.State.adventurers.FirstOrDefault(a => a.id == id);
    }
}
