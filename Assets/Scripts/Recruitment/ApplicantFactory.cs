using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using Unity.Scripting.LifecycleManagement;

namespace NotMyCompanion.Recruitment
{
    /// <summary>
    /// 지원자를 만든다 (기획서 2.2).
    /// 첫 모집은 고정 5명(사람 4명 + 도플갱어 엘리스)이다.
    /// 이후에는 기본 용병 20종 중 하나를 골라 직업·생김새를 그대로 쓰고, 이름·소속·출신지만 무작위로 정한다.
    /// 같은 기본 용병이 여러 번 나올 수 있다 (이름이 다른 같은 직업·생김새의 용병).
    /// 도플갱어에게는 판별 규칙(기획서 3.3)에 맞는 불일치를 하나만 무작위로 넣는다.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class ApplicantFactory
    {
        /// <summary>기본 용병: 직업과 생김새가 고정된 용병 종류.</summary>
        private readonly struct Template
        {
            public readonly string job;
            public readonly AppearanceInfo appearance;

            public Template(string job, HairStyle hair, HairColor hairColor, EyeColor eyes, BodyBuild build, DistinctMark mark)
            {
                this.job = job;
                appearance = new AppearanceInfo(hair, hairColor, eyes, build, mark);
            }
        }

        /// <summary>기본 용병 20종 (임시 데이터). 직업마다 2~3종.</summary>
        private static readonly Template[] Templates =
        {
            // 탱커
            new Template("방패병", HairStyle.Shaved, HairColor.Black, EyeColor.Brown, BodyBuild.Large, DistinctMark.CrookedNose),
            new Template("방패병", HairStyle.Bearded, HairColor.Blonde, EyeColor.Blue, BodyBuild.Large, DistinctMark.NeckScar),
            new Template("창병", HairStyle.Short, HairColor.Brown, EyeColor.Gray, BodyBuild.Sturdy, DistinctMark.LeftCheekScar),
            new Template("창병", HairStyle.Tied, HairColor.Black, EyeColor.Green, BodyBuild.Average, DistinctMark.None),
            new Template("창병", HairStyle.Short, HairColor.Silver, EyeColor.Blue, BodyBuild.Sturdy, DistinctMark.EyePatch),
            // 근접딜러
            new Template("검사", HairStyle.Long, HairColor.Black, EyeColor.Brown, BodyBuild.Average, DistinctMark.Earring),
            new Template("검사", HairStyle.Bob, HairColor.Blonde, EyeColor.Gray, BodyBuild.Slim, DistinctMark.LeftCheekScar),
            new Template("검사", HairStyle.Short, HairColor.Red, EyeColor.Green, BodyBuild.Sturdy, DistinctMark.FaceTattoo),
            new Template("도끼병", HairStyle.Bearded, HairColor.Red, EyeColor.Blue, BodyBuild.Sturdy, DistinctMark.None),
            new Template("도끼병", HairStyle.Shaved, HairColor.Brown, EyeColor.Gray, BodyBuild.Large, DistinctMark.FaceTattoo),
            // 서브딜러
            new Template("궁수", HairStyle.Long, HairColor.Blonde, EyeColor.Green, BodyBuild.Slim, DistinctMark.FaceTattoo),
            new Template("궁수", HairStyle.Braided, HairColor.Black, EyeColor.Brown, BodyBuild.Slim, DistinctMark.Freckles),
            new Template("석궁병", HairStyle.Braided, HairColor.Brown, EyeColor.Green, BodyBuild.Average, DistinctMark.EyePatch),
            new Template("석궁병", HairStyle.Short, HairColor.Black, EyeColor.Gray, BodyBuild.Sturdy, DistinctMark.Earring),
            new Template("척후병", HairStyle.Tied, HairColor.Silver, EyeColor.Gray, BodyBuild.Slim, DistinctMark.NeckScar),
            new Template("척후병", HairStyle.Bob, HairColor.Brown, EyeColor.Blue, BodyBuild.Slim, DistinctMark.CrookedNose),
            // 힐러
            new Template("약초사", HairStyle.Bob, HairColor.Red, EyeColor.Blue, BodyBuild.Average, DistinctMark.Freckles),
            new Template("약초사", HairStyle.Long, HairColor.Silver, EyeColor.Green, BodyBuild.Slim, DistinctMark.None),
            new Template("수도사", HairStyle.Shaved, HairColor.Black, EyeColor.Brown, BodyBuild.Average, DistinctMark.NeckScar),
            new Template("수도사", HairStyle.Long, HairColor.Brown, EyeColor.Gray, BodyBuild.Large, DistinctMark.Earring),
        };

        public static int TemplateCount => Templates.Length;

        /// <summary>보유 용병 20명 + 대기 지원자 8명이 모두 다른 이름을 쓸 수 있을 만큼.</summary>
        private static readonly string[] Names =
        {
            "브란", "엘리스", "도렌", "카엘", "리네", "미라", "세이라", "오스릭",
            "하겐", "루시엔", "베른", "이사", "토르빈", "네리", "가렛", "실바",
            "로웬", "에다", "말콤", "피아", "케인", "유르", "아스트리드", "델",
            "브리아", "코넬", "마르타", "울릭", "제나", "할버드", "알릭", "테사",
            "고드윈", "레나", "바르크", "이본", "펠릭스", "시그리드", "모건", "니아",
            "에드릭", "카라", "롤란", "웬디", "그림", "오델", "타냐", "벡", "솔베이", "헤른",
        };

        public static int NameCount => Names.Length;

        private static readonly string[] Affiliations =
        {
            "잿빛 늑대단", "은화살 용병단", "철벽단", "순례자 동맹", "밤까마귀단", "붉은 방패단", "떠돌이 창기사단",
        };

        private static readonly string[] Origins =
        {
            "북부 요새", "강변 마을", "광산 도시", "남부 수도원", "국경 마을", "숲 마을", "항구 도시", "늪지 마을",
        };

        private static readonly string[] Jobs = JobCatalog.Jobs.ToArray();

        private static readonly AppearanceField[] AppearanceFields =
            (AppearanceField[])Enum.GetValues(typeof(AppearanceField));

        private static readonly DocumentField[] DocumentFields =
            (DocumentField[])Enum.GetValues(typeof(DocumentField));

        /// <summary>도플갱어 불일치 종류. 모두 판별 규칙상 도플갱어가 된다.</summary>
        private enum Flaw
        {
            /// <summary>본인 생김새가 신분증·명부와 다름.</summary>
            Appearance,
            /// <summary>신분증까지 위조해 본인과 맞췄지만 명부의 생김새와 다름.</summary>
            ForgedIdAppearance,
            /// <summary>제출 서류 한 항목이 신분증·명부와 다름.</summary>
            SubmittedDocument,
            /// <summary>신분증 신원 한 항목이 제출 서류·명부와 다름.</summary>
            IdCardDocument,
        }

        // ------------------------------------------------------------------
        // 첫 모집 (고정)
        // ------------------------------------------------------------------

        public static List<ApplicantDefinition> CreateFirstBatch()
        {
            var bran = Record("브란", "창병", "잿빛 늑대단", "북부 요새",
                new AppearanceInfo(HairStyle.Short, HairColor.Brown, EyeColor.Gray, BodyBuild.Sturdy, DistinctMark.LeftCheekScar));
            var elis = Record("엘리스", "궁수", "은화살 용병단", "강변 마을",
                new AppearanceInfo(HairStyle.Long, HairColor.Blonde, EyeColor.Green, BodyBuild.Slim, DistinctMark.FaceTattoo));
            var doren = Record("도렌", "방패병", "철벽단", "광산 도시",
                new AppearanceInfo(HairStyle.Shaved, HairColor.Black, EyeColor.Brown, BodyBuild.Large, DistinctMark.CrookedNose));
            var kael = Record("카엘", "검사", "잿빛 늑대단", "국경 마을",
                new AppearanceInfo(HairStyle.Long, HairColor.Black, EyeColor.Brown, BodyBuild.Average, DistinctMark.Earring));
            var rine = Record("리네", "석궁병", "은화살 용병단", "항구 도시",
                new AppearanceInfo(HairStyle.Braided, HairColor.Brown, EyeColor.Green, BodyBuild.Average, DistinctMark.EyePatch));

            // id의 번호는 M1 지원자 순번이다 (이전 저장 변환에 쓴다).
            var batch = new List<ApplicantDefinition>
            {
                Human("A01_bran", bran),
                // 생김새 불일치: 서류는 완벽하지만 눈 색이 붉다.
                Doppelganger("A02_elis", elis, a => a.visibleAppearance.eyeColor = EyeColor.Red),
                Human("A03_doren", doren),
                Human("A05_kael", kael),
                Human("A08_rine", rine),
            };

            foreach (var applicant in batch)
            {
                if (!JudgmentRule.IsConsistent(applicant, out var report))
                    throw new InvalidOperationException($"첫 모집 지원자 {applicant.id}의 데이터가 판별 규칙({report.Verdict})과 맞지 않습니다.");
            }

            return batch;
        }

        /// <summary>첫 모집 지원자의 M1 순번(0부터). 첫 모집 지원자가 아니면 -1.</summary>
        public static int FirstBatchLegacyIndex(string applicantId)
        {
            if (applicantId == null || applicantId.Length < 3 || applicantId[0] != 'A') return -1;
            return int.TryParse(applicantId.Substring(1, 2), out var number) ? number - 1 : -1;
        }

        // ------------------------------------------------------------------
        // 무작위 생성
        // ------------------------------------------------------------------

        /// <summary>
        /// 새 지원자 count명. 각자 도플갱어 확률을 따르되, 2명 이상이면 전원 도플갱어는 되지 않게 한다.
        /// usedNames에 있는 이름은 되도록 피하고, 만든 이름은 여기에 더한다.
        /// </summary>
        public static List<ApplicantDefinition> CreateBatch(Random rng, int count, ISet<string> usedNames)
        {
            var doppelgangers = new bool[count];
            for (var i = 0; i < count; i++)
                doppelgangers[i] = rng.NextDouble() < GameRules.NewApplicantDoppelgangerChance;
            if (count >= 2 && doppelgangers.All(d => d))
                doppelgangers[rng.Next(count)] = false;

            var batch = new List<ApplicantDefinition>();
            for (var i = 0; i < count; i++)
                batch.Add(CreateRandom(rng, doppelgangers[i], usedNames));
            return batch;
        }

        public static ApplicantDefinition CreateRandom(Random rng, bool doppelganger, ISet<string> usedNames)
        {
            var freeNames = Names.Where(n => !usedNames.Contains(n)).ToArray();
            var name = Pick(rng, freeNames.Length > 0 ? freeNames : Names);
            usedNames.Add(name);

            var template = Pick(rng, Templates);
            var record = Record(name, template.job, Pick(rng, Affiliations), Pick(rng, Origins), template.appearance.Clone());
            var id = "R_" + Guid.NewGuid().ToString("N").Substring(0, 8);

            if (!doppelganger) return Human(id, record);

            // 바꾼 값이 원래 문구와 같아지는 경우(예: 삭발의 머리색)를 피하려고 규칙으로 확인하며 다시 만든다.
            for (var attempt = 0; attempt < 20; attempt++)
            {
                var flaw = (Flaw)rng.Next(Enum.GetValues(typeof(Flaw)).Length);
                // 실패한 시도에서 고른 이름이 쓰인 이름으로 남지 않도록 사본에 기록하고, 성공했을 때만 반영한다.
                var attemptNames = new HashSet<string>(usedNames);
                var applicant = Doppelganger(id, record, a => ApplyFlaw(rng, a, flaw, attemptNames));
                if (!JudgmentRule.IsConsistent(applicant, out _)) continue;
                usedNames.UnionWith(attemptNames);
                return applicant;
            }

            throw new InvalidOperationException("판별 규칙에 맞는 도플갱어를 만들지 못했습니다.");
        }

        private static void ApplyFlaw(Random rng, ApplicantDefinition applicant, Flaw flaw, ISet<string> usedNames)
        {
            switch (flaw)
            {
                case Flaw.Appearance:
                    applicant.visibleAppearance = ChangeOneAppearance(rng, applicant.visibleAppearance);
                    break;
                case Flaw.ForgedIdAppearance:
                    applicant.visibleAppearance = ChangeOneAppearance(rng, applicant.visibleAppearance);
                    applicant.idCard.appearance = applicant.visibleAppearance.Clone();
                    break;
                case Flaw.SubmittedDocument:
                    ChangeOneDocument(rng, applicant.submittedDocuments, usedNames);
                    break;
                case Flaw.IdCardDocument:
                    ChangeOneDocument(rng, applicant.idCard.identity, usedNames);
                    break;
            }
        }

        private static AppearanceInfo ChangeOneAppearance(Random rng, AppearanceInfo original)
        {
            var field = Pick(rng, AppearanceFields);
            for (var attempt = 0; attempt < 20; attempt++)
            {
                var changed = original.Clone();
                switch (field)
                {
                    case AppearanceField.Hair:
                        if (rng.Next(2) == 0) changed.hairColor = PickOther(rng, original.hairColor);
                        else changed.hairStyle = PickOther(rng, original.hairStyle);
                        break;
                    case AppearanceField.Eyes:
                        changed.eyeColor = PickOther(rng, original.eyeColor);
                        break;
                    case AppearanceField.Build:
                        changed.build = PickOther(rng, original.build);
                        break;
                    case AppearanceField.Mark:
                        changed.mark = PickOther(rng, original.mark);
                        break;
                }

                if (changed.Get(field) != original.Get(field)) return changed;
            }

            return original.Clone();
        }

        /// <summary>이름을 바꿀 때는 다른 지원자·용병과 겹치지 않는 이름을 쓴다.</summary>
        private static void ChangeOneDocument(Random rng, IdentityInfo identity, ISet<string> usedNames)
        {
            switch (Pick(rng, DocumentFields))
            {
                case DocumentField.Name:
                    var free = Names.Where(n => !usedNames.Contains(n)).ToArray();
                    identity.name = PickOther(rng, free.Length > 1 ? free : Names, identity.name);
                    usedNames.Add(identity.name);
                    break;
                case DocumentField.Job: identity.job = PickOther(rng, Jobs, identity.job); break;
                case DocumentField.Affiliation: identity.affiliation = PickOther(rng, Affiliations, identity.affiliation); break;
                case DocumentField.Origin: identity.origin = PickOther(rng, Origins, identity.origin); break;
            }
        }

        // ------------------------------------------------------------------
        // 조립
        // ------------------------------------------------------------------

        private static RecordEntry Record(string name, string job, string affiliation, string origin, AppearanceInfo appearance)
        {
            return new RecordEntry { identity = new IdentityInfo(name, job, affiliation, origin), appearance = appearance };
        }

        private static ApplicantDefinition Human(string id, RecordEntry record)
        {
            return new ApplicantDefinition
            {
                id = id,
                trueIdentity = TrueIdentity.Human,
                actualIdentity = record.identity.Clone(),
                visibleAppearance = record.appearance.Clone(),
                submittedDocuments = record.identity.Clone(),
                idCard = Copy(record),
                hasRosterRecord = true,
                rosterRecord = Copy(record),
            };
        }

        private static ApplicantDefinition Doppelganger(string id, RecordEntry mimicked, Action<ApplicantDefinition> flaw)
        {
            var applicant = Human(id, mimicked);
            applicant.trueIdentity = TrueIdentity.Doppelganger;
            applicant.actualIdentity = new IdentityInfo("알 수 없음", "도플갱어", "없음", "알 수 없음");
            flaw(applicant);
            return applicant;
        }

        private static RecordEntry Copy(RecordEntry source)
        {
            return new RecordEntry { identity = source.identity.Clone(), appearance = source.appearance.Clone() };
        }

        private static T Pick<T>(Random rng, IReadOnlyList<T> items) => items[rng.Next(items.Count)];

        private static string PickOther(Random rng, IReadOnlyList<string> items, string current)
        {
            var others = items.Where(i => i != current).ToArray();
            return Pick(rng, others);
        }

        private static T PickOther<T>(Random rng, T current) where T : Enum
        {
            var others = ((T[])Enum.GetValues(typeof(T))).Where(v => !v.Equals(current)).ToArray();
            return Pick(rng, others);
        }
    }
}
