using System;
using NotMyCompanion.Core;
using NotMyCompanion.Data;

namespace NotMyCompanion.Recruitment
{
    /// <summary>
    /// 지원자가 직접 쓴 줄글 지원서. 제출한 신원(이름·직업·소속·출신지)을 문장 속에 모두 밝혀
    /// 신분증·명부와 대조할 수 있게 한다.
    /// </summary>
    public static class ApplicationLetter
    {
        // 글은 스트링 테이블의 letter.1 ~ letter.6에 있다. {name} 이름, {job} 직업, {company} 소속, {origin} 출신지.
        // 번역하기 쉽도록 문장을 조각내지 않고 글 전체를 한 문구로 둔다.
        // 네 항목은 모두 그대로 들어가야 한다. 빠지면 플레이어가 불일치를 찾을 수 없다.
        // 생김새나 대조할 수 없는 사실(나이, 가족 등)은 단서로 오해할 수 있어 쓰지 않는다.
        internal const int TemplateCount = 6;

        /// <summary>같은 지원자는 언제 펼쳐도 같은 글이 나온다.</summary>
        public static string Write(ApplicantDefinition applicant)
        {
            if (applicant == null) throw new ArgumentNullException(nameof(applicant));
            return Format((int)(StableHash(applicant.id) % TemplateCount), applicant.submittedDocuments);
        }

        internal static string Format(int template, IdentityInfo info)
        {
            return GameText.Get($"letter.{template + 1}", ("name", Entry(DocumentField.Name)), ("job", Entry(DocumentField.Job)),
                ("company", Entry(DocumentField.Affiliation)), ("origin", Entry(DocumentField.Origin)));

            string Entry(DocumentField field) => InspectionSession.EntryLink(new EntryKey(field), Bold(info.GetText(field)));
        }

        /// <summary>신분증·명부와 대조할 수 있는 말은 굵게 표시한다. 맞는 항목과 틀린 항목을 구분하지 않는다.</summary>
        private static string Bold(string text) => $"<b>{text}</b>";

        /// <summary>string.GetHashCode는 실행 환경마다 달라질 수 있어 직접 계산한다 (FNV-1a).</summary>
        internal static uint StableHash(string text)
        {
            var hash = 2166136261u;
            foreach (var c in text ?? string.Empty)
                hash = unchecked((hash ^ c) * 16777619u);
            return hash;
        }
    }
}
