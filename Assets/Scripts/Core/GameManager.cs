using System.Collections.Generic;
using NotMyCompanion.Adventurers;
using NotMyCompanion.Recruitment;
using UnityEngine;

namespace NotMyCompanion.Core
{
    /// <summary>
    /// 게임 진행을 시작하고, 결정이 내려질 때마다 저장한다.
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

            var startIndex = 0;
            if (SaveLoadManager.TryLoad(out var data))
            {
                adventurerManager.ReplaceAll(data.adventurers);
                startIndex = data.nextApplicantIndex;
            }

            recruitmentManager.Begin(startIndex);
        }

        /// <summary>저장을 지우고 모집을 처음부터 다시 시작한다.</summary>
        public void RestartFromBeginning()
        {
            SaveLoadManager.Delete();
            adventurerManager.ReplaceAll(null);
            recruitmentManager.Begin(0);
        }

        private void OnDecided(RecruitmentResult result)
        {
            SaveLoadManager.Save(new SaveData
            {
                nextApplicantIndex = recruitmentManager.NextApplicantIndex,
                adventurers = new List<Data.AdventurerData>(adventurerManager.Adventurers),
            });
        }
    }
}
