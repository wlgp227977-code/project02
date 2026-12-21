using System;
using System.Collections.Generic;
using NotMyCompanion.Data;

namespace NotMyCompanion.Recruitment
{
    /// <summary>
    /// 지원자 한 명에 대한 조사 상태. 플레이어가 확인한 자료만 공개한다 (기획서 3.2).
    /// </summary>
    public sealed class InspectionSession
    {
        private readonly HashSet<InspectionTarget> _inspected = new HashSet<InspectionTarget>();

        public ApplicantDefinition Applicant { get; }

        public event Action<InspectionTarget> Inspected;

        public InspectionSession(ApplicantDefinition applicant)
        {
            Applicant = applicant ?? throw new ArgumentNullException(nameof(applicant));
        }

        public bool IsInspected(InspectionTarget target) => _inspected.Contains(target);

        public void Inspect(InspectionTarget target)
        {
            if (_inspected.Add(target))
                Inspected?.Invoke(target);
        }

        /// <summary>
        /// 확인한 자료의 내용을 표시용 텍스트로 돌려준다. 확인하지 않은 자료는 null.
        /// 실제 정보(Actual Data)는 어떤 경우에도 포함하지 않는다.
        /// </summary>
        public string GetRevealedText(InspectionTarget target)
        {
            if (!IsInspected(target)) return null;

            switch (target)
            {
                case InspectionTarget.Appearance:
                    return FormatAppearance(Applicant.visibleAppearance);
                case InspectionTarget.IdCard:
                    return FormatRecord(Applicant.idCard);
                case InspectionTarget.Documents:
                    return FormatIdentity(Applicant.submittedDocuments);
                case InspectionTarget.Roster:
                    return Applicant.hasRosterRecord
                        ? FormatRecord(Applicant.rosterRecord)
                        : $"No record under the name '{Applicant.submittedDocuments.name}'.";
                default:
                    throw new ArgumentOutOfRangeException(nameof(target), target, null);
            }
        }

        /// <summary>신원(왼쪽 열)과 생김새(오른쪽 열)를 나란히 표시한다. TMP의 &lt;pos&gt; 태그를 쓴다.</summary>
        public static string FormatRecord(RecordEntry record)
        {
            var identity = FormatIdentity(record.identity).Split('\n');
            var appearance = FormatAppearance(record.appearance).Split('\n');
            var lines = new string[Math.Max(identity.Length, appearance.Length)];
            for (var i = 0; i < lines.Length; i++)
            {
                var left = i < identity.Length ? identity[i] : string.Empty;
                var right = i < appearance.Length ? appearance[i] : string.Empty;
                lines[i] = $"{left}<pos=50%>{right}";
            }

            return string.Join("\n", lines);
        }

        public static string FormatIdentity(IdentityInfo info)
        {
            return $"Name: {info.name}\nJob: {info.job}\nCompany: {info.affiliation}\nOrigin: {info.origin}";
        }

        public static string FormatAppearance(AppearanceInfo info)
        {
            return $"Hair: {info.Get(AppearanceField.Hair)}\nEyes: {info.Get(AppearanceField.Eyes)}\n" +
                   $"Build: {info.Get(AppearanceField.Build)}\nMark: {info.Get(AppearanceField.Mark)}";
        }

        public static string Label(InspectionTarget target)
        {
            switch (target)
            {
                case InspectionTarget.Appearance: return "Appearance";
                case InspectionTarget.IdCard: return "ID Card";
                case InspectionTarget.Documents: return "Application";
                case InspectionTarget.Roster: return "Company Roster";
                default: throw new ArgumentOutOfRangeException(nameof(target), target, null);
            }
        }
    }
}
