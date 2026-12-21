using System;
using NotMyCompanion.Adventurers;
using NotMyCompanion.Data;
using UnityEngine;

namespace NotMyCompanion.Recruitment
{
    /// <summary>
    /// 모집 진행을 관리한다: 지원자 등장 → 조사 → 고용/거절 → 다음 지원자.
    /// 준비된 지원자를 모두 심사하면 모집이 끝난다.
    /// </summary>
    public class RecruitmentManager : MonoBehaviour
    {
        [SerializeField] private ApplicantPool applicantPool;
        [SerializeField] private AdventurerManager adventurerManager;

        private bool _awaitingNext;

        /// <summary>다음에 심사할 지원자 순번 (저장 대상).</summary>
        public int NextApplicantIndex { get; private set; }

        public int TotalApplicants => applicantPool != null ? applicantPool.applicants.Count : 0;

        public InspectionSession CurrentSession { get; private set; }

        public bool IsFinished => NextApplicantIndex >= TotalApplicants;

        public event Action<InspectionSession> ApplicantPresented;
        public event Action<RecruitmentResult> Decided;
        public event Action Finished;

        public void Begin(int startIndex)
        {
            if (applicantPool == null || adventurerManager == null)
            {
                Debug.LogError("RecruitmentManager: ApplicantPool 또는 AdventurerManager가 연결되지 않았습니다.", this);
                return;
            }

            ValidatePool();
            _awaitingNext = false;
            NextApplicantIndex = Mathf.Clamp(startIndex, 0, TotalApplicants);
            PresentNext();
        }

        public void Inspect(InspectionTarget target)
        {
            if (CurrentSession == null || _awaitingNext) return;
            CurrentSession.Inspect(target);
        }

        public void Hire()
        {
            if (!CanDecide()) return;
            var result = RecruitmentResult.Hire(CurrentSession.Applicant);
            adventurerManager.Add(result.hiredAdventurer);
            Conclude(result);
        }

        public void Reject()
        {
            if (!CanDecide()) return;
            Conclude(RecruitmentResult.Reject(CurrentSession.Applicant));
        }

        /// <summary>결과 확인 후 다음 지원자로 넘어간다.</summary>
        public void Advance()
        {
            if (!_awaitingNext) return;
            _awaitingNext = false;
            PresentNext();
        }

        private bool CanDecide() => CurrentSession != null && !_awaitingNext;

        private void Conclude(RecruitmentResult result)
        {
            _awaitingNext = true;
            NextApplicantIndex++;
            Decided?.Invoke(result);
        }

        private void PresentNext()
        {
            if (IsFinished)
            {
                CurrentSession = null;
                Finished?.Invoke();
                return;
            }

            CurrentSession = new InspectionSession(applicantPool.applicants[NextApplicantIndex]);
            // 생김새는 지원자 본인을 보는 것이므로 등장과 동시에 공개한다 (기획서 3.2).
            CurrentSession.Inspect(InspectionTarget.Appearance);
            ApplicantPresented?.Invoke(CurrentSession);
        }

        private void ValidatePool()
        {
            foreach (var applicant in applicantPool.applicants)
            {
                if (!JudgmentRule.IsConsistent(applicant, out var report))
                {
                    Debug.LogError(
                        $"지원자 '{applicant.id}'의 실제 정체({applicant.trueIdentity})가 판별 규칙의 결론({report.Verdict})과 다릅니다.",
                        applicantPool);
                }
            }
        }
    }
}
