using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Core;
using Unity.Scripting.LifecycleManagement;

namespace NotMyCompanion.Data
{
    /// <summary>
    /// 이름, 소속, 출신지의 ID. 저장과 서류 대조에는 ID를 쓰고, 화면에 보이는 글자는 스트링 테이블에서 가져온다.
    /// ID는 저장 파일에 남으므로 보이는 이름을 바꾸더라도 ID는 바꾸지 않는다. 직업의 ID는 JobCatalog에 있다.
    /// </summary>
    [NoAutoStaticsCleanup] // 바뀌지 않는 표라서 초기화할 필요가 없다.
    public static class IdentityCatalog
    {
        public static readonly IReadOnlyList<string> Affiliations = new[]
        {
            "AshenWolves", "SilverArrowCompany", "IronwallBand", "PilgrimsLeague", "NightRavens", "RedShields", "WanderingLancers",
        };

        public static readonly IReadOnlyList<string> Origins = new[]
        {
            "NorthernFort", "RiversideVillage", "MiningTown", "SouthernMonastery", "BorderVillage", "ForestVillage", "PortCity", "MarshVillage",
        };

        /// <summary>이름의 ID. 보유 용병 20명 + 대기 지원자 8명이 모두 다른 이름을 쓸 수 있을 만큼 둔다.</summary>
        internal static readonly string[] Names =
        {
            "Bran", "Elise", "Doren", "Kael", "Rine", "Mira", "Seira", "Osric",
            "Hagen", "Lucien", "Bern", "Isa", "Torvin", "Neri", "Garrett", "Silva",
            "Rowen", "Edda", "Malcolm", "Pia", "Kane", "Yur", "Astrid", "Dell",
            "Bria", "Cornel", "Marta", "Ulric", "Jenna", "Halvard", "Alric", "Tessa",
            "Godwin", "Lena", "Barric", "Yvonne", "Felix", "Sigrid", "Morgan", "Nia",
            "Edric", "Kara", "Roland", "Wendy", "Grim", "Odell", "Tanya", "Beck", "Solvei", "Hern",
        };

        /// <summary>직업·소속·출신지 항목이 가질 수 있는 ID 전체.</summary>
        public static IEnumerable<string> Values(DocumentField field)
        {
            switch (field)
            {
                case DocumentField.Job: return JobCatalog.Jobs;
                case DocumentField.Affiliation: return Affiliations;
                case DocumentField.Origin: return Origins;
                default: throw new ArgumentOutOfRangeException(nameof(field), field, null);
            }
        }

        public static string PersonName(string id) => Name("name", id, Names);
        public static string JobName(string id) => Name("job", id, JobCatalog.Jobs);
        public static string AffiliationName(string id) => Name("affiliation", id, Affiliations);
        public static string OriginName(string id) => Name("origin", id, Origins);

        // 목록에 없는 값은 아주 오래된 저장에 남은 글자이므로 그대로 보여 준다.
        private static string Name(string group, string id, IEnumerable<string> known)
            => known.Contains(id) ? GameText.Get($"{group}.{id}") : id;

        /// <summary>버전 8까지 소속과 출신지를 영어 이름으로 저장한 신원을 ID로 바꾼다. 이미 ID이거나 모르는 글자는 그대로 둔다.</summary>
        internal static void ConvertNamesToIds(IdentityInfo identity)
        {
            if (identity == null) return;
            identity.affiliation = ToId(identity.affiliation, Affiliations);
            identity.origin = ToId(identity.origin, Origins);
        }

        // 버전 8의 영어 이름은 ID에 띄어쓰기와 '만 더한 글자다 (Pilgrims' League → PilgrimsLeague).
        private static string ToId(string name, IReadOnlyList<string> known)
        {
            var id = name?.Replace(" ", "").Replace("'", "");
            return known.Contains(id, StringComparer.Ordinal) ? id : name;
        }
    }
}
