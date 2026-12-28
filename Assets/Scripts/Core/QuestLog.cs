using System;
using System.Collections.Generic;
using System.Linq;

namespace NotMyCompanion.Core
{
    /// <summary>할 일 한 가지.</summary>
    public readonly struct Quest
    {
        /// <summary>글의 키. {count}에 Count가 들어간다.</summary>
        public readonly string key;

        /// <summary>글에 넣을 인원이나 골드.</summary>
        public readonly int count;

        /// <summary>지금까지 채운 수. goal이 0이면 진행도가 없는 할 일이다.</summary>
        public readonly int current;
        public readonly int goal;

        public Quest(string key, int count = 0, int current = 0, int goal = 0)
        {
            this.key = key;
            this.count = count;
            this.current = current;
            this.goal = goal;
        }
    }

    /// <summary>
    /// 앞으로 할 일. 따로 저장하지 않고 지금 상태를 보고 고르므로, 하고 나면 목록에서 빠진다.
    /// 플레이어가 이미 볼 수 있는 정보만 쓴다. 실제 정체는 쓰지 않는다 (기획서 4.1).
    /// </summary>
    public static class QuestLog
    {
        /// <summary>한 번에 나올 수 있는 할 일의 최대 수.</summary>
        public const int MaxQuests = 6;

        public static List<Quest> Current(GameState state)
        {
            var quests = new List<Quest>();
            var owned = state.adventurers.Count;
            var inParty = state.Party.Count();
            // 치료소에 있는 용병은 던전 화면에서 파티에 넣을 수 없다.
            var available = state.adventurers.Count(a => !a.IsInInfirmary);

            if (state.waitingApplicants.Count > 0)
                quests.Add(new Quest("quest.inspect", state.waitingApplicants.Count));
            else if (owned < GameRules.PartySize || available == 0)
                quests.Add(new Quest("quest.wait"));

            if (owned < GameRules.PartySize)
                quests.Add(new Quest("quest.hire", GameRules.PartySize, owned, GameRules.PartySize));

            var partyGoal = Math.Min(GameRules.PartySize, available);
            if (inParty < partyGoal)
                quests.Add(new Quest("quest.party", partyGoal, inParty, partyGoal));
            if (inParty > 0)
                quests.Add(new Quest("quest.expedition"));

            // 체력이 절반 이하인 용병만 센다. 조금 다친 용병까지 넣으라고 하면 파티를 짤 수 없다.
            var wounded = state.adventurers.Count(a => !a.IsInInfirmary && a.health * 2 <= a.MaxHealth);
            var freeBeds = state.OpenInfirmarySlots - state.adventurers.Count(a => a.IsInInfirmary);
            if (wounded > 0 && freeBeds > 0)
                quests.Add(new Quest("quest.heal", wounded));

            if (state.CanUpgradeInfirmary)
                quests.Add(new Quest("quest.upgrade", state.InfirmaryUpgradeCost));

            return quests;
        }
    }
}
