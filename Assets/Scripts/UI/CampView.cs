using System.Linq;
using NotMyCompanion.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 캠프 메인 화면. 게임을 시작하면 처음 보이는 곳이며, 여기서 모집 장소로 간다.
    /// 용병 목록·상세(#6), 파티 편성(#8), 탐험(#10)은 다음 단계에서 이 화면에 붙인다.
    /// </summary>
    public class CampView : MonoBehaviour
    {
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private Button recruitButton;

        private void Awake()
        {
            recruitButton.onClick.AddListener(SceneFlow.GoToRecruitment);
        }

        private void OnEnable()
        {
            GameSession.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            GameSession.Changed -= Refresh;
        }

        private void Refresh()
        {
            var state = GameSession.State;
            goldText.text = $"골드 {state.gold:N0}";

            var party = state.Party.Count();
            summaryText.text = $"보유 용병 {state.adventurers.Count}명\n<size=80%>파티 {party}/{GameRules.PartySize} · 캠프 {state.adventurers.Count - party}</size>";
        }
    }
}
