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
    /// 캠프 메인 화면: 마을 건물(왼쪽 아래 모집 천막 + 기능을 붙일 건물 5개),
    /// 오른쪽 보유 용병 목록, 누르면 열리는 용병 상세, 아래쪽 바(골드·파티 4칸·탐험·모집).
    /// 파티는 용병을 끌어 칸에 놓아 편성하고, 목록으로 끌어 놓거나 오른쪽 클릭으로 뺀다.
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

        private static readonly Color RowSelectedColor = new Color(0.36f, 0.25f, 0.17f);
        private static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);
        private static readonly Color InjuredText = new Color(0.93f, 0.45f, 0.38f);
        private static readonly Color HealthyText = new Color(0.62f, 0.82f, 0.55f);

        private readonly List<GameObject> _rows = new List<GameObject>();
        private string _selectedId;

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
            var state = GameSession.State;
            goldText.text = $"Gold  <b>{state.gold:N0}</b>";
            rosterHeader.text = $"Mercenaries {state.adventurers.Count}/{GameRules.MaxRoster}";
            // 파티에 1명 이상 있어야 탐험할 수 있다 (기획서 4.3).
            expeditionButton.interactable = Expedition.CanStart(state) && Expedition.PendingCulprits(state).Count == 0;
            RebuildRows(state.adventurers);

            foreach (var slot in partySlots)
            {
                var member = state.GetAtRank(slot.Rank);
                slot.Show(member, member != null && member.id == _selectedId);
            }
            partyHeader.text = $"Party {state.Party.Count()}/{GameRules.PartySize}";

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
            background.gameObject.AddComponent<CampDragItem>().AdventurerId = id;
            return background.gameObject;
        }

        // ------------------------------------------------------------------
        // 상세
        // ------------------------------------------------------------------

        private void ToggleDetail(string id)
        {
            _selectedId = _selectedId == id ? null : id;
            _dismissArmedId = null;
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
                dismissLabel.text = "Really dismiss?";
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
                dismissLabel.text = "Dismiss";
            }

            // 다른 용병을 열면 무장한 모습부터 보여 준다.
            if (_bareFaceId != adventurer.id) _bareFaceId = null;
            var bare = _bareFaceId == adventurer.id;

            detailPanel.SetActive(true);
            if (bare)
                detailPortrait.Show(adventurer.appearance);
            else
                detailPortrait.ShowArmored(adventurer.displayIdentity.job);
            bareFaceLabel.text = bare ? "Armor" : "Bare Face";

            var identity = adventurer.displayIdentity;
            var role = JobCatalog.GetRole(identity.job);
            var place = adventurer.IsInParty ? $"Party · Rank {adventurer.partyRank}" : "Camp";
            var conditionColor = adventurer.condition == AdventurerCondition.Injured ? "#EE7361" : "#9ED18C";

            // 실제 정체는 보여 주지 않는다 (기획서 4.1). 보이는 정보는 제출 서류 기준이다.
            detailNameText.text = identity.name;
            // <pos>는 첫 줄만 옮긴다. 긴 값이 줄바꿈돼도 오른쪽 칸에 맞도록 <indent>를 쓴다.
            detailInfoText.text =
                $"Job<indent=4.6em>{identity.job}</indent>\n" +
                $"Role<indent=4.6em>{JobCatalog.Label(role)}</indent>\n" +
                // 오른쪽 칸이 1열, ●가 적합한 열
                $"Ranks<indent=4.6em><mspace=0.9em>{JobCatalog.RankPattern(role)}</mspace></indent>\n" +
                $"Company<indent=4.6em>{identity.affiliation}</indent>\n" +
                $"Origin<indent=4.6em>{identity.origin}</indent>\n" +
                $"Status<indent=4.6em><color={conditionColor}>{JobCatalog.Label(adventurer.condition)}</color></indent>\n" +
                $"Location<indent=4.6em>{place}</indent>";
        }

        private void CloseDetail()
        {
            if (_selectedId != null)
            {
                _selectedId = null;
                _dismissArmedId = null;
                _bareFaceId = null;
                foreach (var slot in partySlots)
                    slot.Show(GameSession.State.GetAtRank(slot.Rank), false);
                foreach (var row in _rows)
                    row.GetComponent<Image>().color = RosterRow.RowColor;
            }

            detailPanel.SetActive(false);
        }

        // ------------------------------------------------------------------
        // 파티 편성 (끌어 놓기)
        // ------------------------------------------------------------------

        private string _draggingId;
        private RectTransform _ghost;

        public void BeginDrag(string adventurerId, PointerEventData eventData)
        {
            var adventurer = Find(adventurerId);
            if (adventurer == null) return;

            CancelDrag();
            _draggingId = adventurerId;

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

            rosterDropHighlight.SetActive(adventurer.IsInParty);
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

        /// <summary>끌던 용병을 놓았다. rank 1~4는 그 열로(차 있으면 자리 바꿈), 0은 파티에서 빼기.</summary>
        public void DropOn(int rank)
        {
            var adventurer = Find(_draggingId);
            CancelDrag(); // 아래 Commit이 목록을 다시 만들면 끌던 줄의 OnEndDrag가 오지 않는다.
            if (adventurer == null) return;

            if (rank == CampDropTarget.Roster)
            {
                if (!adventurer.IsInParty) return;
                GameSession.State.RemoveFromParty(adventurer);
            }
            else
            {
                if (adventurer.partyRank == rank) return;
                GameSession.State.AssignToParty(adventurer, rank);
            }

            GameSession.Commit();
        }

        public void HoverTarget(int rank, bool entered)
        {
            if (_draggingId == null || rank == CampDropTarget.Roster) return;
            foreach (var slot in partySlots)
                if (slot.Rank == rank) slot.SetHovered(entered);
        }

        public void RemoveFromParty(string adventurerId)
        {
            var adventurer = Find(adventurerId);
            if (adventurer == null || !adventurer.IsInParty) return;
            GameSession.State.RemoveFromParty(adventurer);
            GameSession.Commit();
        }

        private void CancelDrag()
        {
            _draggingId = null;
            if (_ghost != null) Destroy(_ghost.gameObject);
            _ghost = null;
            rosterDropHighlight.SetActive(false);
            foreach (var slot in partySlots) slot.SetHovered(false);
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
