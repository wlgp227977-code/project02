using System;
using System.Collections;
using NotMyCompanion.Core;
using NotMyCompanion.Recruitment;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 치트 창: 골드 지급, 탐험 1회, 지원자 추가, 도플갱어 지원자 추가, 뒤죽박죽 얼굴 도플갱어 추가, 전투 승리.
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
        [SerializeField] private Button expeditionButton;
        [SerializeField] private Button applicantsButton;
        [SerializeField] private Button doppelgangerButton;
        [SerializeField] private Button jumbledFaceButton;
        [SerializeField] private Button winButton;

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
            AddCheat(expeditionButton, RunExpedition);
            AddCheat(applicantsButton, AddApplicants);
            AddCheat(doppelgangerButton, () => AddDoppelganger(false));
            AddCheat(jumbledFaceButton, () => AddDoppelganger(true));
            AddCheat(winButton, WinBattle);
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

        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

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
            expeditionButton.interactable = CanRunExpedition;
            applicantsButton.interactable = doppelgangerButton.interactable = jumbledFaceButton.interactable
                = GameSession.State.waitingApplicants.Count < GameRules.MaxWaitingApplicants;
            winButton.interactable = _battle != null && _battle.CanWinNow;
        }

        /// <summary>던전을 탐험하는 중이거나 결과 화면이 떠 있을 때는 탐험을 새로 다녀올 수 없다.</summary>
        private bool CanRunExpedition
            => !_isTravelling
               && (_dungeon == null || _dungeon.IsSelectingStage)
               && (_expeditionResult == null || !_expeditionResult.IsOpen);

        private static void GiveGold()
        {
            GameSession.State.AddGold(GoldAmount);
            GameSession.Commit();
        }

        /// <summary>전투 없이 탐험 1회를 마친 것으로 친다. 결과 화면이 없는 모집 화면에서는 캠프로 돌아가서 보여 준다.</summary>
        private void RunExpedition()
        {
            if (!CanRunExpedition) return;
            pauseMenu.Resume();

            var report = Expedition.Complete(GameSession.State, new System.Random());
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

        private void WinBattle()
        {
            if (_battle == null || !_battle.CanWinNow) return;
            pauseMenu.Resume();
            _battle.WinNow();
        }
    }
}
