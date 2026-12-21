using System;
using System.Collections.Generic;
using NotMyCompanion.Data;
using Unity.Scripting.LifecycleManagement;

namespace NotMyCompanion.Recruitment
{
    /// <summary>
    /// 저장 버전 3 이하의 한국어 이름·직업·소속·출신지를 영어로 바꾼다.
    /// 각 한국어 목록은 ApplicantFactory·JobCatalog의 영어 목록과 같은 순서다.
    /// </summary>
    [NoAutoStaticsCleanup] // 바뀌지 않는 변환표라서 초기화할 필요가 없다.
    public static class LegacyKoreanText
    {
        private static readonly string[] KoreanNames =
        {
            "브란", "엘리스", "도렌", "카엘", "리네", "미라", "세이라", "오스릭",
            "하겐", "루시엔", "베른", "이사", "토르빈", "네리", "가렛", "실바",
            "로웬", "에다", "말콤", "피아", "케인", "유르", "아스트리드", "델",
            "브리아", "코넬", "마르타", "울릭", "제나", "할버드", "알릭", "테사",
            "고드윈", "레나", "바르크", "이본", "펠릭스", "시그리드", "모건", "니아",
            "에드릭", "카라", "롤란", "웬디", "그림", "오델", "타냐", "벡", "솔베이", "헤른",
        };

        private static readonly string[] KoreanAffiliations =
        {
            "잿빛 늑대단", "은화살 용병단", "철벽단", "순례자 동맹", "밤까마귀단", "붉은 방패단", "떠돌이 창기사단",
        };

        private static readonly string[] KoreanOrigins =
        {
            "북부 요새", "강변 마을", "광산 도시", "남부 수도원", "국경 마을", "숲 마을", "항구 도시", "늪지 마을",
        };

        private static readonly Dictionary<string, string> Jobs = new Dictionary<string, string>
        {
            { "방패병", "Shieldbearer" }, { "창병", "Spearman" }, { "검사", "Swordsman" },
            { "도끼병", "Axeman" }, { "궁수", "Archer" }, { "석궁병", "Crossbowman" },
            { "척후병", "Scout" }, { "약초사", "Herbalist" }, { "수도사", "Monk" },
            { "도플갱어", "Doppelganger" },
        };

        /// <summary>도플갱어의 실제 신원에 쓰던 값.</summary>
        private static readonly Dictionary<string, string> Placeholders = new Dictionary<string, string>
        {
            { "알 수 없음", "Unknown" }, { "없음", "None" },
        };

        private static Dictionary<string, string> _names;
        private static Dictionary<string, string> _affiliations;
        private static Dictionary<string, string> _origins;

        public static void Translate(IdentityInfo identity)
        {
            if (identity == null) return;
            _names ??= Zip(KoreanNames, ApplicantFactory.Names);
            _affiliations ??= Zip(KoreanAffiliations, ApplicantFactory.Affiliations);
            _origins ??= Zip(KoreanOrigins, ApplicantFactory.Origins);

            identity.name = Map(identity.name, _names);
            identity.job = Map(identity.job, Jobs);
            identity.affiliation = Map(identity.affiliation, _affiliations);
            identity.origin = Map(identity.origin, _origins);
        }

        private static string Map(string value, Dictionary<string, string> table)
        {
            if (value == null) return null;
            if (table.TryGetValue(value, out var english)) return english;
            return Placeholders.TryGetValue(value, out var placeholder) ? placeholder : value;
        }

        private static Dictionary<string, string> Zip(string[] korean, string[] english)
        {
            if (korean.Length != english.Length)
                throw new InvalidOperationException("한국어·영어 변환 목록의 길이가 다릅니다.");
            var table = new Dictionary<string, string>();
            for (var i = 0; i < korean.Length; i++) table[korean[i]] = english[i];
            return table;
        }
    }
}
