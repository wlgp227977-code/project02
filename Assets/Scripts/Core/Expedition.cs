using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Data;

namespace NotMyCompanion.Core
{
    /// <summary>치료소에서 회복한 용병 한 명과 회복량.</summary>
    public readonly struct InfirmaryHealing
    {
        public readonly AdventurerData Adventurer;
        public readonly int Amount;

        public InfirmaryHealing(AdventurerData adventurer, int amount)
        {
            Adventurer = adventurer;
            Amount = amount;
        }
    }

    /// <summary>캠프에서 쉬어 스트레스가 줄어든 용병 한 명.</summary>
    public readonly struct CampRest
    {
        public readonly AdventurerData Adventurer;
        public readonly int Amount;

        /// <summary>이번에 붕괴에서 벗어났는지.</summary>
        public readonly bool HasCalmed;

        public CampRest(AdventurerData adventurer, int amount, bool hasCalmed)
        {
            Adventurer = adventurer;
            Amount = amount;
            HasCalmed = hasCalmed;
        }
    }

    /// <summary>탐험 한 번에서 파티를 떠난 용병과 그들이 장착했던 아이템.</summary>
    public sealed class ExpeditionLosses
    {
        public readonly List<AdventurerData> dead = new List<AdventurerData>();

        /// <summary>정체를 드러내고 살아서 떠난 도플갱어.</summary>
        public readonly List<AdventurerData> vanished = new List<AdventurerData>();

        /// <summary>떠난 용병이 장착했던 아이템. 인벤토리로 돌아와 있지만, 파티가 전멸하면 모두 잃는다.</summary>
        public readonly List<EquipmentItem> equipment = new List<EquipmentItem>();

        /// <summary>용병을 보유 목록에서 빼고 기록한다.</summary>
        public void Remove(GameState state, AdventurerData adventurer, bool hasVanished)
        {
            (hasVanished ? vanished : dead).Add(adventurer);
            equipment.AddRange(adventurer.equipped);
            state.RemoveAdventurer(adventurer);
        }
    }

    /// <summary>하루(탐험 1회나 캠프에서 보낸 하룻밤)의 결과. 결과 화면에 보여 준다.</summary>
    public sealed class ExpeditionReport
    {
        /// <summary>탐험을 가지 않고 캠프에서 하룻밤을 보냈는지. 골드를 얻지 않는다.</summary>
        public bool isNight;

        public int goldBefore;
        public int goldLost;
        public int goldEarned;
        public int goldAfter;

        /// <summary>습격한 도플갱어 (공개된 범인). 없으면 습격이 없었다.</summary>
        public readonly List<AdventurerData> raiders = new List<AdventurerData>();

        /// <summary>습격으로 피해를 입은 용병. 캠프에 사람 용병이 없었으면 null.</summary>
        public AdventurerData victim;

        /// <summary>피해 용병이 잃은 체력.</summary>
        public int healthLost;

        /// <summary>피해 용병이 사망했는지.</summary>
        public bool victimDied;

        /// <summary>그동안 치료소에서 회복한 용병.</summary>
        public List<InfirmaryHealing> healed = new List<InfirmaryHealing>();

        /// <summary>그동안 캠프에서 쉬어 스트레스가 줄어든 용병.</summary>
        public List<CampRest> rested = new List<CampRest>();

        public int applicantsAdded;

        /// <summary>파티에서 한 명이라도 살아 돌아왔는지.</summary>
        public bool partyReturned;

        /// <summary>탐험에서 떠난 용병. 장착 아이템은 전멸했을 때만 잃은 것이다.</summary>
        public ExpeditionLosses losses = new ExpeditionLosses();

        public bool HadRaid => raiders.Count > 0;
    }

    /// <summary>
    /// 하루가 지난 결과 (기획서 4.2 A, 4.3). 던전 탐험을 한 번 다녀오거나 캠프에서 하룻밤을 보내면 하루가 지난다.
    /// 그동안 캠프에 있던 도플갱어가 습격하고, 치료소의 용병이 회복하고, 캠프에 있던 용병의 스트레스가 줄고, 새 지원자가 온다. 골드는 탐험에서만 얻는다.
    /// </summary>
    public static class Expedition
    {
        public static bool CanStart(GameState state) => state.Party.Any();

        /// <summary>던전에서 나왔을 때 한 번 부른다. 파티가 모두 죽었어도 탐험 1회로 친다.</summary>
        /// <param name="stage">다녀온 스테이지. 탐험 보상이 다르다.</param>
        /// <param name="foundGold">탐험하면서 얻은 골드. 파티가 모두 죽었으면 탐험 보상과 함께 받지 못한다.</param>
        /// <param name="losses">탐험에서 떠난 용병 (DungeonRun.Losses).</param>
        public static ExpeditionReport Complete(GameState state, Random rng, Stage stage, int foundGold = 0, ExpeditionLosses losses = null)
        {
            var report = new ExpeditionReport { goldBefore = state.gold, partyReturned = state.Party.Any() };
            if (losses != null) report.losses = losses;
            StayAtCamp(state, state.CampMembers.ToList(), rng, report);

            // 보상을 받는다. 살아남은 파티의 편성은 그대로다.
            state.expeditionCount++;
            report.goldEarned = report.partyReturned ? stage.ExpeditionReward + foundGold : 0;
            state.AddGold(report.goldEarned);

            StartNextDay(state, rng, report);
            return report;
        }

        /// <summary>탐험을 가지 않고 캠프에서 하룻밤을 보낸다. 파티에 편성한 용병도 캠프에 있으므로 함께 습격하거나 당하고, 쉰다.</summary>
        public static ExpeditionReport PassNight(GameState state, Random rng)
        {
            var report = new ExpeditionReport { goldBefore = state.gold, isNight = true };
            StayAtCamp(state, state.adventurers.ToList(), rng, report);
            StartNextDay(state, rng, report);
            return report;
        }

        /// <param name="members">그동안 캠프에 있던 용병.</param>
        private static void StayAtCamp(GameState state, List<AdventurerData> members, Random rng, ExpeditionReport report)
        {
            // 1. 캠프 습격. 이미 공개되고 아직 처리되지 않은 범인도 다시 습격한다.
            var raiders = members.Where(a => a.IsDoppelganger).ToList();
            if (raiders.Count > 0)
                Raid(state, members, raiders, rng, report);
            if (report.victimDied) members.Remove(report.victim);

            // 2. 치료소의 용병이 회복한다. 습격으로 다친 용병도 살아 있으면 회복한다.
            report.healed = state.HealInfirmaryPatients();

            // 3. 캠프에 있던 용병이 쉬며 스트레스를 덜어 낸다. 습격에서 살아남은 용병도 같다.
            report.rested = GameState.Rest(members);
        }

        /// <summary>날짜가 바뀌고, 때가 되면 상점의 물건이 바뀌고, 새 지원자가 온다.</summary>
        private static void StartNextDay(GameState state, Random rng, ExpeditionReport report)
        {
            state.day++;
            state.RestockShopIfDue(rng);
            report.applicantsAdded = state.AddNewApplicants(rng);
            report.goldAfter = state.gold;
        }

        private static void Raid(GameState state, List<AdventurerData> members, List<AdventurerData> raiders, Random rng, ExpeditionReport report)
        {
            report.raiders.AddRange(raiders);
            foreach (var raider in raiders)
            {
                raider.hasCausedDamage = true;
                raider.isExposed = true; // 습격 후 범인을 바로 공개한다.
            }

            // 피해 용병: 캠프에 있던 사람 용병 중 무작위. 없으면 골드만 잃는다.
            var humans = members.Where(a => !a.IsDoppelganger).ToList();
            if (humans.Count > 0)
            {
                var victim = humans[rng.Next(humans.Count)];
                // 1명이면 체력을 깎고, 2명 이상이면 남은 체력과 관계없이 사망한다.
                var damage = raiders.Count >= 2 ? victim.health : (int)Math.Ceiling(victim.MaxHealth * GameRules.RaidHealthLoss);
                report.victim = victim;
                report.healthLost = Math.Min(damage, victim.health);
                victim.health -= report.healthLost;
                report.victimDied = victim.health <= 0;
                if (report.victimDied) state.RemoveAdventurer(victim);
            }

            // 골드 손실: 도플갱어 1명당 10% (1명이면 10%).
            var rate = Math.Min(1f, GameRules.RaidGoldLossPerDoppelganger * raiders.Count);
            report.goldLost = state.LoseGold((int)Math.Round(state.gold * rate, MidpointRounding.AwayFromZero));
        }

        /// <summary>공개된 범인 중 아직 처리하지 않은 도플갱어.</summary>
        public static List<AdventurerData> PendingCulprits(GameState state)
            => state.adventurers.Where(a => a.IsDoppelganger && a.isExposed).ToList();

        /// <summary>공개된 범인을 처리한다 (보유 목록에서 뺀다). 처리한 범인을 돌려준다.</summary>
        public static List<AdventurerData> DisposeCulprits(GameState state)
        {
            var culprits = PendingCulprits(state);
            foreach (var culprit in culprits)
                state.RemoveAdventurer(culprit);
            return culprits;
        }
    }
}
