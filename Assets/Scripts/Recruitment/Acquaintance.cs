using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Core;
using NotMyCompanion.Data;

namespace NotMyCompanion.Recruitment
{
    /// <summary>
    /// 지원자가 지인이라고 내세운 보유 용병 (기획서 3.3).
    /// 불일치를 해명하는 대신 바로 대거나, 더 증명할 방법이 있냐고 물었을 때 댄다. 지인이 맞다고 하면 진짜 용병, 아니라고 하면 도플갱어다.
    /// 지인으로 불린 용병은 자기 정체와 관계없이 언제나 사실대로 답한다.
    /// 지원자와 보유 용병에서 바로 정해지므로 저장하지 않으며, 몇 번을 물어도 같다.
    /// </summary>
    public sealed class Acquaintance
    {
        // 글은 스트링 테이블의 ask.acquaintance.{claim|proof|yes|no}.{번호}에 있다. claim은 바로 대는 말, proof는 물었을 때 대는 말이다.
        // {current} 지원서의 값(claim에만), {name} 지인의 이름.
        internal const int VariantCount = 3;

        private readonly DocumentField _field;
        private readonly string _current;
        private readonly uint _hash;

        public AdventurerData Adventurer { get; }

        /// <summary>해명하는 대신 바로 지인을 대는지. 아니면 더 증명할 방법이 있냐고 물어야 댄다.</summary>
        public bool IsVolunteered { get; }

        /// <summary>지인이 지원자를 아는 사람이라고 답하는지.</summary>
        public bool Confirms { get; }

        private Acquaintance(ApplicantDefinition applicant, DocumentField field, AdventurerData adventurer, bool isVolunteered, uint hash)
        {
            _field = field;
            _current = applicant.submittedDocuments.Get(field);
            _hash = hash;
            Adventurer = adventurer;
            IsVolunteered = isVolunteered;
            Confirms = applicant.trueIdentity == TrueIdentity.Human;
        }

        /// <summary>field의 불일치를 짚었을 때 내세우는 지인. 물어도 지인을 대지 않는 도플갱어이거나 보유 용병이 없으면 null. 진짜 용병은 보유 용병이 있으면 언제나 지인을 댄다.</summary>
        public static Acquaintance Of(ApplicantDefinition applicant, DocumentField field, IReadOnlyList<AdventurerData> adventurers)
        {
            if (applicant == null) throw new ArgumentNullException(nameof(applicant));
            if (adventurers == null || adventurers.Count == 0 || !Testimony.Fields.Contains(field)) return null;

            var hash = Hash($"{applicant.id}/acquaintance");
            var roll = hash % 1000 / 1000f;
            var isVolunteered = roll < GameRules.AcquaintanceClaimChance;
            const float claimsWhenAsked = (1f - GameRules.AcquaintanceClaimChance) * GameRules.DoppelgangerProofChance;
            if (applicant.trueIdentity == TrueIdentity.Doppelganger && roll >= GameRules.AcquaintanceClaimChance + claimsWhenAsked) return null;

            // 순서가 아니라 id로 골라서, 목록의 순서가 바뀌어도 같은 용병을 댄다.
            var adventurer = adventurers.OrderBy(a => Hash($"{applicant.id}/{a.id}")).First();
            return new Acquaintance(applicant, field, adventurer, isVolunteered, hash);
        }

        /// <summary>지원자가 지인을 대는 말.</summary>
        public string ClaimText => GameText.Get($"ask.acquaintance.{(IsVolunteered ? "claim" : "proof")}.{Variant(10)}",
            ("current", $"<b>{IdentityInfo.ValueText(_field, _current)}</b>"), ("name", $"<b>{Adventurer.displayIdentity.NameText}</b>"));

        /// <summary>지인이 하는 대답.</summary>
        public string ReplyText => GameText.Get($"ask.acquaintance.{(Confirms ? "yes" : "no")}.{Variant(16)}");

        private int Variant(int shift) => (int)((_hash >> shift) % VariantCount) + 1;

        /// <summary>비슷한 글자에서도 값이 고르게 퍼지도록 한 번 더 섞는다.</summary>
        private static uint Hash(string text)
        {
            var hash = ApplicationLetter.StableHash(text);
            unchecked
            {
                hash = (hash ^ (hash >> 16)) * 0x85ebca6bu;
                hash = (hash ^ (hash >> 13)) * 0xc2b2ae35u;
            }
            return hash ^ (hash >> 16);
        }
    }
}
