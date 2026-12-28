using System;
using NotMyCompanion.Combat;
using NotMyCompanion.Core;

namespace NotMyCompanion.Data
{
    /// <summary>
    /// 보유 용병. 도플갱어 여부를 Boolean 하나로 두지 않고
    /// 정체·고용·소속·잠입·노출·피해 상태를 따로 기록한다 (기획서 4.3).
    /// </summary>
    [Serializable]
    public class AdventurerData
    {
        public string id;
        public string sourceApplicantId;

        /// <summary>플레이어에게 보이는 신원 (진짜 용병은 명부, 도플갱어는 제출 서류 기준).</summary>
        public IdentityInfo displayIdentity = new IdentityInfo();
        public AppearanceInfo appearance = new AppearanceInfo();

        // --- 상태 ---
        public TrueIdentity trueIdentity;
        public bool isHired;
        public AdventurerLocation location = AdventurerLocation.Camp;
        public InfiltrationState infiltration = InfiltrationState.None;
        public bool isExposed;
        public bool hasCausedDamage;

        /// <summary>현재 체력 (1~MaxHealth). 0이 된 용병은 사망해 보유 목록에서 빠진다 (기획서 4.3).</summary>
        public int health;

        /// <summary>플레이어에게 보이는 직업 기준의 최대 체력.</summary>
        public int MaxHealth => JobCombatCatalog.GetHealthCells(displayIdentity?.job) * GameRules.HealthPerCell;

        /// <summary>쌓인 스트레스 (0~GameRules.MaxStress). 전투가 끝나도 남는다. 도플갱어는 항상 0이다.</summary>
        public int stress;

        /// <summary>스트레스를 견디지 못하고 붕괴했는지. 스트레스가 GameRules.CalmStress 이하로 내려갈 때까지 이어진다.</summary>
        public bool isCollapsed;

        /// <summary>스트레스를 덜어 내고 실제로 줄어든 양을 돌려준다. 충분히 내려가면 붕괴도 풀린다.</summary>
        public int RelieveStress(int amount)
        {
            var relieved = Math.Min(amount, stress);
            stress -= relieved;
            isCollapsed &= stress > GameRules.CalmStress;
            return relieved;
        }

        /// <summary>파티에서 서는 열 (1~4). 0이면 파티에 없다.</summary>
        public int partyRank;

        public const int NoRank = 0;

        public bool IsInParty => partyRank != NoRank;

        /// <summary>치료소에서 차지한 칸 (1부터). 0이면 치료소에 없다. 파티와 치료소에 함께 있을 수는 없다.</summary>
        public int infirmarySlot;

        public const int NoInfirmarySlot = 0;

        public bool IsInInfirmary => infirmarySlot != NoInfirmarySlot;

        /// <summary>치료소에서 탐험 1회 동안 회복할 체력. 최대 체력을 넘지 않는다.</summary>
        public int InfirmaryHealAmount => Math.Min(GameRules.InfirmaryHealPerExpedition, MaxHealth - health);

        public bool IsDoppelganger => trueIdentity == TrueIdentity.Doppelganger;

        /// <summary>플레이어에게 보이는 직업 기준의 분류.</summary>
        public MercenaryRole Role => JobCatalog.GetRole(displayIdentity?.job);

        public static AdventurerData FromApplicant(ApplicantDefinition applicant)
        {
            var isDoppelganger = applicant.trueIdentity == TrueIdentity.Doppelganger;
            // 진짜 용병은 지원서에 예전 직업·소속·출신지를 적었을 수 있으므로 명부의 신원을 쓴다. 도플갱어는 주장한 신원 그대로 들어온다.
            var identity = !isDoppelganger && applicant.hasRosterRecord ? applicant.rosterRecord.identity : applicant.submittedDocuments;
            var adventurer = new AdventurerData
            {
                id = Guid.NewGuid().ToString("N"),
                sourceApplicantId = applicant.id,
                displayIdentity = identity.Clone(),
                appearance = applicant.visibleAppearance.Clone(),
                trueIdentity = applicant.trueIdentity,
                isHired = true,
                location = AdventurerLocation.Camp,
                infiltration = isDoppelganger ? InfiltrationState.Infiltrating : InfiltrationState.None,
                isExposed = false,
                hasCausedDamage = false,
                partyRank = NoRank,
            };
            adventurer.health = adventurer.MaxHealth;
            return adventurer;
        }
    }
}
