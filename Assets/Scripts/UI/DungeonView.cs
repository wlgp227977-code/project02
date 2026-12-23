using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Combat;
using NotMyCompanion.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 던전 화면: 암흑 속에 스테이지가 원으로 놓여 있고, 1번 스테이지에만 불이 들어와 있다.
    /// 캠프의 입구 연출(DungeonEntrance)이 검은 화면으로 끝나므로 검은 화면에서 서서히 밝아진다.
    /// 1번 스테이지를 누르면 전투가 시작된다. 방 지도가 생기기 전까지는 작은 무리와 한 번 싸운다.
    /// </summary>
    public class DungeonView : MonoBehaviour
    {
        private const float FadeInDuration = 0.8f;
        private const float BattleFadeDuration = 0.35f;

        [Tooltip("스테이지를 나타내는 원. 1번 스테이지부터 순서대로")]
        [SerializeField] private Image[] stageCircles = new Image[0];
        [Tooltip("불이 켜진 스테이지 둘레로 번지는 빛")]
        [SerializeField] private Image[] stageLights = new Image[0];
        [SerializeField] private Button firstStageButton;
        [SerializeField] private Button campButton;
        [SerializeField] private TMP_Text noticeText;
        [SerializeField] private BattleView battleView;
        [SerializeField] private CanvasGroup blackout;

        private bool _isFading;

        private void Awake()
        {
            // 임시 도형은 씬에 저장되지 않아 실행할 때 넣는다.
            foreach (var circle in stageCircles) circle.sprite = PlaceholderSprites.Circle;
            foreach (var glow in stageLights) glow.sprite = PlaceholderSprites.Glow;
            campButton.onClick.AddListener(SceneFlow.GoToCamp);
            firstStageButton.onClick.AddListener(OnFirstStageClicked);
            noticeText.text = "";
            blackout.alpha = 1f;
        }

        private IEnumerator Start()
        {
            yield return UiTween.Fade(blackout, 0f, FadeInDuration);
            blackout.gameObject.SetActive(false);
        }

        private void OnFirstStageClicked()
        {
            if (_isFading || battleView.gameObject.activeSelf) return;
            var party = GameSession.State.Party.Select(CombatUnit.FromAdventurer).ToList();
            if (party.Count == 0)
            {
                noticeText.text = "You need a party to enter. Form one at the camp first.";
                return;
            }

            noticeText.text = "";
            StartCoroutine(FadeThrough(() =>
                battleView.Begin(party, EnemyCatalog.CreateGroup(EnemyCatalog.SmallGroup), OnBattleEnded, OnBattleClosed)));
        }

        /// <summary>체력과 사망을 보유 용병에게 옮기고 저장한다.</summary>
        private static IReadOnlyList<BattleMemberResult> OnBattleEnded(Battle battle)
        {
            var results = BattleAftermath.Apply(GameSession.State, battle);
            GameSession.Commit();
            return results;
        }

        private void OnBattleClosed() => StartCoroutine(FadeThrough(battleView.Close));

        /// <summary>스테이지 화면의 버튼을 켜거나 끈다. 전환하는 동안과 전투 중에는 꺼 둔다.</summary>
        private void SetStageInput(bool enabled)
        {
            firstStageButton.interactable = enabled;
            campButton.interactable = enabled;
        }

        /// <summary>검은 화면으로 덮은 사이에 화면을 바꾼다.</summary>
        private IEnumerator FadeThrough(System.Action change)
        {
            _isFading = true;
            // 화면을 덮는 것만으로는 키보드·게임패드 입력이 막히지 않으므로 뒤의 버튼을 끄고 선택도 푼다.
            SetStageInput(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            blackout.gameObject.SetActive(true);
            yield return UiTween.Fade(blackout, 1f, BattleFadeDuration);
            change();
            yield return UiTween.Fade(blackout, 0f, BattleFadeDuration);
            blackout.gameObject.SetActive(false);
            _isFading = false;
            SetStageInput(!battleView.gameObject.activeSelf);
        }
    }
}
