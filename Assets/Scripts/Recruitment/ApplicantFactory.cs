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
    /// 첫 모집은 고정 5명(사람 4명: 방패병·양손검·궁수·수도사 + 도플갱어 엘리스)이다.
    /// 이후에는 기본 용병 30종 중 하나를 골라 직업·생김새를 그대로 쓰고, 이름·소속·출신지만 무작위로 정한다.
    /// 보유 용병·대기 지원자와 같은 얼굴의 기본 용병은 고르지 않는다 (같은 사람처럼 보여서).
    /// 도플갱어에게는 판별 규칙(기획서 3.3)에 맞는 불일치를 하나만 무작위로 넣는다.
    /// 진짜 용병도 가끔 직업·소속·출신지 중 하나가 서류끼리 다르다. 이때는 물어보면 대답(Testimony)이 두 기록을 모두 설명한다.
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

        /// <summary>기본 용병 30종 (임시 데이터). 직업마다 3~4종. 얼굴(LookKey)은 모두 다르다.</summary>
        private static readonly Template[] Templates =
        {
            // 탱커
            new Template("Shieldbearer", HairStyle.Shaved, HairColor.Black, EyeColor.Brown, BodyBuild.Large, DistinctMark.CrookedNose),
            new Template("Shieldbearer", HairStyle.Bearded, HairColor.Blonde, EyeColor.Blue, BodyBuild.Large, DistinctMark.NeckScar),
            new Template("Spearman", HairStyle.Short, HairColor.Brown, EyeColor.Gray, BodyBuild.Sturdy, DistinctMark.LeftCheekScar),
            new Template("Spearman", HairStyle.Tied, HairColor.Black, EyeColor.Green, BodyBuild.Average, DistinctMark.None),
            new Template("Spearman", HairStyle.Short, HairColor.Silver, EyeColor.Blue, BodyBuild.Sturdy, DistinctMark.EyePatch),
            // 근접딜러
            new Template("Swordsman", HairStyle.Long, HairColor.Black, EyeColor.Brown, BodyBuild.Average, DistinctMark.Earring),
            new Template("Swordsman", HairStyle.Bob, HairColor.Blonde, EyeColor.Gray, BodyBuild.Slim, DistinctMark.LeftCheekScar),
            new Template("Swordsman", HairStyle.Short, HairColor.Red, EyeColor.Green, BodyBuild.Sturdy, DistinctMark.FaceTattoo),
            new Template("Axeman", HairStyle.Bearded, HairColor.Red, EyeColor.Blue, BodyBuild.Sturdy, DistinctMark.None),
            new Template("Axeman", HairStyle.Shaved, HairColor.Brown, EyeColor.Gray, BodyBuild.Large, DistinctMark.FaceTattoo),
            // 서브딜러
            new Template("Archer", HairStyle.Long, HairColor.Blonde, EyeColor.Green, BodyBuild.Slim, DistinctMark.FaceTattoo),
            new Template("Archer", HairStyle.Braided, HairColor.Black, EyeColor.Brown, BodyBuild.Slim, DistinctMark.Freckles),
            new Template("Crossbowman", HairStyle.Braided, HairColor.Brown, EyeColor.Green, BodyBuild.Average, DistinctMark.EyePatch),
            new Template("Crossbowman", HairStyle.Short, HairColor.Black, EyeColor.Gray, BodyBuild.Sturdy, DistinctMark.Earring),
            new Template("Scout", HairStyle.Tied, HairColor.Silver, EyeColor.Gray, BodyBuild.Slim, DistinctMark.NeckScar),
            new Template("Scout", HairStyle.Bob, HairColor.Brown, EyeColor.Blue, BodyBuild.Slim, DistinctMark.CrookedNose),
            // 힐러
            new Template("Herbalist", HairStyle.Bob, HairColor.Red, EyeColor.Blue, BodyBuild.Average, DistinctMark.Freckles),
            new Template("Herbalist", HairStyle.Long, HairColor.Silver, EyeColor.Green, BodyBuild.Slim, DistinctMark.None),
            new Template("Monk", HairStyle.Shaved, HairColor.Black, EyeColor.Brown, BodyBuild.Average, DistinctMark.NeckScar),
            new Template("Monk", HairStyle.Long, HairColor.Brown, EyeColor.Gray, BodyBuild.Large, DistinctMark.Earring),
            // 추가 10종: 보유 20명 + 대기 8명이 모두 다른 얼굴일 수 있도록 30종으로 늘린다.
            new Template("Shieldbearer", HairStyle.Bearded, HairColor.Black, EyeColor.Gray, BodyBuild.Large, DistinctMark.Freckles),
            new Template("Shieldbearer", HairStyle.Short, HairColor.Blonde, EyeColor.Brown, BodyBuild.Sturdy, DistinctMark.EyePatch),
            new Template("Swordsman", HairStyle.Tied, HairColor.Brown, EyeColor.Blue, BodyBuild.Slim, DistinctMark.NeckScar),
            new Template("Axeman", HairStyle.Braided, HairColor.Red, EyeColor.Gray, BodyBuild.Large, DistinctMark.CrookedNose),
            new Template("Archer", HairStyle.Short, HairColor.Brown, EyeColor.Green, BodyBuild.Slim, DistinctMark.Earring),
            new Template("Crossbowman", HairStyle.Bob, HairColor.Black, EyeColor.Green, BodyBuild.Average, DistinctMark.FaceTattoo),
            new Template("Scout", HairStyle.Long, HairColor.Red, EyeColor.Gray, BodyBuild.Slim, DistinctMark.LeftCheekScar),
            new Template("Herbalist", HairStyle.Braided, HairColor.Blonde, EyeColor.Blue, BodyBuild.Slim, DistinctMark.None),
            new Template("Herbalist", HairStyle.Tied, HairColor.Red, EyeColor.Brown, BodyBuild.Average, DistinctMark.Earring),
            new Template("Monk", HairStyle.Bearded, HairColor.Silver, EyeColor.Gray, BodyBuild.Average, DistinctMark.Freckles),
        };

        public static int TemplateCount => Templates.Length;

        private static string[] Names => IdentityCatalog.Names;

        public static int NameCount => Names.Length;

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
            var bran = Record("Bran", "Monk", "AshenWolves", "NorthernFort",
                new AppearanceInfo(HairStyle.Bearded, HairColor.Silver, EyeColor.Gray, BodyBuild.Average, DistinctMark.Freckles));
            var elis = Record("Elise", "Archer", "SilverArrowCompany", "RiversideVillage",
                new AppearanceInfo(HairStyle.Long, HairColor.Blonde, EyeColor.Green, BodyBuild.Slim, DistinctMark.FaceTattoo));
            var doren = Record("Doren", "Shieldbearer", "IronwallBand", "MiningTown",
                new AppearanceInfo(HairStyle.Shaved, HairColor.Black, EyeColor.Brown, BodyBuild.Large, DistinctMark.CrookedNose));
            var kael = Record("Kael", "Swordsman", "AshenWolves", "BorderVillage",
                new AppearanceInfo(HairStyle.Long, HairColor.Black, EyeColor.Brown, BodyBuild.Average, DistinctMark.Earring));
            var rine = Record("Rine", "Archer", "SilverArrowCompany", "PortCity",
                new AppearanceInfo(HairStyle.Braided, HairColor.Black, EyeColor.Brown, BodyBuild.Slim, DistinctMark.Freckles));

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
        /// usedLooks(AppearanceInfo.LookKey)에 있는 얼굴은 쓰지 않고, 만든 얼굴은 여기에 더한다.
        /// </summary>
        public static List<ApplicantDefinition> CreateBatch(Random rng, int count, ISet<string> usedNames, ISet<string> usedLooks = null)
        {
            usedLooks ??= new HashSet<string>();
            var doppelgangers = new bool[count];
            var jumbled = new bool[count];
            for (var i = 0; i < count; i++)
            {
                var roll = rng.NextDouble();
                doppelgangers[i] = roll < GameRules.NewApplicantDoppelgangerChance;
                jumbled[i] = roll < GameRules.NewApplicantJumbledFaceChance;
            }

            if (count >= 2 && doppelgangers.All(d => d))
            {
                // 드문 뒤죽박죽 얼굴의 확률이 줄지 않도록, 되도록 다른 도플갱어를 사람으로 바꾼다.
                var candidates = Enumerable.Range(0, count).Where(i => !jumbled[i]).ToArray();
                var human = candidates.Length > 0 ? Pick(rng, candidates) : rng.Next(count);
                doppelgangers[human] = jumbled[human] = false;
            }

            var batch = new List<ApplicantDefinition>();
            for (var i = 0; i < count; i++)
                batch.Add(CreateRandom(rng, doppelgangers[i], usedNames, usedLooks, jumbled[i]));
            return batch;
        }

        /// <summary>jumbledFace면 다른 불일치 대신 눈·코·입이 뒤죽박죽인 도플갱어를 만든다. 사람에게는 쓰지 않는다.</summary>
        public static ApplicantDefinition CreateRandom(Random rng, bool doppelganger, ISet<string> usedNames, ISet<string> usedLooks = null,
            bool jumbledFace = false)
        {
            var freeNames = Names.Where(n => !usedNames.Contains(n)).ToArray();
            var name = Pick(rng, freeNames.Length > 0 ? freeNames : Names);
            usedNames.Add(name);

            // 보유 용병·대기 지원자와 같은 얼굴은 같은 사람처럼 보이므로 고르지 않는다.
            usedLooks ??= new HashSet<string>();
            var freeTemplates = Templates.Where(t => !usedLooks.Contains(t.appearance.LookKey)).ToArray();
            var template = Pick(rng, freeTemplates.Length > 0 ? freeTemplates : Templates);
            var record = Record(name, template.job, Pick(rng, IdentityCatalog.Affiliations), Pick(rng, IdentityCatalog.Origins), template.appearance.Clone());
            var id = "R_" + Guid.NewGuid().ToString("N").Substring(0, 8);

            if (!doppelganger)
            {
                usedLooks.Add(template.appearance.LookKey);
                var human = Human(id, record);
                if (rng.NextDouble() < GameRules.HumanDocumentMismatchChance) MakePapersOutdated(rng, human);
                return human;
            }

            if (jumbledFace)
            {
                usedLooks.Add(template.appearance.LookKey);
                return Doppelganger(id, record, a => a.visibleAppearance.jumbleSeed = rng.Next(1, int.MaxValue));
            }

            // 바꾼 값이 원래와 같게 보이는 경우(예: 삭발의 머리색)를 피하려고 규칙으로 확인하며 다시 만든다.
            for (var attempt = 0; attempt < 60; attempt++)
            {
                var flaw = PickFlaw(rng);
                // 실패한 시도에서 고른 이름이 쓰인 이름으로 남지 않도록 사본에 기록하고, 성공했을 때만 반영한다.
                var attemptNames = new HashSet<string>(usedNames);
                var applicant = Doppelganger(id, record, a => ApplyFlaw(rng, a, flaw, attemptNames));
                if (!JudgmentRule.IsConsistent(applicant, out _)) continue;
                // 생김새를 바꾼 도플갱어도 다른 사람과 같은 얼굴이 되면 안 된다.
                if (usedLooks.Contains(applicant.visibleAppearance.LookKey)) continue;
                usedNames.UnionWith(attemptNames);
                // 얼굴은 실제로 보이는 생김새만 차지한다 (서류 속 기본 용병의 얼굴은 다른 사람이 써도 된다).
                usedLooks.Add(applicant.visibleAppearance.LookKey);
                return applicant;
            }

            throw new InvalidOperationException("판별 규칙에 맞는 도플갱어를 만들지 못했습니다.");
        }

        /// <summary>
        /// usedLooks와 겹치지 않는 기본 용병의 생김새. 같은 직업을 먼저 찾고, 없으면 다른 직업에서 찾는다. 모두 겹치면 null.
        /// </summary>
        public static AppearanceInfo FreeAppearance(string job, ISet<string> usedLooks)
        {
            var free = Templates.Where(t => !usedLooks.Contains(t.appearance.LookKey)).ToArray();
            var pick = free.FirstOrDefault(t => t.job == job).appearance ?? free.FirstOrDefault().appearance;
            return pick?.Clone();
        }

        /// <summary>
        /// 도플갱어 전체에서 생김새가 단서인 비율이 정해진 값이 되도록 고른다.
        /// 뒤죽박죽 얼굴도 생김새 단서이고 여기 오기 전에 정해지므로, 그만큼을 빼고 남은 비율을 쓴다.
        /// </summary>
        private static Flaw PickFlaw(Random rng)
        {
            const float jumbled = GameRules.NewApplicantJumbledFaceChance / GameRules.NewApplicantDoppelgangerChance;
            const float appearance = (GameRules.DoppelgangerAppearanceClueShare - jumbled) / (1f - jumbled);
            if (rng.NextDouble() < appearance)
                return rng.Next(2) == 0 ? Flaw.Appearance : Flaw.ForgedIdAppearance;
            return rng.Next(2) == 0 ? Flaw.SubmittedDocument : Flaw.IdCardDocument;
        }

        /// <summary>
        /// 진짜 용병의 직업·소속·출신지 중 하나가 서류끼리 다르게 한다. 지원서가 가장 최근 기록이라 언제나 지금 값이고,
        /// 신분증만 예전 값이거나 신분증과 명부가 모두 예전 값이다.
        /// </summary>
        private static void MakePapersOutdated(Random rng, ApplicantDefinition human)
        {
            var field = Pick(rng, Testimony.Fields);
            // 도플갱어의 서류 불일치와 같은 모양이 나오도록 둘 중 하나만 바꾼다.
            var paper = rng.Next(2) == 0 ? human.submittedDocuments : human.idCard.identity;
            paper.Set(field, PickOther(rng, IdentityCatalog.Values(field), paper.Get(field)));
            human.actualIdentity = human.submittedDocuments.Clone();
        }

        /// <summary>
        /// 진짜 용병의 신분증과 명부를 지원서(지금 값)에 맞춘다. 지인으로 댈 보유 용병이 없으면 서류가 다른 이유를 증명할 수 없기 때문이다.
        /// </summary>
        public static void AlignHumanPapers(ApplicantDefinition applicant)
        {
            if (applicant.trueIdentity != TrueIdentity.Human) return;
            applicant.idCard.identity = applicant.submittedDocuments.Clone();
            if (applicant.hasRosterRecord) applicant.rosterRecord.identity = applicant.submittedDocuments.Clone();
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

                if (!changed.Matches(original, field)) return changed;
            }

            return original.Clone();
        }

        /// <summary>이름을 바꿀 때는 다른 지원자·용병과 겹치지 않는 이름을 쓴다.</summary>
        private static void ChangeOneDocument(Random rng, IdentityInfo identity, ISet<string> usedNames)
        {
            var field = Pick(rng, DocumentFields);
            if (field != DocumentField.Name)
            {
                identity.Set(field, PickOther(rng, IdentityCatalog.Values(field), identity.Get(field)));
                return;
            }

            var free = Names.Where(n => !usedNames.Contains(n)).ToArray();
            identity.name = PickOther(rng, free.Length > 1 ? free : Names, identity.name);
            usedNames.Add(identity.name);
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
            applicant.actualIdentity = new IdentityInfo("Unknown", "Doppelganger", "None", "Unknown");
            flaw(applicant);
            return applicant;
        }

        private static RecordEntry Copy(RecordEntry source)
        {
            return new RecordEntry { identity = source.identity.Clone(), appearance = source.appearance.Clone() };
        }

        private static T Pick<T>(Random rng, IReadOnlyList<T> items) => items[rng.Next(items.Count)];

        private static string PickOther(Random rng, IEnumerable<string> items, string current)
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
