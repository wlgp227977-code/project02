using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Combat;
using NotMyCompanion.Core;

namespace NotMyCompanion.Data
{
    /// <summary>훈련소에서 스킬 하나를 강화한 횟수.</summary>
    [Serializable]
    public class SkillTraining
    {
        public string skillId;
        public int upgrades;
    }

    /// <summary>
    /// 보유 용병. 도플갱어 여부를 Boolean 하나로 두지 않고
    /// 정체·고용·소속·잠입·노출·피해 상태를 따로 기록한다 (기획서 4.3).
    /// </summary>
    [Serializable]
    public class AdventurerData
    {
        public string id;
        public string sourceApplicantId;

        /// <summary>플레이어에게 보이는 신원 (제출한 지원서 기준).</summary>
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

        /// <summary>플레이어에게 보이는 직업 기준의 최대 체력. 장착 아이템이 올린 만큼도 들어 있다.</summary>
        public int MaxHealth => MaxHealthWith(Bonus);

        /// <summary>장착 아이템의 효과가 bonus일 때의 최대 체력.</summary>
        public int MaxHealthWith(EquipmentBonus bonus)
            => JobCombatCatalog.GetHealthCells(displayIdentity?.job) * GameRules.HealthPerCell + bonus[EquipmentStat.MaxHealth];

        /// <summary>장착한 아이템. 종류마다 EquipmentCatalog.SlotsOf개까지다.</summary>
        public List<EquipmentItem> equipped = new List<EquipmentItem>();

        /// <summary>그 종류로 number번째(0부터)에 장착한 아이템. 없으면 null.</summary>
        public EquipmentItem EquippedIn(EquipmentKind kind, int number)
            => equipped.Where(item => EquipmentCatalog.KindOf(item) == kind).ElementAtOrDefault(number);

        /// <summary>장착한 아이템의 효과를 모두 더한 것.</summary>
        public EquipmentBonus Bonus => new EquipmentBonus(equipped);

        /// <summary>직업의 능력치에 장착 아이템의 효과를 더한 것.</summary>
        public CombatStats Stats => StatsWith(Bonus);

        /// <summary>장착 아이템의 효과가 bonus일 때의 능력치.</summary>
        public CombatStats StatsWith(EquipmentBonus bonus) => JobCombatCatalog.GetStats(displayIdentity?.job).WithEquipment(bonus);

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

        /// <summary>훈련소에서 강화한 스킬. 강화하지 않은 스킬은 들어 있지 않다.</summary>
        public List<SkillTraining> training = new List<SkillTraining>();

        public int UpgradesOf(string skillId) => training.Find(each => each.skillId == skillId)?.upgrades ?? 0;

        /// <summary>강화하고 장착한 만큼 좋아진 이 용병의 스킬. 화면의 칸 순서다.</summary>
        public IReadOnlyList<CombatSkill> Skills
        {
            get
            {
                var bonus = Bonus;
                return JobCombatCatalog.GetSkills(displayIdentity?.job)
                    .Select(skill => skill.WithUpgrades(UpgradesOf(skill.Info.Id)).WithEquipment(bonus)).ToArray();
            }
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
            var adventurer = new AdventurerData
            {
                id = Guid.NewGuid().ToString("N"),
                sourceApplicantId = applicant.id,
                // 지원서가 가장 최근 기록이므로 지원서의 신원으로 들어온다. 도플갱어도 주장한 신원 그대로 들어온다.
                displayIdentity = applicant.submittedDocuments.Clone(),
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
