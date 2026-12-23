using System;
using NotMyCompanion.Data;
using Unity.Scripting.LifecycleManagement;

namespace NotMyCompanion.Recruitment
{
    /// <summary>
    /// 지원자가 직접 쓴 줄글 지원서. 제출한 신원(이름·직업·소속·출신지)을 문장 속에 모두 밝혀
    /// 신분증·명부와 대조할 수 있게 한다.
    /// </summary>
    [NoAutoStaticsCleanup] // 바뀌지 않는 문구 표라서 초기화할 필요가 없다.
    public static class ApplicationLetter
    {
        // {0} 이름, {1} 직업, {2} 소속, {3} 출신지. 번역하기 쉽도록 문장을 조각내지 않고 글 전체를 한 문구로 둔다.
        // 네 항목은 모두 그대로 들어가야 한다. 빠지면 플레이어가 불일치를 찾을 수 없다.
        // 생김새나 대조할 수 없는 사실(나이, 가족 등)은 단서로 오해할 수 있어 쓰지 않는다.
        private static readonly string[] Templates =
        {
            "To the captain,\n\nMy name is {0}, and I come from {3}. I have served with the {2} as a sworn {1}. " +
            "I ask for a place at your fire, and I will earn it.\n\n- {0}",

            "Captain,\n\nI left {3} with little more than my gear. The {2} took me in, and with them I learned the work of a true {1}. " +
            "Now I would put that work to use for you.\n\nRespectfully, {0}",

            "To whoever reads this,\n\nI am no hand at letters, so I will be brief. {0}, {1} of the {2}, born in {3}. " +
            "Give me a bed and fair pay, and I will go where you send me.\n\n- {0}",

            "Honored captain,\n\nWord of your company has reached even {3}, the place I call home. I am {0}, known among the {2} as a dependable {1}. " +
            "I do not fear the dungeon.\n\nYours, {0}",

            "Captain,\n\nYou need a good {1}, and I need work. I have marched under the banner of the {2}, and before that I lived in {3}. " +
            "Ask me anything you like. I have nothing to hide.\n\n- {0}",

            "To the captain,\n\nThey say few return from the dungeon. I would still go. {3} raised me, the {2} trained me, " +
            "and as a seasoned {1} I will not slow you down.\n\nIn good faith, {0}",
        };

        internal static int TemplateCount => Templates.Length;

        /// <summary>같은 지원자는 언제 펼쳐도 같은 글이 나온다.</summary>
        public static string Write(ApplicantDefinition applicant)
        {
            if (applicant == null) throw new ArgumentNullException(nameof(applicant));
            return Format((int)(StableHash(applicant.id) % (uint)Templates.Length), applicant.submittedDocuments);
        }

        internal static string Format(int template, IdentityInfo info)
        {
            return string.Format(Templates[template], Bold(info.name), Bold(info.job), Bold(info.affiliation), Bold(info.origin));
        }

        /// <summary>신분증·명부와 대조할 수 있는 말은 굵게 표시한다. 맞는 항목과 틀린 항목을 구분하지 않는다.</summary>
        private static string Bold(string text) => $"<b>{text}</b>";

        /// <summary>string.GetHashCode는 실행 환경마다 달라질 수 있어 직접 계산한다 (FNV-1a).</summary>
        private static uint StableHash(string text)
        {
            var hash = 2166136261u;
            foreach (var c in text ?? string.Empty)
                hash = unchecked((hash ^ c) * 16777619u);
            return hash;
        }
    }
}
