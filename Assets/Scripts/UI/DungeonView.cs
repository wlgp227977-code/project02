using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Combat;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using NotMyCompanion.Dungeon;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 던전 화면: 암흑 속에 스테이지가 원으로 놓여 있고, 들어갈 수 있는 스테이지에만 불이 들어와 있다.
    /// 캠프의 입구 연출(DungeonEntrance)이 검은 화면으로 끝나므로 검은 화면에서 서서히 밝아진다.
    /// 스테이지를 고르는 화면에서 파티도 편성한다 (PartySetupView).
    /// 불이 켜진 스테이지를 누르면 보급품 상점(SupplyShopView)이 뜨고, 입장을 누르면 새 지도의 입구 방으로 들어간다. 방과 전투는 BattleView, 지도는 DungeonMapView가 보여 준다.
    /// 전투를 치르고 나오면 탐험 1회로 쳐서 결과 화면에서 습격 범인을 공개하고 처리한다.
    /// </summary>
    public class DungeonView : MonoBehaviour
    {
        private const float FadeInDuration = 0.8f;
        private const float ScreenFadeDuration = 0.35f;
        private const float RoomTalkDelay = 0.6f; // 화면이 밝아진 다음에 말한다.
        private const float ReactionDelay = 0.3f;
        private const float StageTooltipGap = 24f;

        private static readonly Color LitColor = new Color(1f, 0.72f, 0.34f);
        private static readonly Color LitText = new Color(0.22f, 0.10f, 0.04f);
        private static readonly Color UnlitColor = new Color(0.055f, 0.050f, 0.065f);
        private static readonly Color UnlitText = new Color(0.13f, 0.12f, 0.15f);

        [Tooltip("스테이지 선택 화면 전체. 전투와 방은 UI 뒤의 월드에 그려지므로 탐험하는 동안 끈다")]
        [SerializeField] private GameObject stageSelect;
        [Tooltip("스테이지를 나타내는 원. 1번 스테이지부터 순서대로")]
        [SerializeField] private Image[] stageCircles = new Image[0];
        [Tooltip("스테이지의 원에 적힌 번호. 1번 스테이지부터 순서대로")]
        [SerializeField] private TMP_Text[] stageNumbers = new TMP_Text[0];
        [Tooltip("스테이지를 누르는 버튼. 1번 스테이지부터 순서대로")]
        [SerializeField] private Button[] stageButtons = new Button[0];
        [Tooltip("불이 켜진 스테이지 둘레로 번지는 빛의 묶음. 1번 스테이지부터 순서대로")]
        [SerializeField] private GameObject[] stageLights = new GameObject[0];
        [Tooltip("스테이지에 마우스를 올리면 옆에 뜨는 정보")]
        [SerializeField] private SkillTooltip stageTooltip;
        [SerializeField] private Button campButton;
        [SerializeField] private TMP_Text noticeText;
        [SerializeField] private DungeonMapView mapView;
        [SerializeField] private BattleView battleView;
        [Tooltip("던전에 들어가기 직전에 뜨는 보급품 상점")]
        [SerializeField] private SupplyShopView supplyShop;
        [SerializeField] private ExpeditionResultView expeditionResult;
        [SerializeField] private CanvasGroup blackout;

        private bool _isReady; // 들어올 때 밝아지는 연출이 끝났다.
        private bool _isFading;
        private string _noticeKey; // 없으면 null
        private int _noticeStage; // 알림에 나오는 스테이지의 번호
        private int _hoveredStage; // 마우스를 올린 스테이지의 번호. 없으면 0

        /// <summary>진행 중인 탐험. 저장하지 않으므로 게임을 끄거나 나가면 사라진다.</summary>
        private DungeonRun _run;
        private PartyTalk _partyTalk;
        private DungeonRoom _battleRoom; // 마지막으로 싸운 방

        /// <summary>탐험하지 않고 스테이지를 고르는 화면에 있는지.</summary>
        public bool IsSelectingStage => !_isFading && !battleView.IsOpen && !supplyShop.IsOpen;

        private void Awake()
        {
            // 임시 도형은 씬에 저장되지 않아 실행할 때 넣는다.
            foreach (var circle in stageCircles) circle.sprite = PlaceholderSprites.Circle;
            foreach (var glow in stageLights.SelectMany(lights => lights.GetComponentsInChildren<Image>(true))) glow.sprite = PlaceholderSprites.Glow;
            for (var i = 0; i < stageCircles.Length; i++)
            {
                var number = i + 1;
                stageCircles[i].GetComponent<StageHoverGlow>().Hovered += isOver => HoverStage(isOver ? number : 0);
                stageButtons[i].onClick.AddListener(() => OnStageClicked(StageCatalog.Find(number)));
            }

            campButton.onClick.AddListener(() =>
            {
                if (!expeditionResult.IsOpen) SceneFlow.GoToCamp();
            });
            battleView.OnSupplySpent = kind => _run.Supplies.Spend(kind);
            battleView.OnFed = Feed;
            RefreshStages();
            ShowNotice(null);
            blackout.alpha = 1f;
        }

        private void OnEnable() => GameSettings.LanguageChanged += OnLanguageChanged;

        private void OnDisable() => GameSettings.LanguageChanged -= OnLanguageChanged;

        private void OnLanguageChanged()
        {
            ShowNotice(_noticeKey);
            HoverStage(_hoveredStage);
            if (_run == null || !battleView.IsShowingRoom) return;
            var (title, message) = DescribeRoom(_run.Current);
            battleView.SetRoomText(title, message);
        }

        private static bool IsOpen(int index) => StageCatalog.Find(index + 1) is Stage stage && GameSession.State.IsUnlocked(stage);

        /// <summary>들어갈 수 있는 스테이지에만 불을 켠다.</summary>
        private void RefreshStages()
        {
            for (var i = 0; i < stageCircles.Length; i++)
            {
                var isOpen = IsOpen(i);
                stageCircles[i].color = isOpen ? LitColor : UnlitColor;
                stageNumbers[i].color = isOpen ? LitText : UnlitText;
                stageLights[i].SetActive(isOpen);
                stageButtons[i].interactable = isOpen;
            }
        }

        /// <summary>스테이지의 이름과 보스, 보상을 원 옆에 보여 준다. 오른쪽에는 용병 목록이 있어 오른쪽 스테이지는 원의 왼쪽에 띄운다.</summary>
        /// <param name="number">0이면 숨긴다.</param>
        private void HoverStage(int number)
        {
            _hoveredStage = number;
            if (number == 0)
            {
                stageTooltip.Hide();
                return;
            }

            var circle = stageCircles[number - 1].rectTransform;
            var side = circle.anchoredPosition.x < 0f ? 1f : -1f;
            var tooltip = (RectTransform)stageTooltip.transform;
            tooltip.pivot = new Vector2(side > 0f ? 0f : 1f, 0.5f);
            tooltip.anchoredPosition = circle.anchoredPosition + new Vector2(side * (circle.rect.width * 0.5f + StageTooltipGap), 0f);
            var (title, detail) = StageInfoText.Describe(number);
            stageTooltip.Show(title, detail);
        }

        /// <param name="key">스트링 테이블의 키. null이면 지운다.</param>
        private void ShowNotice(string key)
        {
            _noticeKey = key;
            noticeText.text = key == null ? "" : GameText.Get(key, ("number", _noticeStage));
        }

        private IEnumerator Start()
        {
            yield return UiTween.Fade(blackout, 0f, FadeInDuration);
            blackout.gameObject.SetActive(false);
            _isReady = true;
        }

        /// <summary>던전에 있는 동안 횃불이 타고, 어두운 방에서는 스트레스가 오른다. 전투 중에도 타고, 화면이 바뀌거나 전투 결과를 보거나 게임을 멈춘 동안에는 타지 않는다.</summary>
        private void Update()
        {
            if (_run == null || _isFading || battleView.IsShowingResult) return;
            _run.Light.Burn(Time.deltaTime);
            if (!battleView.IsShowingRoom) return; // 전투에서는 라운드마다 오른다 (Battle).
            var changes = _run.SpendTime(Time.deltaTime, GameSession.State.Party);
            if (changes.Count == 0) return;
            GameSession.Commit();
            battleView.ShowChanges(changes);
        }

        // ------------------------------------------------------------------
        // 탐험
        // ------------------------------------------------------------------

        private void OnStageClicked(Stage stage)
        {
            if (_isFading || battleView.IsOpen || supplyShop.IsOpen || expeditionResult.IsOpen) return;
            if (!Expedition.CanStart(GameSession.State))
            {
                ShowNotice("dungeon.need_party");
                return;
            }

            ShowNotice(null);
            supplyShop.Open(supplies => StartCoroutine(FadeThrough(() => EnterDungeon(stage, supplies))), UpdateInput);
            UpdateInput();
        }

        /// <summary>새 지도를 만들고 입구 방에서 시작한다.</summary>
        private void EnterDungeon(Stage stage, SupplyBag supplies)
        {
            ShowNotice(null);
            supplyShop.Close(); // 치트로 보스전을 시작하면 상점이 열려 있을 수 있다.
            stageSelect.SetActive(false);
            MusicPlayer.Play(MusicTrack.Stage);
            _run = new DungeonRun(DungeonMap.Create(stage, new System.Random()), supplies);
            _partyTalk = new PartyTalk(new System.Random());
            battleView.SetScenery(stage.Scenery);
            ShowCurrentRoom(isStart: true);
            battleView.ShowExpedition(_run.Light, _run.Supplies, UseTorch);
            mapView.Show(_run, OnRoomChosen, OnLeaveClicked);
        }

        /// <summary>횃불을 하나 써서 밝기를 더한다. 전투 중에도 차례와 상관없이 쓸 수 있다.</summary>
        private void UseTorch()
        {
            if (_isFading || _run == null || _run.Light.IsFull) return;
            if (_run.Supplies.Spend(SupplyKind.Torch)) _run.Light.AddTorch();
        }

        /// <summary>방에서 용병 한 명에게 식량을 먹인다. 체력은 바로 저장한다.</summary>
        private MemberChange Feed(AdventurerData member)
        {
            _run.Supplies.Spend(SupplyKind.Food);
            var change = MemberChange.Feed(member);
            GameSession.Commit();
            return change;
        }

        private void OnRoomChosen(DungeonRoom room)
        {
            if (_isFading || !_run.CanMoveTo(room)) return;
            StartCoroutine(FadeThrough(() => EnterRoom(room)));
        }

        private void EnterRoom(DungeonRoom room)
        {
            _run.MoveTo(room);
            ShowCurrentRoom();
            mapView.Refresh();
        }

        /// <summary>걷다가 적을 만났거나, 적이 없는 방의 나가는 문을 지났다.</summary>
        private void OnRoomWalked()
        {
            if (_run.Current.HasEnemies)
            {
                _run.MeetEnemies();
                BeginBattle();
            }
            else
            {
                _run.ReachDoor();
                mapView.OpenMap(); // 이제 다음 방을 고를 차례다.
                var (title, message) = DescribeRoom(_run.Current);
                battleView.SetRoomText(title, message);
            }

            mapView.Refresh();
            UpdateInput();
        }

        private void BeginBattle()
        {
            _battleRoom = _run.Current;
            MusicPlayer.Play(MusicTrack.Battle);
            battleView.Begin(PartyUnits(), EnemyCatalog.CreateGroup(_run.CurrentEnemies), OnBattleEnded,
                () => StartCoroutine(FadeThrough(LeaveBattle)));
            battleView.ShowRoomObjects(_run.Current);
        }

        /// <summary>치트로 보스전을 시작할 수 있는지. 스테이지를 고르는 화면이나 전투가 없는 방에서, 파티가 있을 때만 된다.</summary>
        public bool CanStartBoss
            => _isReady && !_isFading && !expeditionResult.IsOpen && Expedition.CanStart(GameSession.State)
               && (_run == null || _run.IsPeaceful);

        /// <summary>치트: 보스전으로 바로 들어간다. 탐험 중이 아니면 스테이지 1의 새 지도로 탐험을 시작한다.</summary>
        public void StartBoss()
        {
            if (!CanStartBoss) return;
            StartCoroutine(FadeThrough(() =>
            {
                if (_run == null) EnterDungeon(StageCatalog.First, new SupplyBag());
                _run.JumpToFinalRoom();
                BeginBattle();
                mapView.Refresh();
            }));
        }

        /// <summary>치트로 파티를 전멸시킬 수 있는지. 전투 중이거나 방에 있을 때만 된다.</summary>
        public bool CanWipeParty => battleView.CanWinNow || (_run != null && !_isFading && _run.IsPeaceful && battleView.IsShowingRoom);

        /// <summary>치트: 파티를 전멸시킨다. 전투 중이면 패배로 끝내고, 방에서는 바로 탐험에 실패한다.</summary>
        public void WipeParty()
        {
            if (!CanWipeParty) return;
            if (battleView.CanWinNow)
            {
                battleView.LoseNow();
                return;
            }

            StartCoroutine(FadeThrough(() =>
            {
                BattleAftermath.WipeParty(GameSession.State, _run.Losses);
                _run.FailNow();
                ExitDungeon("dungeon.failed");
            }));
        }

        /// <param name="start">걷기 시작하는 곳. BattleView의 RoomStart, EncounterPosition, NearDoor.</param>
        /// <param name="isStart">탐험을 막 시작했는지.</param>
        private void ShowCurrentRoom(float start = BattleView.RoomStart, bool isStart = false)
        {
            var (title, message) = DescribeRoom(_run.Current);
            battleView.ShowRoom(PartyUnits(), title, message, start, _run.Current, InspectCurio, SpringTrap, DisarmTrap, OnRoomWalked);
            battleView.Say(_partyTalk.EnterRoom(_run.Current, GameSession.State.Party.ToList(), isStart), RoomTalkDelay);
        }

        /// <summary>방에 놓인 물건을 조사하고 무슨 일이 있었는지 알린다. 체력과 스트레스는 바로 저장한다.</summary>
        private IReadOnlyList<MemberChange> InspectCurio()
        {
            var isDark = _run.Light.IsDark;
            var changes = _run.InspectCurio(GameSession.State.Party.ToList(), new System.Random());
            GameSession.Commit();

            var (title, _) = DescribeRoom(_run.Current);
            var curio = _run.Current.Curio;
            var amount = curio.Effect == CurioEffect.Frighten && isDark ? CombatRules.DarkStress(curio.Amount) : curio.Amount;
            battleView.SetRoomText(title, GameText.Get($"curio.{curio.Kind}.{curio.Effect}", ("amount", amount)));
            if (curio.Effect == CurioEffect.Gold) battleView.Say(_partyTalk.FindGold(GameSession.State.Party.ToList()), ReactionDelay);
            return changes;
        }

        /// <summary>함정을 밟고 무슨 일이 있었는지 알린다. 체력과 스트레스는 바로 저장한다.</summary>
        private IReadOnlyList<MemberChange> SpringTrap()
        {
            var party = GameSession.State.Party.ToList();
            var changes = _run.SpringTrap(party);
            GameSession.Commit();
            battleView.SetRoomText(DescribeRoom(_run.Current).title, GameText.Get($"trap.stepped.{_run.Map.Stage.Scenery}"));
            battleView.Say(_partyTalk.StepOnTrap(party), ReactionDelay);
            return changes;
        }

        private void DisarmTrap()
        {
            _run.DisarmTrap();
            battleView.SetRoomText(DescribeRoom(_run.Current).title, GameText.Get("trap.disarmed"));
        }

        private static (string title, string message) DescribeRoom(DungeonRoom room)
        {
            if (!room.IsVisited || room.HasEnemies) return (GameText.Get("dungeon.room.unknown.title"), ""); // 적이 있는지 미리 알려 주지 않는다. 도망쳤던 방도 정리된 방이 아니다.
            switch (room.Type)
            {
                case RoomType.Entrance: return (GameText.Get("dungeon.room.entrance.title"), "");
                case RoomType.Battle: return (GameText.Get("dungeon.room.cleared.title"), GameText.Get("dungeon.room.cleared.message"));
                default: return (GameText.Get("dungeon.room.empty.title"), room.Curio == null || room.Curio.IsUsed ? GameText.Get("dungeon.room.empty.message") : "");
            }
        }

        private static IEnumerable<CombatUnit> PartyUnits() => GameSession.State.Party.Select(CombatUnit.FromAdventurer);

        private void OnLeaveClicked()
        {
            if (_isFading || !_run.IsPeaceful) return;
            StartCoroutine(FadeThrough(() => ExitDungeon(null)));
        }

        /// <summary>탐험을 끝낸다. 전투를 치렀으면 탐험 1회로 쳐서 습격·회복·보상·새 지원자를 처리하고 결과를 보여 준다.</summary>
        private void ExitDungeon(string noticeKey)
        {
            battleView.Close();
            stageSelect.SetActive(true);
            MusicPlayer.Play(MusicTrack.Camp);
            RefreshStages(); // 보스를 처음 쓰러뜨렸으면 다음 스테이지가 열린다.
            if (_run.HasFought)
            {
                var report = Expedition.Complete(GameSession.State, new System.Random(), _run.Map.Stage, _run.Supplies.Gold, _run.Losses);
                GameSession.Commit();
                expeditionResult.Show(report);
            }
            else if (_run.Supplies.Gold > 0) noticeKey ??= "dungeon.found_gold_lost";
            _noticeStage = _run.Map.Stage.Number;
            _run = null;
            ShowNotice(noticeKey);
        }

        // ------------------------------------------------------------------
        // 전투가 끝난 뒤
        // ------------------------------------------------------------------

        /// <summary>체력과 사망을 보유 용병에게 옮기고 탐험에 승패를 알린다. 보스를 처음 쓰러뜨렸으면 스테이지의 유물을 얻고, 파티가 전멸했으면 이 탐험에서 장착했던 아이템을 모두 잃는다. 바로 저장한다.</summary>
        private BattleReport OnBattleEnded(Battle battle)
        {
            var state = GameSession.State;
            var report = BattleAftermath.Apply(state, battle, _run.Losses);
            _run.FinishBattle(battle.Outcome, battle.EnemiesDefeated, battle.EarnedGold);
            if (_run.State == DungeonRunState.Cleared) report.Reward = state.AddBossReward(_run.Map.Stage);
            GameSession.Commit();
            return report;
        }

        /// <summary>결과 창을 닫은 뒤. 이겼으면 싸운 자리에서 이어 걷고, 도망쳤으면 직전 방의 나가는 문 앞에 선다.</summary>
        private void LeaveBattle()
        {
            switch (_run.State)
            {
                case DungeonRunState.Cleared:
                    ExitDungeon("dungeon.stage_cleared");
                    break;
                case DungeonRunState.Failed:
                    ExitDungeon("dungeon.failed");
                    break;
                default:
                    MusicPlayer.Play(MusicTrack.Stage);
                    ShowCurrentRoom(_run.Current.HasEnemies ? BattleView.RoomStart
                        : _run.Current == _battleRoom ? BattleView.EncounterPosition : BattleView.NearDoor);
                    mapView.Refresh();
                    break;
            }
        }

        // ------------------------------------------------------------------
        // 화면 전환
        // ------------------------------------------------------------------

        /// <summary>검은 화면으로 덮은 사이에 화면을 바꾼다.</summary>
        private IEnumerator FadeThrough(System.Action change)
        {
            _isFading = true;
            UpdateInput();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            blackout.gameObject.SetActive(true);
            yield return UiTween.Fade(blackout, 1f, ScreenFadeDuration);
            change();
            yield return UiTween.Fade(blackout, 0f, ScreenFadeDuration);
            blackout.gameObject.SetActive(false);
            _isFading = false;
            UpdateInput();
        }

        /// <summary>
        /// 스테이지 화면은 탐험하지 않을 때만, 지도는 전투가 없을 때만 조작할 수 있게 한다.
        /// 화면을 덮는 것만으로는 키보드·게임패드 입력이 막히지 않으므로 뒤의 버튼을 끈다.
        /// </summary>
        private void UpdateInput()
        {
            var onStages = IsSelectingStage;
            for (var i = 0; i < stageButtons.Length; i++) stageButtons[i].interactable = onStages && IsOpen(i);
            campButton.interactable = onStages;
            if (!onStages) HoverStage(0);
            mapView.SetInput(!_isFading && _run != null && _run.IsPeaceful); // 방은 문을 지난 뒤에만 눌린다 (DungeonRun.CanMoveTo).
            battleView.CanWalk = !_isFading;
        }
    }
}
