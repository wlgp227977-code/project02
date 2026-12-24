using System;
using System.Collections.Generic;
using NotMyCompanion.Data;

namespace NotMyCompanion.Recruitment
{
    /// <summary>판별 근거가 된 불일치 하나.</summary>
    public readonly struct Mismatch
    {
        public readonly bool isAppearance;
        public readonly string description;

        public Mismatch(bool isAppearance, string description)
        {
            this.isAppearance = isAppearance;
            this.description = description;
        }
    }

    /// <summary>판별 결과와 그 근거.</summary>
    public sealed class JudgmentReport
    {
        public readonly List<Mismatch> appearanceMismatches = new List<Mismatch>();
        public readonly List<Mismatch> documentMismatches = new List<Mismatch>();

        /// <summary>
        /// 기획서 3.3 판별 규칙.
        /// ① 생김새가 다르거나 눈·코·입이 뒤섞여 있으면 서류와 관계없이 도플갱어.
        /// ② 서류끼리 이름이 다르면 도플갱어.
        /// ③ 직업·소속·출신지가 다르면, 대답이 서로 다른 기록을 모두 설명하지 못할 때 도플갱어.
        /// 해당하는 것이 없으면 진짜 용병. documentMismatches에는 ②와 설명되지 않는 ③만 들어간다.
        /// </summary>
        public TrueIdentity Verdict =>
            appearanceMismatches.Count > 0 || documentMismatches.Count > 0
                ? TrueIdentity.Doppelganger
                : TrueIdentity.Human;
    }

    /// <summary>지원자 자료를 대조해 판별 규칙을 적용한다.</summary>
    public static class JudgmentRule
    {
        private static readonly AppearanceField[] AppearanceFields =
            (AppearanceField[])Enum.GetValues(typeof(AppearanceField));

        private static readonly DocumentField[] DocumentFields =
            (DocumentField[])Enum.GetValues(typeof(DocumentField));

        public static JudgmentReport Evaluate(ApplicantDefinition applicant)
        {
            if (applicant == null) throw new ArgumentNullException(nameof(applicant));

            var report = new JudgmentReport();

            // ① 생김새: 사람의 얼굴인지, 본인 vs 신분증, 본인 vs 명부
            if (applicant.visibleAppearance.HasJumbledFace)
                report.appearanceMismatches.Add(new Mismatch(true, "Eyes, nose and mouth are out of place"));
            CompareAppearance(applicant.visibleAppearance, applicant.idCard.appearance, "the ID card", report);
            if (applicant.hasRosterRecord)
                CompareAppearance(applicant.visibleAppearance, applicant.rosterRecord.appearance, "the roster", report);

            // ②③ 서류: 제출 서류 vs 신분증, 제출 서류 vs 명부
            CompareDocuments(applicant, applicant.idCard.identity, "the ID card", report);
            if (applicant.hasRosterRecord)
                CompareDocuments(applicant, applicant.rosterRecord.identity, "the roster", report);
            else
                report.documentMismatches.Add(new Mismatch(false, "No roster record for the submitted name"));

            return report;
        }

        /// <summary>
        /// 데이터 검증: 지정된 실제 정체가 판별 규칙의 결론과 같은지 확인한다.
        /// 다르면 플레이어가 규칙대로 판단해도 틀리게 되므로 데이터 오류다.
        /// </summary>
        public static bool IsConsistent(ApplicantDefinition applicant, out JudgmentReport report)
        {
            report = Evaluate(applicant);
            return report.Verdict == applicant.trueIdentity;
        }

        private static void CompareAppearance(AppearanceInfo seen, AppearanceInfo recorded, string source, JudgmentReport report)
        {
            foreach (var field in AppearanceFields)
            {
                if (!seen.Matches(recorded, field))
                {
                    report.appearanceMismatches.Add(new Mismatch(true,
                        $"Appearance '{AppearanceInfo.Label(field)}' differs from {source}"));
                }
            }
        }

        private static void CompareDocuments(ApplicantDefinition applicant, IdentityInfo recorded, string source, JudgmentReport report)
        {
            foreach (var field in DocumentFields)
            {
                if (SameText(applicant.submittedDocuments.Get(field), recorded.Get(field))) continue;
                if (field != DocumentField.Name && Testimony.Of(applicant, field).Explains(applicant)) continue;

                report.documentMismatches.Add(new Mismatch(false,
                    $"Application '{IdentityInfo.Label(field)}' differs from {source}"));
            }
        }

        private static bool SameText(string a, string b)
        {
            return string.Equals((a ?? string.Empty).Trim(), (b ?? string.Empty).Trim(), StringComparison.Ordinal);
        }
    }
}
