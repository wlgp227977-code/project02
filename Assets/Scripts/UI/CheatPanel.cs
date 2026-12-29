using System;
using System.Collections;
using NotMyCompanion.Core;
using NotMyCompanion.Recruitment;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 치트 창: 골드 지급, 무작위 장착 아이템 지급, 탐험 1회, 지원자 추가, 도플갱어 지원자 추가, 뒤죽박죽 얼굴 도플갱어 추가, 보스전 시작, 보스 체력 절반, 전투 승리, 파티 전멸, 누른 아군의 스트레스 올리기·각성·붕괴, 고른 아군이나 적 죽이기.
    /// Esc 창의 톱니바퀴 버튼으로 켜고 끈다. Esc 창을 닫아도 남아 있어 게임을 하면서 쓸 수 있다.
    /// 지금 쓸 수 없는 버튼은 흐려진다.
    /// 마우스로 끌어 화면 안의 원하는 곳에 둘 수 있고, 게임을 끌 때까지 그 자리에 남는다.
    /// </summary>
    public class CheatPanel : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        private const int GoldAmount = 10000;

        [SerializeField] private PauseMenu pauseMenu;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button goldButton;
        [SerializeField] private Button itemButton;
        [SerializeField] private Button expeditionButton;
        [SerializeField] private Button applicantsButton;
        [SerializeField] private Button doppelgangerButton;
        [SerializeField] private Button jumbledFaceButton;
        [SerializeField] private Button bossButton;
        [SerializeField] private Button halveBossButton;
        [SerializeField] private Button winButton;
        [SerializeField] private Button wipeButton;
        [SerializeField] private Button stressButton;
        [SerializeField] private TMP_Text stressLabel;
        [SerializeField] private Button awakenButton;
        [SerializeField] private TMP_Text awakenLabel;
        [SerializeField] private Button collapseButton;
        [SerializeField] private TMP_Text collapseLabel;
        [SerializeField] private Button killAllyButton;
        [SerializeField] private TMP_Text killAllyLabel;
        [SerializeField] private Button killEnemyButton;
        [SerializeField] private TMP_Text killEnemyLabel;

        // 지금 씬의 화면. 씬에 없으면 null이다.
        private DungeonView _dungeon;
        private BattleView _battle;
        private ExpeditionResultView _expeditionResult;
        private RecruitmentManager _recruitment;

        private bool _isTravelling;
        private Canvas _canvas;
        private Vector2 _dragStart;

        private void Awake()
        {
            _canvas = GetComponentInParent<Canvas>();
            closeButton.onClick.AddListener(() => gameObject.SetActive(false));
            AddCheat(goldButton, GiveGold);
            AddCheat(itemButton, GiveItem);
            AddCheat(expeditionButton, RunExpedition);
            AddCheat(applicantsButton, AddApplicants);
            AddCheat(doppelgangerButton, () => AddDoppelganger(false));
            AddCheat(jumbledFaceButton, () => AddDoppelganger(true));
            AddCheat(bossButton, StartBoss);
            AddCheat(halveBossButton, HalveBossHealth);
            AddCheat(winButton, WinBattle);
            AddCheat(wipeButton, WipeParty);
            AddCheat(stressButton, () => PickStress(StressCheat.Add));
            AddCheat(awakenButton, () => PickStress(StressCheat.Awaken));
            AddCheat(collapseButton, () => PickStress(StressCheat.Collapse));
            AddCheat(killAllyButton, () => KillUnit(true));
            AddCheat(killEnemyButton, () => KillUnit(false));
        }

        private void AddCheat(Button button, Action cheat) => button.onClick.AddListener(() =>
        {
            cheat();
            pauseMenu.RestoreSelection();
        });

        private void OnEnable()
        {
            _isTravelling = false;
            SceneManager.sceneLoaded += OnSceneLoaded;
            FindViews();
            Refresh();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (_battle != null) _battle.CancelPick(); // 버튼이 없으면 고르기를 끝낼 수 없다.
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => FindViews();

        private void FindViews()
        {
            _dungeon = FindAnyObjectByType<DungeonView>(FindObjectsInactive.Include);
            _battle = FindAnyObjectByType<BattleView>(FindObjectsInactive.Include);
            _expeditionResult = FindAnyObjectByType<ExpeditionResultView>(FindObjectsInactive.Include);
            _recruitment = FindAnyObjectByType<RecruitmentManager>(FindObjectsInactive.Include);
        }

        private void Update()
        {
            Refresh();
            MoveTo(((RectTransform)transform).anchoredPosition); // 해상도가 바뀌어도 화면 밖으로 나가지 않게 한다.
        }

        public void OnBeginDrag(PointerEventData eventData) => _dragStart = ((RectTransform)transform).anchoredPosition;

        public void OnDrag(PointerEventData eventData)
            => MoveTo(_dragStart + (eventData.position - eventData.pressPosition) / _canvas.scaleFactor);

        /// <summary>화면의 왼쪽 아래에서 잰 위치로 옮긴다. 창 전체가 화면 안에 남는다.</summary>
        private void MoveTo(Vector2 position)
        {
            var rect = (RectTransform)transform;
            var room = Vector2.Max(((RectTransform)_canvas.transform).rect.size - rect.rect.size, Vector2.zero);
            position = Vector2.Max(Vector2.Min(position, room), Vector2.zero);
            if (rect.anchoredPosition != position) rect.anchoredPosition = position;
        }

        private void Refresh()
        {
            itemButton.interactable = !GameSession.State.IsEquipmentFull;
            expeditionButton.interactable = CanRunExpedition;
            applicantsButton.interactable = doppelgangerButton.interactable = jumbledFaceButton.interactable
                = GameSession.State.waitingApplicants.Count < GameRules.MaxWaitingApplicants;
            bossButton.interactable = CanStartBoss;
            halveBossButton.interactable = _battle != null && _battle.CanHalveBossHealth;
            winButton.interactable = _battle != null && _battle.CanWinNow;
            wipeButton.interactable = _dungeon != null && _dungeon.CanWipeParty;
            RefreshStress(stressButton, stressLabel, StressCheat.Add, "cheat.stress");
            RefreshStress(awakenButton, awakenLabel, StressCheat.Awaken, "cheat.awaken");
            RefreshStress(collapseButton, collapseLabel, StressCheat.Collapse, "cheat.collapse");
            RefreshKill(killAllyButton, killAllyLabel, true);
            RefreshKill(killEnemyButton, killEnemyLabel, false);
        }

        /// <summary>죽이기 버튼의 글자로 다음에 할 일을 알려 준다: 고르기 시작, 고르는 중, 고른 대상 죽이기.</summary>
        private void RefreshKill(Button button, TMP_Text label, bool ally)
        {
            var canKill = _battle != null && _battle.CanKill(ally);
            button.interactable = canKill;
            var key = ally ? "cheat.kill_ally" : "cheat.kill_enemy";
            if (canKill && _battle.IsPickingKill(ally)) key = _battle.HasKillPick ? "cheat.kill_confirm" : "cheat.kill_pick";
            label.text = GameText.Get(key);
        }

        /// <summary>던전을 탐험하는 중이거나 결과 화면이 떠 있을 때는 탐험을 새로 다녀올 수 없다.</summary>
        private bool CanRunExpedition
            => !_isTravelling
               && (_dungeon == null || _dungeon.IsSelectingStage)
               && (_expeditionResult == null || !_expeditionResult.IsOpen);

        /// <summary>던전 화면이 아니면 던전으로 옮겨 갈 수 있는지 본다. 파티에 1명 이상 있어야 한다.</summary>
        private bool CanStartBoss
            => _dungeon != null
                ? _dungeon.CanStartBoss
                : !_isTravelling && Expedition.CanStart(GameSession.State) && (_expeditionResult == null || !_expeditionResult.IsOpen);

        private static void GiveGold()
        {
            GameSession.State.AddGold(GoldAmount);
            GameSession.Commit();
        }

        /// <summary>아이템과 등급을 무작위로 골라 캠프 인벤토리에 넣는다.</summary>
        private static void GiveItem()
        {
            if (GameSession.State.IsEquipmentFull) return;
            GameSession.State.equipment.Add(EquipmentCatalog.RollAny(new System.Random()));
            GameSession.Commit();
        }

        /// <summary>전투 없이 탐험 1회를 마친 것으로 친다. 결과 화면이 없는 모집 화면에서는 캠프로 돌아가서 보여 준다.</summary>
        private void RunExpedition()
        {
            if (!CanRunExpedition) return;
            pauseMenu.Resume();

            var report = Expedition.Complete(GameSession.State, new System.Random(), StageCatalog.First);
            GameSession.Commit();
            if (_expeditionResult != null) _expeditionResult.Show(report);
            else StartCoroutine(ShowAtCamp(report));
        }

        private IEnumerator ShowAtCamp(ExpeditionReport report)
        {
            _isTravelling = true;
            SceneFlow.GoToCamp();
            while (_expeditionResult == null) yield return null; // 씬이 바뀌면 OnSceneLoaded가 찾아 넣는다.
            _expeditionResult.Show(report);
            _isTravelling = false;
        }

        /// <summary>보스전으로 바로 들어간다. 던전 화면이 아니면 던전으로 옮긴 뒤 시작한다.</summary>
        private void StartBoss()
        {
            if (!CanStartBoss) return;
            pauseMenu.Resume();
            if (_dungeon != null) _dungeon.StartBoss();
            else StartCoroutine(StartBossAtDungeon());
        }

        private IEnumerator StartBossAtDungeon()
        {
            _isTravelling = true;
            SceneFlow.GoToDungeon();
            while (_dungeon == null || !_dungeon.CanStartBoss) yield return null; // 씬이 바뀌고 화면이 밝아질 때까지 기다린다.
            _dungeon.StartBoss();
            _isTravelling = false;
        }

        private void AddApplicants()
        {
            if (GameSession.State.AddNewApplicants(new System.Random()) == 0) return;
            GameSession.Commit();
            if (_recruitment != null) _recruitment.OnApplicantsAdded();
        }

        private void AddDoppelganger(bool jumbledFace)
        {
            if (!GameSession.State.AddDoppelgangerApplicant(new System.Random(), jumbledFace)) return;
            GameSession.Commit();
            if (_recruitment != null) _recruitment.OnApplicantsAdded();
        }

        private void HalveBossHealth()
        {
            if (_battle == null || !_battle.CanHalveBossHealth) return;
            pauseMenu.Resume();
            _battle.HalveBossHealth();
        }

        private void WinBattle()
        {
            if (_battle == null || !_battle.CanWinNow) return;
            pauseMenu.Resume();
            _battle.WinNow();
        }

        private void WipeParty()
        {
            if (_dungeon == null || !_dungeon.CanWipeParty) return;
            pauseMenu.Resume();
            _dungeon.WipeParty();
        }

        /// <summary>켜져 있는 스트레스 치트의 버튼은 용병을 누르라고 알려 준다.</summary>
        private void RefreshStress(Button button, TMP_Text label, StressCheat cheat, string key)
        {
            button.interactable = _battle != null && _battle.CanAddStress;
            label.text = GameText.Get(button.interactable && _battle.IsPickingStress(cheat) ? "cheat.stress_pick" : key);
        }

        /// <summary>누르면 전투 화면에서 아군을 누를 때마다 치트가 걸리고, 다시 누르면 끝난다.</summary>
        private void PickStress(StressCheat cheat)
        {
            if (_battle == null || !_battle.CanAddStress) return;
            pauseMenu.Resume(); // Esc 창이 전투 화면을 가려 대상을 누를 수 없다.
            _battle.ToggleStress(cheat);
        }

        /// <summary>처음 누르면 전투 화면에서 대상을 고르게 하고, 고른 뒤 다시 누르면 죽인다.</summary>
        private void KillUnit(bool ally)
        {
            if (_battle == null || !_battle.CanKill(ally)) return;
            pauseMenu.Resume(); // Esc 창이 전투 화면을 가려 대상을 누를 수 없다.
            _battle.ToggleKill(ally);
        }
    }
}
