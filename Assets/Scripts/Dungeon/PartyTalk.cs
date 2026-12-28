using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Core;
using NotMyCompanion.Data;

namespace NotMyCompanion.Dungeon
{
    /// <summary>대화의 한마디. 글자는 스트링 테이블의 Key에 있다.</summary>
    public readonly struct TalkLine
    {
        public readonly AdventurerData Speaker;
        public readonly string Key;

        /// <summary>대사의 {name}에 들어갈 용병. 부르는 상대가 없으면 null.</summary>
        public readonly AdventurerData Listener;

        public TalkLine(AdventurerData speaker, string key, AdventurerData listener = null)
        {
            Speaker = speaker;
            Key = key;
            Listener = listener;
        }
    }

    /// <summary>
    /// 탐험하는 동안 파티가 나누는 대화를 고른다 (docs/dungeon-structure.md 7장). 게임 수치는 바꾸지 않는다.
    /// 말투는 판별 단서가 아니므로(기획서) 도플갱어인지는 보지 않고, 플레이어가 화면에서 볼 수 있는 것만으로 고른다.
    /// 한 번 나온 대사는 그 탐험에서 다시 나오지 않는다.
    /// </summary>
    public sealed class PartyTalk
    {
        // 확률은 모두 임시값이다.
        private const double RoomChance = 0.7;
        private const double ConditionChance = 0.6;
        private const double PairChance = 0.5;
        private const double JobChance = 0.5;

        private const float HurtRatio = 0.4f; // 체력이 최대의 이 비율 이하면 다친 것으로 본다.

        // 주제마다 대사가 몇 개인지. 키는 talk.{주제}.{번호}이고, 주고받는 대화는 talk.pair.{번호}.a와 .b다.
        public const int IdleCount = 8;
        public const int PairCount = 8;
        public const int JobCount = 2;
        public const int EventCount = 3; // 나머지 주제

        private static IReadOnlyList<TalkLine> Silence => Array.Empty<TalkLine>();

        private readonly Random _rng;
        private readonly HashSet<string> _used = new HashSet<string>();
        private int _partySize;

        public PartyTalk(Random rng)
        {
            _rng = rng;
        }

        /// <summary>방에 들어섰거나 전투를 마치고 다시 걷기 시작할 때의 대화. 말이 없으면 비어 있다.</summary>
        /// <param name="isStart">탐험을 막 시작했는지.</param>
        public IReadOnlyList<TalkLine> EnterRoom(DungeonRoom room, IReadOnlyList<AdventurerData> party, bool isStart)
        {
            var hasLost = party.Count < _partySize;
            _partySize = party.Count;
            if (hasLost) return Say("loss", EventCount, Pick(party));
            if (isStart) return Say("entrance", EventCount, Pick(party));
            if (room.Type == RoomType.FinalBattle) return Say("final", EventCount, Pick(party)); // 마지막 전투의 위치는 처음부터 보인다.
            if (_rng.NextDouble() >= RoomChance) return Silence;

            var line = Silence;
            if (_rng.NextDouble() < ConditionChance) line = SayCondition(party);
            if (line.Count == 0) line = SayAnything(party);
            return line;
        }

        /// <summary>함정을 밟아 맨 앞 용병이 다쳤다.</summary>
        public IReadOnlyList<TalkLine> StepOnTrap(IReadOnlyList<AdventurerData> party) => Say("trap", EventCount, party[0]);

        /// <summary>물건에서 골드를 찾았다.</summary>
        public IReadOnlyList<TalkLine> FindGold(IReadOnlyList<AdventurerData> party) => Say("gold", EventCount, Pick(party));

        /// <summary>다치거나 스트레스가 쌓인 용병이 있으면 그 이야기를 한다.</summary>
        private IReadOnlyList<TalkLine> SayCondition(IReadOnlyList<AdventurerData> party)
        {
            var hurt = party.Where(member => member.health <= member.MaxHealth * HurtRatio).ToList();
            var stressed = party.Where(member => member.stress > GameRules.CalmStress).ToList();
            if (hurt.Count == 0 && stressed.Count == 0) return Silence;
            if (hurt.Count == 0 || stressed.Count > 0 && _rng.Next(2) == 0) return Say("stress", EventCount, Pick(stressed));

            var target = Pick(hurt);
            var others = party.Where(member => member != target).ToList();
            return others.Count == 0 || _rng.Next(2) == 0
                ? Say("hurt", EventCount, target)
                : Say("worry", EventCount, Pick(others), target);
        }

        private IReadOnlyList<TalkLine> SayAnything(IReadOnlyList<AdventurerData> party)
        {
            if (party.Count > 1 && _rng.NextDouble() < PairChance)
            {
                var number = PickUnused("pair", PairCount);
                if (number > 0)
                {
                    var first = Pick(party);
                    var second = Pick(party.Where(member => member != first).ToList());
                    return new[] { new TalkLine(first, $"talk.pair.{number}.a"), new TalkLine(second, $"talk.pair.{number}.b") };
                }
            }

            var speaker = Pick(party);
            var isJobKnown = JobCatalog.GetRole(speaker.displayIdentity?.job) != MercenaryRole.Unknown;
            var line = isJobKnown && _rng.NextDouble() < JobChance ? Say($"job.{speaker.displayIdentity.job}", JobCount, speaker) : Silence;
            return line.Count > 0 ? line : Say("idle", IdleCount, speaker);
        }

        private IReadOnlyList<TalkLine> Say(string topic, int count, AdventurerData speaker, AdventurerData listener = null)
        {
            var number = PickUnused(topic, count);
            return number == 0 ? Silence : new[] { new TalkLine(speaker, $"talk.{topic}.{number}", listener) };
        }

        /// <summary>아직 나오지 않은 대사의 번호 (1부터). 모두 나왔으면 0.</summary>
        private int PickUnused(string topic, int count)
        {
            var numbers = Enumerable.Range(1, count).Where(number => !_used.Contains($"{topic}.{number}")).ToList();
            if (numbers.Count == 0) return 0;
            var picked = Pick(numbers);
            _used.Add($"{topic}.{picked}");
            return picked;
        }

        private T Pick<T>(IReadOnlyList<T> items) => items[_rng.Next(items.Count)];
    }
}
