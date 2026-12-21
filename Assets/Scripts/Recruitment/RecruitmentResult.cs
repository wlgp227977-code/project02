using NotMyCompanion.Data;

namespace NotMyCompanion.Recruitment
{
    /// <summary>
    /// 고용·거절 결과 (기획서 3.4).
    /// 결과는 플레이어의 판단이 아니라 지원자의 실제 정체로 정해진다.
    /// </summary>
    public readonly struct RecruitmentResult
    {
        public readonly RecruitmentOutcome outcome;
        public readonly ApplicantDefinition applicant;

        /// <summary>고용한 경우 새로 등록된 용병. 그 외에는 null.</summary>
        public readonly AdventurerData hiredAdventurer;

        private RecruitmentResult(RecruitmentOutcome outcome, ApplicantDefinition applicant, AdventurerData hiredAdventurer)
        {
            this.outcome = outcome;
            this.applicant = applicant;
            this.hiredAdventurer = hiredAdventurer;
        }

        /// <summary>
        /// 고용: 정체와 관계없이 용병 목록에 들어간다. 도플갱어는 잠입 상태로 기록되며 정체는 공개하지 않는다.
        /// </summary>
        public static RecruitmentResult Hire(ApplicantDefinition applicant)
        {
            return new RecruitmentResult(RecruitmentOutcome.Hired, applicant, AdventurerData.FromApplicant(applicant));
        }

        /// <summary>
        /// 거절: 진짜 용병은 돌아간다(페널티 없음). 도플갱어는 날뛰고, 캠프가 처리한다.
        /// </summary>
        public static RecruitmentResult Reject(ApplicantDefinition applicant)
        {
            var outcome = applicant.trueIdentity == TrueIdentity.Doppelganger
                ? RecruitmentOutcome.DoppelgangerExecuted
                : RecruitmentOutcome.RejectedLeft;
            return new RecruitmentResult(outcome, applicant, null);
        }
    }
}
