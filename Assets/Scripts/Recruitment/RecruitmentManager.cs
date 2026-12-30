using System;
using NotMyCompanion.Adventurers;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using UnityEngine;

namespace NotMyCompanion.Recruitment
{
    /// <summary>
    /// 모집 진행을 관리한다: 지원자 등장 → 조사 → 고용/거절 → 다음 지원자.
    /// 지원자는 저장된 대기 지원자 목록의 맨 앞부터 나오고, 결정이 나면 목록에서 빠진다.
    /// 대기 지원자가 없으면 모집이 끝난다 (탐험을 다녀오면 새 지원자가 온다).
    /// </summary>
    public class RecruitmentManager : MonoBehaviour
    {
        [SerializeField] private AdventurerManager adventurerManager;

        private bool _awaitingNext;

        /// <summary>남은 대기 지원자 수 (지금 심사 중인 지원자 포함).</summary>
        public int WaitingCount => GameSession.State.waitingApplicants.Count;

        public InspectionSession CurrentSession { get; private set; }

        public bool IsFinished => GameSession.State.CurrentApplicant == null;

        public event Action<InspectionSession> ApplicantPresented;
        public event Action<RecruitmentResult> Decided;
        public event Action Finished;

        /// <summary>심사하는 도중에 대기 지원자가 늘었다.</summary>
        public event Action WaitingCountChanged;

        public void Begin()
        {
            if (adventurerManager == null)
            {
                Debug.LogError("RecruitmentManager: AdventurerManager가 연결되지 않았습니다.", this);
                return;
            }

            ValidateApplicants();
            _awaitingNext = false;
            PresentNext();
        }

        public void Inspect(InspectionTarget target)
        {
            if (CurrentSession == null || _awaitingNext) return;
            CurrentSession.Inspect(target);
        }

        public void Hire() => Hire(null);

        /// <summary>
        /// 고용한다. 보유 용병이 가득 찼으면 replaced를 내보내고 그 자리에 고용한다 (replaced가 없으면 고용하지 않는다).
        /// </summary>
        public void Hire(AdventurerData replaced)
        {
            if (!CanDecide()) return;

            var state = GameSession.State;
            if (state.IsRosterFull)
            {
                if (replaced == null || !state.adventurers.Contains(replaced)) return;
                state.RemoveAdventurer(replaced);
            }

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

        /// <summary>모집 화면에 있는 동안 대기 지원자가 늘었을 때 부른다. 모집이 끝나 있었으면 새 지원자부터 다시 시작한다.</summary>
        public void OnApplicantsAdded()
        {
            if (CurrentSession == null) PresentNext();
            else WaitingCountChanged?.Invoke();
        }

        private bool CanDecide() => CurrentSession != null && !_awaitingNext;

        private void Conclude(RecruitmentResult result)
        {
            _awaitingNext = true;
            GameSession.State.RemoveApplicant(result.applicant);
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

            var state = GameSession.State;
            // 지인으로 댈 용병이 없으면 진짜 용병이 증명할 방법이 없으므로, 서류가 다르지 않게 한다 (기획서 3.3).
            if (state.adventurers.Count == 0) ApplicantFactory.AlignHumanPapers(state.CurrentApplicant);

            CurrentSession = new InspectionSession(state.CurrentApplicant, state.adventurers);
            // 생김새는 지원자 본인을 보는 것이므로 등장과 동시에 공개한다 (기획서 3.2).
            CurrentSession.Inspect(InspectionTarget.Appearance);
            ApplicantPresented?.Invoke(CurrentSession);
        }

        private void ValidateApplicants()
        {
            foreach (var applicant in GameSession.State.waitingApplicants)
            {
                if (!JudgmentRule.IsConsistent(applicant, out var report))
                {
                    Debug.LogError(
                        $"지원자 '{applicant.id}'의 실제 정체({applicant.trueIdentity})가 판별 규칙의 결론({report.Verdict})과 다릅니다.",
                        this);
                }
            }
        }
    }
}
