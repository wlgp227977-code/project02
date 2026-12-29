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
    /// 오른쪽 보유 용병 목록, 누르면 열리는 용병 상세, 아래쪽 바(골드·할 일·인벤토리·하룻밤 보내기), 왼쪽 위의 날짜.
    /// 치료소를 누르면 9칸짜리 창이 열린다. 용병을 끌어 칸에 놓아 넣고, 목록으로 끌어 놓거나 오른쪽 클릭으로 뺀다. 칸을 누르면 칸 가운데에 빼기 버튼이 나온다.
    /// 훈련소를 누르면 스킬을 강화하는 창(TrainingPanel)이 열리고, 목록에서 용병을 끌어다 놓아 훈련할 용병을 고른다.
    /// 상점을 누르면 장착 아이템을 사고파는 창(ShopPanel)이 열리고, 산 것은 인벤토리(StoragePanel)에 들어간다.
    /// 대장간을 누르면 장착 아이템을 확률로 강화하는 창(BlacksmithPanel)이 열린다.
    /// 던전을 누르면 입구로 확대되며(DungeonEntrance) 던전 씬으로 넘어간다. 파티는 거기서 편성한다 (PartySetupView).
    /// </summary>
    public class CampView : MonoBehaviour, IMercenaryDragOwner
    {
        [SerializeField] private TMP_Text dayText;

        [Header("Bottom Bar")]
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private Button recruitButton;
        [SerializeField] private ExpeditionResultView expeditionResult;
        [SerializeField] private Button nightButton;
        [SerializeField] private NightCurtain nightCurtain;
        [SerializeField] private Button inventoryButton;
        [SerializeField] private StoragePanel inventory;
        [SerializeField] private Button questButton;
        [SerializeField] private QuestWindow quests;

        [Header("Roster")]
        [SerializeField] private TMP_Text rosterHeader;
        [SerializeField] private RectTransform rosterContent;
        [SerializeField] private TMP_Text rosterEmptyText;
        [SerializeField] private GameObject rosterDropHighlight;

        [Header("Infirmary")]
        [SerializeField] private Button infirmaryButton;
        [SerializeField] private InfirmaryPanel infirmary;

        [Header("Other Buildings")]
        [Tooltip("훈련소, 대장간, 상점")]
        [SerializeField] private Button[] facilityButtons = new Button[0];
        [Tooltip("facilityButtons와 같은 순서")]
        [SerializeField] private CampWindow[] facilityWindows = new CampWindow[0];

        [Tooltip("facilityWindows에도 들어 있는 훈련소 창")]
        [SerializeField] private TrainingPanel training;

        [Tooltip("facilityWindows에도 들어 있는 상점 창")]
        [SerializeField] private ShopPanel shop;

        [Tooltip("facilityWindows에도 들어 있는 대장간 창")]
        [SerializeField] private BlacksmithPanel blacksmith;

        [Header("Dungeon")]
        [SerializeField] private Button dungeonButton;
        [SerializeField] private DungeonEntrance dungeonEntrance;

        [Header("Detail")]
        [SerializeField] private MercenaryDetailPanel detail;

        /// <summary>목록의 줄. 용병의 id로 찾는다.</summary>
        private readonly Dictionary<string, Image> _rows = new Dictionary<string, Image>();
        private string _selectedId;
        private MercenaryDrag _drag;

        /// <summary>훈련소에서 고른 용병의 id. 창을 닫았다가 다시 열어도 남는다.</summary>
        private string _traineeId;

        /// <summary>치료소 칸 가운데에 빼기 버튼이 나와 있는 용병의 id.</summary>
        private string _removeId;

        private void Awake()
        {
            _drag = new MercenaryDrag((RectTransform)transform);
            recruitButton.onClick.AddListener(() =>
            {
                if (!expeditionResult.IsOpen) SceneFlow.GoToRecruitment();
            });

            detail.CloseButton.onClick.AddListener(CloseDetail);
            detail.InfirmaryButton.onClick.AddListener(() => SetInfirmaryOpen(true));
            detail.DismissConfirmed += OnDismissConfirmed;
            detail.Close();
            rosterDropHighlight.SetActive(false);

            nightButton.onClick.AddListener(OnNightClicked);
            inventoryButton.onClick.AddListener(() => ToggleWindow(inventory));
            inventory.CloseButton.onClick.AddListener(CloseWindows);
            questButton.onClick.AddListener(() => ToggleWindow(quests));
            quests.CloseButton.onClick.AddListener(CloseWindows);
            for (var i = 0; i < facilityButtons.Length; i++)
            {
                var window = facilityWindows[i];
                facilityButtons[i].onClick.AddListener(() => ToggleWindow(window));
                window.CloseButton.onClick.AddListener(CloseWindows);
            }

            training.UpgradeClicked += skillId =>
            {
                if (GameSession.State.UpgradeSkill(Find(_traineeId), skillId)) GameSession.Commit();
            };
            shop.BuyClicked += index =>
            {
                if (GameSession.State.BuyEquipment(index)) GameSession.Commit();
            };
            shop.SellClicked += index =>
            {
                GameSession.State.SellEquipment(index);
                GameSession.Commit();
            };
            blacksmith.UpgradeClicked += item =>
            {
                if (!GameSession.State.CanUpgradeEquipment(item)) return;
                blacksmith.SetResult(GameSession.State.UpgradeEquipment(item, new System.Random()));
                GameSession.Commit();
            };
            CloseWindows();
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
            CloseWindows();
            infirmary.SetOpen(false);
            dungeonEntrance.Enter(SceneFlow.GoToDungeon);
        }

        /// <summary>탐험을 가지 않고 하룻밤을 보낸다. 화면이 어두운 동안 처리하고, 밝아지면서 결과를 보여 준다.</summary>
        private void OnNightClicked()
        {
            if (expeditionResult.IsOpen || dungeonEntrance.IsEntering || nightCurtain.IsPlaying) return;
            CloseDetail();
            CloseWindows();
            infirmary.SetOpen(false);

            ExpeditionReport report = null;
            nightCurtain.Play(() =>
            {
                report = Expedition.PassNight(GameSession.State, new System.Random());
                GameSession.Commit();
                return GameText.Get("camp.day", ("day", GameSession.State.day));
            }, () => expeditionResult.Show(report));
        }

        /// <summary>인벤토리, 할 일, 건물 창을 여닫는다. 캠프 가운데에는 창을 하나만 둔다.</summary>
        private void ToggleWindow(CampWindow window)
        {
            if (expeditionResult.IsOpen || dungeonEntrance.IsEntering || nightCurtain.IsPlaying) return;
            var open = !window.IsOpen;
            CloseDetail();
            CloseWindows();
            infirmary.SetOpen(false);
            window.SetOpen(open);
            ShowQuests();
            ShowTraining();
            ShowEquipment();
            UpdateRows();
        }

        private void CloseWindows()
        {
            inventory.SetOpen(false);
            quests.SetOpen(false);
            foreach (var window in facilityWindows) window.SetOpen(false);
            UpdateRows();
        }

        private void ShowTraining()
        {
            if (training.IsOpen) training.Show(GameSession.State, Find(_traineeId));
        }

        private void ShowEquipment()
        {
            if (shop.IsOpen) shop.Show(GameSession.State);
            if (blacksmith.IsOpen) blacksmith.Show(GameSession.State);
            if (inventory.IsOpen) inventory.Show(GameSession.State.equipment);
        }

        private void ShowQuests()
        {
            if (quests.IsOpen) quests.Show(GameSession.State);
        }

        private void OnInfirmaryClicked() => SetInfirmaryOpen(!infirmary.IsOpen);

        private void SetInfirmaryOpen(bool open)
        {
            if (expeditionResult.IsOpen) return;
            CloseDetail(); // 상세 창이 치료소 칸을 가리지 않게 한다.
            CloseWindows();
            _removeId = null;
            infirmary.SetOpen(open);
            ShowInfirmary();
        }

        private void OnEnable()
        {
            GameSession.Changed += Refresh;
            GameSettings.LanguageChanged += Refresh;
            Refresh();
        }

        private void Start()
        {
            // 던전에서 돌아온 결과 화면에서 범인을 처리하기 전에 게임을 껐으면, 다시 켰을 때 처리부터 하게 한다.
            if (!expeditionResult.IsOpen && Expedition.PendingCulprits(GameSession.State).Count > 0)
                expeditionResult.Show(null);
        }

        private void OnDisable()
        {
            GameSession.Changed -= Refresh;
            GameSettings.LanguageChanged -= Refresh;
        }

        private void Refresh()
        {
            CancelDrag(); // 목록을 다시 만들면 끌던 줄이 사라져 끌기를 이어 갈 수 없다.
            var state = GameSession.State;
            dayText.text = GameText.Get("camp.title", ("day", state.day));
            goldText.text = GameText.Get("common.gold", ("gold", state.gold));
            rosterHeader.text = GameText.Get("common.roster_count", ("count", state.adventurers.Count), ("max", GameRules.MaxRoster));
            RebuildRows(state.adventurers);
            ShowInfirmary();
            ShowQuests();
            ShowTraining();
            ShowEquipment();

            var selected = state.adventurers.FirstOrDefault(a => a.id == _selectedId);
            if (selected == null) CloseDetail();
            else detail.Show(selected);
        }

        // ------------------------------------------------------------------
        // 목록
        // ------------------------------------------------------------------

        private void RebuildRows(IReadOnlyList<AdventurerData> adventurers)
        {
            foreach (var row in _rows.Values) Destroy(row.gameObject);
            _rows.Clear();

            rosterEmptyText.gameObject.SetActive(adventurers.Count == 0);
            foreach (var adventurer in adventurers)
                _rows.Add(adventurer.id, CreateRow(adventurer));
            UpdateRows();
        }

        /// <summary>상세 창이나 훈련소에서 보고 있는 용병의 줄을 밝게 하고, 지금 끌 수 있는 줄을 정한다.</summary>
        private void UpdateRows()
        {
            var id = training.IsOpen ? _traineeId : _selectedId;
            foreach (var row in _rows)
            {
                row.Value.color = row.Key == id ? RosterRow.SelectedColor : RosterRow.RowColor;
                // 치료소에 있는 용병의 자리는 치료소 창에서만 옮긴다. 훈련은 자리를 옮기지 않으므로 누구나 끌 수 있다.
                row.Value.GetComponent<CampDragItem>().CanDrag = training.IsOpen || Find(row.Key)?.IsInInfirmary != true;
            }
        }

        private Image CreateRow(AdventurerData adventurer)
        {
            var background = RosterRow.Create(rosterContent, adventurer);

            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var id = adventurer.id;
            button.onClick.AddListener(() => ToggleDetail(id));
            var dragItem = background.gameObject.AddComponent<CampDragItem>();
            dragItem.AdventurerId = id;
            return background;
        }

        // ------------------------------------------------------------------
        // 상세
        // ------------------------------------------------------------------

        private void ToggleDetail(string id)
        {
            CloseWindows();
            _selectedId = _selectedId == id ? null : id;
            _removeId = null;
            Refresh();
        }

        /// <summary>해고한 용병을 보유 목록에서 내보낸다. 도플갱어를 해고해도 아무 일도 일어나지 않고 그냥 빠진다.</summary>
        private void OnDismissConfirmed(AdventurerData adventurer)
        {
            _selectedId = null;
            GameSession.State.RemoveAdventurer(adventurer);
            GameSession.Commit();
        }

        private void CloseDetail()
        {
            if (_selectedId != null)
            {
                _selectedId = null;
                ShowInfirmary();
                UpdateRows();
            }

            detail.Close();
        }

        // ------------------------------------------------------------------
        // 치료소 배치와 훈련할 용병 고르기 (끌어 놓기)
        // ------------------------------------------------------------------

        public void BeginDrag(string adventurerId, PointerEventData eventData)
        {
            var adventurer = Find(adventurerId);
            // 캠프에서 놓을 곳은 치료소와 훈련소뿐이라 창이 열려 있을 때만 끈다.
            if (adventurer == null || !infirmary.IsOpen && !training.IsOpen) return;

            CancelDrag();
            _removeId = null;
            CloseDetail(); // 상세 창이 치료소 칸을 가리지 않게 한다.
            ShowInfirmary();
            _drag.Begin(adventurer, eventData);
            rosterDropHighlight.SetActive(infirmary.IsOpen && adventurer.IsInInfirmary);
            training.SetDropHint(training.IsOpen, false);
        }

        public void MoveDrag(PointerEventData eventData) => _drag.Move(eventData);

        public void EndDrag() => CancelDrag();

        private void LateUpdate()
        {
            if (_drag.IsAbandoned) CancelDrag();
        }

        /// <summary>끌던 용병을 놓았다. 치료소 칸이 차 있으면 자리를 바꾸고, 목록에 놓으면 치료소에서 뺀다. 훈련소에 놓으면 그 용병을 훈련한다.</summary>
        public void DropOn(CampDropZone zone, int number)
        {
            var adventurer = Find(_drag.AdventurerId);
            CancelDrag(); // 아래 Commit이 목록을 다시 만들면 끌던 줄의 OnEndDrag가 오지 않는다.
            if (adventurer == null) return;

            if (training.IsOpen)
            {
                if (zone != CampDropZone.Training) return; // 목록에 도로 놓으면 그만둔 것이다. 치료소에서 빼지 않는다.
                _traineeId = adventurer.id;
                ShowTraining();
                UpdateRows();
                return;
            }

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
            if (_drag.AdventurerId == null) return;
            if (zone == CampDropZone.Training) training.SetDropHint(true, entered);
            if (zone != CampDropZone.Infirmary) return;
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
            training.SetDropHint(false, false);
            foreach (var slot in infirmary.Slots) slot.SetHovered(false);
        }

        private static AdventurerData Find(string id)
            => id == null ? null : GameSession.State.adventurers.FirstOrDefault(a => a.id == id);
    }
}
