using System;
using System.Collections.Generic;
using NotMyCompanion.Core;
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
                    return ApplicationLetter.Write(Applicant);
                case InspectionTarget.Roster:
                    return Applicant.hasRosterRecord
                        ? FormatRecord(Applicant.rosterRecord)
                        : GameText.Get("document.no_record", ("name", Applicant.submittedDocuments.name));
                default:
                    throw new ArgumentOutOfRangeException(nameof(target), target, null);
            }
        }

        /// <summary>
        /// 확인한 자료에 붙은 초상화의 생김새. 신분증과 명부에 있다. 확인하지 않았거나 기록이 없으면 null.
        /// 지원자의 현재 모습이 아니라 그 자료에 기록된 생김새다.
        /// </summary>
        public AppearanceInfo GetRevealedPortrait(InspectionTarget target)
        {
            if (!IsInspected(target)) return null;

            switch (target)
            {
                case InspectionTarget.IdCard:
                    return Applicant.idCard.appearance;
                case InspectionTarget.Roster:
                    return Applicant.hasRosterRecord ? Applicant.rosterRecord.appearance : null;
                default:
                    return null;
            }
        }

        /// <summary>신원 아래에 생김새를 표시한다. 용병단 이름이 길어 두 열로 나란히 놓으면 겹친다.</summary>
        public static string FormatRecord(RecordEntry record)
        {
            return $"{FormatIdentity(record.identity)}\n<size=40%> </size>\n{FormatAppearance(record.appearance)}";
        }

        public static string FormatIdentity(IdentityInfo info)
        {
            return string.Join("\n", Line(DocumentField.Name), Line(DocumentField.Job), Line(DocumentField.Affiliation), Line(DocumentField.Origin));

            string Line(DocumentField field) => FormatLine(IdentityInfo.Label(field), info.GetText(field));
        }

        public static string FormatAppearance(AppearanceInfo info)
        {
            return string.Join("\n", Line(AppearanceField.Hair), Line(AppearanceField.Eyes), Line(AppearanceField.Build), Line(AppearanceField.Mark));

            string Line(AppearanceField field) => FormatLine(AppearanceInfo.Label(field), info.Get(field));
        }

        private static string FormatLine(string label, string value) => GameText.Get("document.line", ("label", label), ("value", value));

        public static string Label(InspectionTarget target)
        {
            switch (target)
            {
                case InspectionTarget.Appearance: return GameText.Get("document.title.appearance");
                case InspectionTarget.IdCard: return GameText.Get("document.title.id_card");
                case InspectionTarget.Documents: return GameText.Get("document.title.application");
                case InspectionTarget.Roster: return GameText.Get("document.title.roster");
                default: throw new ArgumentOutOfRangeException(nameof(target), target, null);
            }
        }
    }
}
