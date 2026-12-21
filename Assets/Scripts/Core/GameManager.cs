using NotMyCompanion.Adventurers;
using NotMyCompanion.Recruitment;
using UnityEngine;

namespace NotMyCompanion.Core
{
    /// <summary>
    /// 모집 씬의 진행을 게임 상태(GameSession)와 잇는다: 저장된 순번부터 모집을 시작하고,
    /// 결정이 내려질 때마다 저장한다.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private AdventurerManager adventurerManager;
        [SerializeField] private RecruitmentManager recruitmentManager;

        private void OnEnable()
        {
            if (recruitmentManager != null)
                recruitmentManager.Decided += OnDecided;
        }

        private void OnDisable()
        {
            if (recruitmentManager != null)
                recruitmentManager.Decided -= OnDecided;
        }

        private void Start()
        {
            if (adventurerManager == null || recruitmentManager == null)
            {
                Debug.LogError("GameManager: 매니저 참조가 연결되지 않았습니다.", this);
                return;
            }

            recruitmentManager.Begin(GameSession.State.nextApplicantIndex);
        }

        /// <summary>저장을 지우고 새 게임으로 모집을 처음부터 다시 시작한다.</summary>
        public void RestartFromBeginning()
        {
            GameSession.StartNewGame();
            recruitmentManager.Begin(0);
        }

        private void OnDecided(RecruitmentResult result)
        {
            GameSession.State.nextApplicantIndex = recruitmentManager.NextApplicantIndex;
            GameSession.Commit();
        }
    }
}
