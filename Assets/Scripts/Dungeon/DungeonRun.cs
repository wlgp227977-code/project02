using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Combat;
using NotMyCompanion.Core;
using NotMyCompanion.Data;

namespace NotMyCompanion.Dungeon
{
    public enum DungeonRunState
    {
        /// <summary>방을 걷는 중. 적이 있으면 도중에 만나고(MeetEnemies), 없으면 나가는 문에 닿는다(ReachDoor).</summary>
        Walking,

        /// <summary>나가는 문을 지나 옆방을 고를 수 있다.</summary>
        Exploring,

        /// <summary>지금 방의 적과 싸우는 중.</summary>
        InBattle,

        /// <summary>마지막 전투의 적을 모두 쓰러뜨렸다.</summary>
        Cleared,

        /// <summary>파티가 모두 죽었다.</summary>
        Failed,
    }

    /// <summary>
    /// 던전 탐험 한 번의 진행 (docs/dungeon-structure.md 4장). 화면을 모른다.
    /// 방에 들어가면 Walking이고, 적을 만나면 InBattle, 문을 지나면 Exploring이 된다. 전투가 끝나면 FinishBattle로 결과를 알려야 이어진다.
    /// </summary>
    public sealed class DungeonRun
    {
        private DungeonRoom _previous;
        private float _darkSeconds; // 어두운 방에서 스트레스가 오른 뒤 지난 시간

        public DungeonMap Map { get; }
        public DungeonRoom Current { get; private set; }
        public DungeonRunState State { get; private set; } = DungeonRunState.Walking;

        /// <summary>전투를 한 번이라도 끝까지 치렀는지 (승패와 도망을 가리지 않는다). 그래야 탐험 1회로 친다.</summary>
        public bool HasFought { get; private set; }

        /// <summary>파티가 든 불빛.</summary>
        public TorchLight Light { get; }

        /// <summary>가져온 보급품과 탐험하면서 얻은 골드. 탐험이 끝나면 함께 사라진다.</summary>
        public SupplyBag Supplies { get; }

        /// <summary>이 탐험에서 죽거나 떠난 용병과 그들이 장착했던 아이템.</summary>
        public ExpeditionLosses Losses { get; } = new ExpeditionLosses();

        public DungeonRun(DungeonMap map, SupplyBag supplies)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            Light = new TorchLight(map.Stage.TorchBurnSeconds);
            Supplies = supplies ?? throw new ArgumentNullException(nameof(supplies));
            Current = map.Entrance;
            Current.IsVisited = true;
        }

        /// <summary>전투 중이 아니고 탐험이 끝나지 않았는지. 이때는 던전에서 나갈 수 있다.</summary>
        public bool IsPeaceful => State == DungeonRunState.Walking || State == DungeonRunState.Exploring;

        public bool CanMoveTo(DungeonRoom room) => State == DungeonRunState.Exploring && Current.IsNextTo(room);

        /// <summary>옆방의 왼쪽 끝으로 들어간다. 적이 있는지는 걸어 봐야 안다.</summary>
        public void MoveTo(DungeonRoom room)
        {
            if (!CanMoveTo(room)) throw new InvalidOperationException("이동할 수 없는 방입니다.");
            _previous = Current;
            Current = room;
            State = DungeonRunState.Walking;
        }

        /// <summary>걷다가 적을 만나 전투를 시작한다.</summary>
        public void MeetEnemies()
        {
            if (State != DungeonRunState.Walking || !Current.HasEnemies) throw new InvalidOperationException("만날 적이 없습니다.");
            Current.IsVisited = true;
            State = DungeonRunState.InBattle;
        }

        /// <summary>전투가 없는 방에서 seconds초를 보낸다. 어두우면 일정 시간마다 파티의 스트레스가 오르고, 바뀐 용병을 돌려준다.</summary>
        public IReadOnlyList<MemberChange> SpendTime(float seconds, IEnumerable<AdventurerData> party)
        {
            if (!IsPeaceful || !Light.IsDark) return Array.Empty<MemberChange>();
            _darkSeconds += seconds;
            if (_darkSeconds < GameRules.DarkStressSeconds) return Array.Empty<MemberChange>();
            _darkSeconds -= GameRules.DarkStressSeconds;
            return party.Select(MemberChange.Unnerve).Where(change => change.Stress != 0).ToList();
        }

        /// <summary>걷다가 지금 방에 놓인 물건을 조사한다. 체력이나 스트레스가 바뀐 용병을 돌려준다.</summary>
        public IReadOnlyList<MemberChange> InspectCurio(IReadOnlyList<AdventurerData> party, Random rng)
        {
            if (State != DungeonRunState.Walking || Current.Curio == null) throw new InvalidOperationException("조사할 물건이 없습니다.");
            var changes = Current.Curio.Inspect(party, rng, Light.IsDark);
            if (Current.Curio.Effect == CurioEffect.Gold) Supplies.AddGold(Current.Curio.Amount);
            return changes;
        }

        /// <summary>걷다가 해제하지 않은 함정을 밟는다. 체력이나 스트레스가 바뀐 용병을 돌려준다.</summary>
        /// <param name="party">1열부터 순서대로.</param>
        public IReadOnlyList<MemberChange> SpringTrap(IReadOnlyList<AdventurerData> party) => CurrentTrap().Spring(party, Light.IsDark);

        /// <summary>밟기 전에 함정을 해제한다.</summary>
        public void DisarmTrap() => CurrentTrap().Disarm();

        private Trap CurrentTrap()
            => State == DungeonRunState.Walking && Current.Trap != null ? Current.Trap : throw new InvalidOperationException("만날 함정이 없습니다.");

        /// <summary>적이 없는 방을 끝까지 걸어 나가는 문을 지난다. 이제 옆방을 고를 수 있다.</summary>
        public void ReachDoor()
        {
            if (State != DungeonRunState.Walking || Current.HasEnemies) throw new InvalidOperationException("문을 지날 수 없습니다.");
            Current.IsVisited = true;
            State = DungeonRunState.Exploring;
        }

        /// <summary>치트: 어디에 있든 마지막 전투 방으로 옮겨 전투를 시작한다. 도망치면 원래 있던 방으로 돌아간다.</summary>
        public void JumpToFinalRoom()
        {
            if (!IsPeaceful) throw new InvalidOperationException("탐험 중이 아닙니다.");
            _previous = Current;
            Current = Map.FinalRoom;
            Current.IsVisited = true;
            State = DungeonRunState.InBattle;
        }

        /// <summary>치트: 전투가 없는 방에서 파티가 전멸해 탐험에 실패한 것으로 친다.</summary>
        public void FailNow()
        {
            if (!IsPeaceful) throw new InvalidOperationException("탐험 중이 아닙니다.");
            HasFought = true; // 탐험 1회로 친다.
            State = DungeonRunState.Failed;
        }

        /// <summary>지금 방에 있는 적의 무리. 1열부터 순서대로.</summary>
        public IReadOnlyList<EnemyKind> CurrentEnemies
        {
            get
            {
                if (!Current.HasEnemies) return Array.Empty<EnemyKind>();
                return EnemyCatalog.LoadGroup(Current.Type == RoomType.FinalBattle ? Map.Stage.BossGroup : Map.Stage.BattleGroups[Current.BattleIndex]);
            }
        }

        /// <summary>
        /// 전투 결과를 반영한다. 이기면 방이 비워지고, 도망치면 직전 방으로 돌아가며 적은 그 방에 남는다.
        /// 적을 모두 쓰러뜨린 뒤 정체를 드러낸 도플갱어에게서 도망쳤으면 방은 비워지고, 마지막 전투였으면 클리어다.
        /// </summary>
        /// <param name="enemiesDefeated">적이 모두 죽었는지. 정체를 드러낸 도플갱어는 적으로 치지 않는다.</param>
        /// <param name="earnedGold">전투에서 얻은 골드 (Battle.EarnedGold). 인벤토리에 들어간다.</param>
        public void FinishBattle(BattleOutcome outcome, bool enemiesDefeated, int earnedGold)
        {
            if (State != DungeonRunState.InBattle) throw new InvalidOperationException("전투 중이 아닙니다.");
            switch (outcome)
            {
                case BattleOutcome.Victory:
                    Current.IsCleared = true;
                    State = Current.Type == RoomType.FinalBattle ? DungeonRunState.Cleared : DungeonRunState.Walking;
                    break;
                case BattleOutcome.Escaped:
                    Current.IsCleared = enemiesDefeated;
                    if (enemiesDefeated && Current.Type == RoomType.FinalBattle)
                    {
                        State = DungeonRunState.Cleared;
                        break;
                    }
                    Current = _previous;
                    State = DungeonRunState.Walking;
                    break;
                case BattleOutcome.Defeat:
                    State = DungeonRunState.Failed;
                    break;
                default:
                    throw new ArgumentException("아직 끝나지 않은 전투입니다.", nameof(outcome));
            }
            Supplies.AddGold(earnedGold);
            HasFought = true;
        }
    }
}
