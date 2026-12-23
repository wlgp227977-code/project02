using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 캠프 메인 화면: 마을 건물(왼쪽 아래 모집 천막 + 치료소·던전·상점 등),
    /// 오른쪽 보유 용병 목록, 누르면 열리는 용병 상세, 아래쪽 바(골드·파티 4칸·탐험·모집).
    /// 파티는 용병을 끌어 칸에 놓아 편성하고, 목록으로 끌어 놓거나 오른쪽 클릭으로 뺀다.
    /// 치료소를 누르면 9칸짜리 창이 열리고, 같은 방법으로 용병을 넣고 뺀다. 칸을 누르면 칸 가운데에 빼기 버튼이 나온다.
    /// 던전을 누르면 입구로 확대되며(DungeonEntrance) 던전 씬으로 넘어간다.
    /// [탐험 다녀오기]는 1차 빌드의 탐험 1회를 대신하며, 결과 화면에서 습격 범인을 공개하고 처리한다.
    /// </summary>
    public class CampView : MonoBehaviour
    {
        [Header("Bottom Bar")]
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private Button expeditionButton;
        [SerializeField] private Button[] recruitButtons = new Button[0];
        [SerializeField] private ExpeditionResultView expeditionResult;

        [Header("Roster")]
        [SerializeField] private TMP_Text rosterHeader;
        [SerializeField] private RectTransform rosterContent;
        [SerializeField] private TMP_Text rosterEmptyText;

        [Header("Party")]
        [Tooltip("1열부터 4열 순서")]
        [SerializeField] private PartySlotView[] partySlots = new PartySlotView[0];
        [SerializeField] private TMP_Text partyHeader;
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
        private static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);

        private readonly List<GameObject> _rows = new List<GameObject>();
        private string _selectedId;

        /// <summary>치료소 칸 가운데에 빼기 버튼이 나와 있는 용병의 id.</summary>
        private string _removeId;

        private void Awake()
        {
            foreach (var button in recruitButtons)
                button.onClick.AddListener(() =>
                {
                    if (!expeditionResult.IsOpen) SceneFlow.GoToRecruitment();
                });

            expeditionButton.onClick.AddListener(OnExpeditionClicked);
            detailCloseButton.onClick.AddListener(CloseDetail);
            dismissButton.onClick.AddListener(OnDismissClicked);
            bareFaceButton.onClick.AddListener(OnBareFaceClicked);
            detailInfirmaryButton.onClick.AddListener(() => SetInfirmaryOpen(true));
            detailPanel.SetActive(false);
            rosterDropHighlight.SetActive(false);

            foreach (var slot in partySlots)
            {
                var s = slot;
                s.Button.onClick.AddListener(() =>
                {
                    if (s.AdventurerId != null) ToggleDetail(s.AdventurerId);
                });
            }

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
            // 결과 화면에서 범인을 처리하기 전에 게임을 껐으면, 다시 켰을 때 처리부터 하게 한다.
            if (Expedition.PendingCulprits(GameSession.State).Count > 0)
                ShowExpeditionResult(null);
        }

        // ------------------------------------------------------------------
        // 탐험 다녀오기 (1차 빌드)
        // ------------------------------------------------------------------

        private void OnExpeditionClicked()
        {
            var state = GameSession.State;
            if (expeditionResult.IsOpen || !Expedition.CanStart(state) || Expedition.PendingCulprits(state).Count > 0) return;

            CloseDetail();
            infirmary.SetOpen(false);
            var report = Expedition.Run(state, new System.Random());
            GameSession.Commit();
            ShowExpeditionResult(report);
        }

        private void ShowExpeditionResult(ExpeditionReport report)
        {
            expeditionResult.Show(report, Expedition.PendingCulprits(GameSession.State), () =>
            {
                var disposed = Expedition.DisposeCulprits(GameSession.State);
                GameSession.Commit();
                return disposed;
            });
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
            // 파티에 1명 이상 있어야 탐험할 수 있다 (기획서 4.3).
            expeditionButton.interactable = Expedition.CanStart(state) && Expedition.PendingCulprits(state).Count == 0;
            RebuildRows(state.adventurers);

            foreach (var slot in partySlots)
            {
                var member = state.GetAtRank(slot.Rank);
                slot.Show(member, member != null && member.id == _selectedId);
            }
            ShowInfirmary();
            partyHeader.text = GameText.Get("camp.party_count", ("count", state.Party.Count()), ("max", GameRules.PartySize));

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
                foreach (var slot in partySlots)
                    slot.Show(GameSession.State.GetAtRank(slot.Rank), false);
                ShowInfirmary();
                foreach (var row in _rows)
                    row.GetComponent<Image>().color = RosterRow.RowColor;
            }

            detailPanel.SetActive(false);
        }

        // ------------------------------------------------------------------
        // 파티 편성과 치료소 배치 (끌어 놓기)
        // ------------------------------------------------------------------

        private string _draggingId;
        private RectTransform _ghost;

        public void BeginDrag(string adventurerId, PointerEventData eventData)
        {
            var adventurer = Find(adventurerId);
            if (adventurer == null) return;

            CancelDrag();
            _removeId = null;
            if (infirmary.IsOpen) CloseDetail(); // 상세 창이 치료소 칸을 가리지 않게 한다.
            ShowInfirmary();
            _draggingId = adventurerId;
            // 끌다가 제자리에 놓아도 클릭으로 처리되어 상세 창이 열리지 않게 한다.
            eventData.eligibleForClick = false;

            _ghost = NewUi("DragGhost", transform);
            _ghost.sizeDelta = new Vector2(300f, 110f);
            var back = _ghost.gameObject.AddComponent<Image>();
            back.sprite = PlaceholderSprites.Rounded;
            back.type = Image.Type.Sliced;
            back.color = new Color(RowSelectedColor.r, RowSelectedColor.g, RowSelectedColor.b, 0.9f);
            back.raycastTarget = false;
            var face = FaceThumbnail.CreateArmored(_ghost, 90f, adventurer.displayIdentity.job);
            face.anchorMin = face.anchorMax = new Vector2(0f, 0.5f);
            face.pivot = new Vector2(0f, 0.5f);
            face.anchoredPosition = new Vector2(10f, 0f);
            var name = Label("Name", _ghost, adventurer.displayIdentity.name, 30, LightText, FontStyles.Bold);
            name.rectTransform.anchorMin = Vector2.zero;
            name.rectTransform.anchorMax = Vector2.one;
            name.rectTransform.offsetMin = new Vector2(112f, 0f);
            name.rectTransform.offsetMax = new Vector2(-10f, 0f);
            name.alignment = TextAlignmentOptions.Left;

            rosterDropHighlight.SetActive(adventurer.IsInParty || adventurer.IsInInfirmary);
            MoveDrag(eventData);
        }

        public void MoveDrag(PointerEventData eventData)
        {
            if (_ghost == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)transform, eventData.position, eventData.pressEventCamera, out var local);
            _ghost.anchoredPosition = local;
        }

        public void EndDrag() => CancelDrag();

        /// <summary>
        /// 끌던 줄이 사라지거나 게임 창 밖에서 버튼을 떼면 OnEndDrag가 오지 않아 끌던 그림이 화면에 남는다.
        /// 버튼이 떨어져 있으면 여기서 정리한다. 놓기(OnDrop)는 Update에서 먼저 처리되므로 LateUpdate에서 확인한다.
        /// </summary>
        private void LateUpdate()
        {
            if (_draggingId == null) return;
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.isPressed) CancelDrag();
        }

        /// <summary>끌던 용병을 놓았다. 파티·치료소 칸이 차 있으면 자리를 바꾸고, 목록에 놓으면 파티나 치료소에서 뺀다.</summary>
        public void DropOn(CampDropZone zone, int number)
        {
            var adventurer = Find(_draggingId);
            CancelDrag(); // 아래 Commit이 목록을 다시 만들면 끌던 줄의 OnEndDrag가 오지 않는다.
            if (adventurer == null) return;

            switch (zone)
            {
                case CampDropZone.Party:
                    if (adventurer.partyRank == number) return;
                    GameSession.State.AssignToParty(adventurer, number);
                    GameSession.Commit();
                    break;
                case CampDropZone.Infirmary:
                    if (adventurer.infirmarySlot == number || number > GameSession.State.OpenInfirmarySlots) return;
                    GameSession.State.AssignToInfirmary(adventurer, number);
                    GameSession.Commit();
                    break;
                default:
                    SendToCamp(adventurer.id);
                    break;
            }
        }

        public void HoverTarget(CampDropZone zone, int number, bool entered)
        {
            if (_draggingId == null) return;
            if (zone == CampDropZone.Party)
            {
                foreach (var slot in partySlots)
                    if (slot.Rank == number) slot.SetHovered(entered);
            }
            else if (zone == CampDropZone.Infirmary)
            {
                foreach (var slot in infirmary.Slots)
                    if (slot.Slot == number) slot.SetHovered(entered);
            }
        }

        /// <summary>파티나 치료소에 있는 용병을 빼서 캠프로 돌려보낸다.</summary>
        public void SendToCamp(string adventurerId)
        {
            var adventurer = Find(adventurerId);
            if (adventurer == null || !(adventurer.IsInParty || adventurer.IsInInfirmary)) return;
            _removeId = null;
            GameSession.State.RemoveFromParty(adventurer);
            GameSession.State.RemoveFromInfirmary(adventurer);
            GameSession.Commit();
        }

        private void CancelDrag()
        {
            _draggingId = null;
            if (_ghost != null) Destroy(_ghost.gameObject);
            _ghost = null;
            rosterDropHighlight.SetActive(false);
            foreach (var slot in partySlots) slot.SetHovered(false);
            foreach (var slot in infirmary.Slots) slot.SetHovered(false);
        }

        private static AdventurerData Find(string id)
            => id == null ? null : GameSession.State.adventurers.FirstOrDefault(a => a.id == id);

        // ------------------------------------------------------------------
        // UI 생성 도우미
        // ------------------------------------------------------------------

        private static RectTransform NewUi(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static TextMeshProUGUI Label(string name, Transform parent, string text, float size, Color color, FontStyles style)
        {
            var label = NewUi(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.fontStyle = style;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
            return label;
        }
    }
}
