using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using Unity.Scripting.LifecycleManagement;

namespace NotMyCompanion.Recruitment
{
    /// <summary>
    /// 직업·소속·출신지의 불일치를 짚었을 때 지원자가 하는 해명 (기획서 3.3).
    /// 대답이 밝힌 값(지금 값과 예전 값)이 서류에 적힌 값을 모두 설명하면 진짜 용병, 아니면 도플갱어다.
    /// 지원자 자료에서 바로 정해지므로 저장하지 않으며, 몇 번을 물어도 같다.
    /// </summary>
    [NoAutoStaticsCleanup] // 바뀌지 않는 표라서 초기화할 필요가 없다.
    public sealed class Testimony
    {
        // 글은 스트링 테이블의 ask.answer.{항목}.{single|moved}.{번호}에 있다. {current} 지원서의 값, {previous} 예전 값.
        // 같은 글을 진짜 용병과 도플갱어가 함께 쓴다. 정체마다 글이 다르면 값을 대조하지 않고 글만 외워도 판별할 수 있다.
        internal const int VariantCount = 2;
        private const int NoProblemVariantCount = 4;
        private const int NoProofVariantCount = 3;

        /// <summary>해명으로 판단하는 항목. 이름은 다르면 무조건 도플갱어라 여기에 없다.</summary>
        public static readonly IReadOnlyList<DocumentField> Fields =
            new[] { DocumentField.Job, DocumentField.Affiliation, DocumentField.Origin };

        public DocumentField Field { get; }

        /// <summary>지금 값. 가장 최근에 쓴 서류인 지원서의 값과 언제나 같다.</summary>
        public string Current { get; }

        /// <summary>예전 값. 다른 값은 없다고 대답하면 null.</summary>
        public string Previous { get; }

        private readonly int _variant;

        private Testimony(DocumentField field, string current, string previous, int variant)
        {
            Field = field;
            Current = current;
            Previous = previous;
            _variant = variant;
        }

        public static Testimony Of(ApplicantDefinition applicant, DocumentField field)
        {
            if (applicant == null) throw new ArgumentNullException(nameof(applicant));
            if (!Fields.Contains(field)) throw new ArgumentOutOfRangeException(nameof(field), field, null);

            var hash = ApplicationLetter.StableHash($"{applicant.id}/{field}");
            var current = applicant.submittedDocuments.Get(field);
            var other = RecordedValues(applicant, field).FirstOrDefault(v => v != current);

            string previous = null;
            if (other != null)
            {
                if (applicant.trueIdentity == TrueIdentity.Human)
                    previous = other;
                else if ((hash >> 8) % 2 == 0)
                    previous = WrongValue(applicant, field, hash >> 16);
                // 나머지 도플갱어는 다른 기록이 있는데도 다른 값은 없다고 잡아뗀다.
            }

            return new Testimony(field, current, previous, (int)((hash >> 12) % VariantCount) + 1);
        }

        /// <summary>서류에 적힌 값이 모두 대답에 나왔는지.</summary>
        public bool Explains(ApplicantDefinition applicant)
            => RecordedValues(applicant, Field).All(v => v == Current || v == Previous);

        /// <summary>불일치를 짚었을 때의 대답. 이름과 생김새가 다른 것은 도플갱어뿐이라 말도 안 되는 대답을 한다.</summary>
        public static string Answer(ApplicantDefinition applicant, EntryKey entry)
            => entry.IsAppearance || entry.Document == DocumentField.Name
                ? AbsurdAnswer(applicant, entry.Id.ToLowerInvariant())
                : Of(applicant, entry.Document).AnswerText;

        /// <summary>사람이라면 하지 않을 대답. 글은 스트링 테이블의 ask.absurd.{주제}.{번호}에 있다.</summary>
        public static string AbsurdAnswer(ApplicantDefinition applicant, string topic)
        {
            var variant = (ApplicationLetter.StableHash($"{applicant.id}/{topic}") >> 12) % VariantCount + 1;
            return GameText.Get($"ask.absurd.{topic}.{variant}");
        }

        /// <summary>
        /// 문제없는 항목을 짚었을 때 되묻는 말. 글은 스트링 테이블의 ask.no_problem.{번호}에 있다.
        /// 진짜 용병과 도플갱어가 같은 글을 쓰므로 정체를 알 수 없다.
        /// </summary>
        public static string NoProblemAnswer(ApplicantDefinition applicant, EntryKey entry)
        {
            var variant = (ApplicationLetter.StableHash($"{applicant.id}/no_problem/{entry.Id}") >> 12) % NoProblemVariantCount + 1;
            return GameText.Get($"ask.no_problem.{variant}");
        }

        /// <summary>
        /// 더 증명할 방법이 없다는 대답. 글은 스트링 테이블의 ask.proof.none.{번호}에 있다.
        /// 진짜 용병과 도플갱어가 같은 글을 쓰므로 정체를 알 수 없다.
        /// </summary>
        public static string NoProofAnswer(ApplicantDefinition applicant)
        {
            var variant = (ApplicationLetter.StableHash($"{applicant.id}/no_proof") >> 12) % NoProofVariantCount + 1;
            return GameText.Get($"ask.proof.none.{variant}");
        }

        public string AnswerText => GameText.Get($"ask.answer.{Key(Field)}.{(Previous == null ? "single" : "moved")}.{_variant}",
            ("current", Bold(Current)), ("previous", Bold(Previous)));

        private string Bold(string value) => value == null ? string.Empty : $"<b>{IdentityInfo.ValueText(Field, value)}</b>";

        private static string Key(DocumentField field) => field.ToString().ToLowerInvariant();

        /// <summary>지원서·신분증·명부에 적힌 값.</summary>
        private static IEnumerable<string> RecordedValues(ApplicantDefinition applicant, DocumentField field)
        {
            yield return applicant.submittedDocuments.Get(field);
            yield return applicant.idCard.identity.Get(field);
            if (applicant.hasRosterRecord) yield return applicant.rosterRecord.identity.Get(field);
        }

        /// <summary>어느 서류에도 없는 값.</summary>
        private static string WrongValue(ApplicantDefinition applicant, DocumentField field, uint pick)
        {
            var values = IdentityCatalog.Values(field).Except(RecordedValues(applicant, field)).ToArray();
            return values[(int)(pick % (uint)values.Length)];
        }
    }
}
