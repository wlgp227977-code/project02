using System;
using System.Collections.Generic;
using System.Linq;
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

        private readonly IReadOnlyList<AdventurerData> _adventurers;

        public ApplicantDefinition Applicant { get; }

        public event Action<InspectionTarget> Inspected;

        /// <param name="adventurers">지원자가 지인으로 댈 수 있는 보유 용병.</param>
        public InspectionSession(ApplicantDefinition applicant, IReadOnlyList<AdventurerData> adventurers)
        {
            _adventurers = adventurers;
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
                        : GameText.Get("document.no_record", ("name", Applicant.submittedDocuments.NameText));
                default:
                    throw new ArgumentOutOfRangeException(nameof(target), target, null);
            }
        }

        /// <summary>두 자료를 대조할 수 있는지. 언제나 명부와 서류(신분증이나 지원서)를 대조한다.</summary>
        public static bool CanConfront(InspectionTarget first, InspectionTarget second)
            => (first == InspectionTarget.Roster) != (second == InspectionTarget.Roster);

        /// <summary>
        /// 서류와 명부의 같은 항목을 짚어 물었을 때의 글.
        /// 다르면 지원자가 해명하고, 명부와 맞으면 무슨 문제가 있냐고 되묻는다 (기획서 3.3).
        /// 생김새는 서류가 명부와 같아도 지원자 본인의 모습이 명부와 다르면 그것을 묻는다.
        /// </summary>
        public string Confront(InspectionTarget paper, EntryKey entry)
        {
            if (entry.IsAppearance && Applicant.visibleAppearance.HasJumbledFace)
                return Exchange(GameText.Get("ask.face"), Testimony.AbsurdAnswer(Applicant, "face"));

            if (!MatchesRoster(paper, entry)) return Question(paper, entry);
            if (entry.IsAppearance && !MatchesRoster(InspectionTarget.Appearance, entry)) return Question(InspectionTarget.Appearance, entry);
            return Exchange(GameText.Get("ask.match", ("entry", entry.Label), ("value", ValueIn(InspectionTarget.Roster, entry))),
                Testimony.NoProblemAnswer(Applicant, entry));
        }

        /// <summary>서류와 명부의 같은 항목을 짚어 물었을 때 지원자가 내세울 수 있는 지인. 없으면 null.</summary>
        public Acquaintance AcquaintanceFor(InspectionTarget paper, EntryKey entry)
            => entry.IsAppearance || MatchesRoster(paper, entry) ? null : Acquaintance.Of(Applicant, entry.Document, _adventurers);

        /// <summary>더 증명할 방법이 있냐고 물을 수 있는지. 해명을 듣고 판단하는 직업·소속·출신지의 불일치에만 묻는다.</summary>
        public bool CanAskProof(InspectionTarget paper, EntryKey entry)
            => !entry.IsAppearance && Testimony.Fields.Contains(entry.Document) && !MatchesRoster(paper, entry);

        /// <summary>더 증명할 방법이 있냐고 물었을 때의 글. 지인을 대거나 방법이 없다고 한다.</summary>
        public string AskProof(InspectionTarget paper, EntryKey entry)
            => Exchange(GameText.Get("ask.proof.question"), AcquaintanceFor(paper, entry)?.ClaimText ?? Testimony.NoProofAnswer(Applicant));

        private bool MatchesRoster(InspectionTarget source, EntryKey entry)
            => entry.IsAppearance
                ? AppearanceIn(source).Matches(AppearanceIn(InspectionTarget.Roster), entry.Appearance)
                : IdentityIn(source).Get(entry.Document) == IdentityIn(InspectionTarget.Roster).Get(entry.Document);

        private string Question(InspectionTarget source, EntryKey entry)
        {
            var label = source == InspectionTarget.Appearance ? GameText.Get("ask.you") : Label(source);
            var question = GameText.Get("ask.mismatch", ("first", label), ("firstValue", ValueIn(source, entry)),
                ("second", Label(InspectionTarget.Roster)), ("secondValue", ValueIn(InspectionTarget.Roster, entry)));
            var acquaintance = AcquaintanceFor(source, entry);
            return Exchange(question, acquaintance is { IsVolunteered: true } ? acquaintance.ClaimText : Testimony.Answer(Applicant, entry));
        }

        private static string Exchange(string question, string answer)
            => GameText.Get("ask.exchange", ("question", question), ("answer", answer));

        private string ValueIn(InspectionTarget target, EntryKey entry)
            => entry.IsAppearance ? AppearanceIn(target).Get(entry.Appearance) : IdentityIn(target).GetText(entry.Document);

        private IdentityInfo IdentityIn(InspectionTarget target)
        {
            switch (target)
            {
                case InspectionTarget.IdCard: return Applicant.idCard.identity;
                case InspectionTarget.Documents: return Applicant.submittedDocuments;
                case InspectionTarget.Roster: return Applicant.rosterRecord.identity;
                default: throw new ArgumentOutOfRangeException(nameof(target), target, null);
            }
        }

        private AppearanceInfo AppearanceIn(InspectionTarget target)
        {
            switch (target)
            {
                case InspectionTarget.Appearance: return Applicant.visibleAppearance;
                case InspectionTarget.IdCard: return Applicant.idCard.appearance;
                case InspectionTarget.Roster: return Applicant.rosterRecord.appearance;
                default: throw new ArgumentOutOfRangeException(nameof(target), target, null);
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

            string Line(DocumentField field) => EntryLink(new EntryKey(field), FormatLine(IdentityInfo.Label(field), info.GetText(field)));
        }

        /// <summary>서류에서 눌러 짚을 수 있는 항목.</summary>
        public static string EntryLink(EntryKey entry, string text) => $"<link=\"{entry.Id}\">{text}</link>";

        public static string FormatAppearance(AppearanceInfo info)
        {
            return string.Join("\n", Line(AppearanceField.Hair), Line(AppearanceField.Eyes), Line(AppearanceField.Build), Line(AppearanceField.Mark));

            string Line(AppearanceField field) => EntryLink(new EntryKey(field), FormatLine(AppearanceInfo.Label(field), info.Get(field)));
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
