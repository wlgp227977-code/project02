using System;
using System.Collections.Generic;
using NotMyCompanion.Combat;

namespace NotMyCompanion.Dungeon
{
    public enum DungeonRunState
    {
        /// <summary>옆방으로 이동할 수 있다.</summary>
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
    /// 전투가 있는 방에 들어가면 InBattle이 되고, 전투가 끝나면 FinishBattle로 결과를 알려야 이어진다.
    /// </summary>
    public sealed class DungeonRun
    {
        private DungeonRoom _previous;

        public DungeonMap Map { get; }
        public DungeonRoom Current { get; private set; }
        public DungeonRunState State { get; private set; } = DungeonRunState.Exploring;

        /// <summary>전투를 한 번이라도 끝까지 치렀는지 (승패와 도망을 가리지 않는다). 그래야 탐험 1회로 친다.</summary>
        public bool HasFought { get; private set; }

        public DungeonRun(DungeonMap map)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            Current = map.Entrance;
            Current.IsVisited = true;
        }

        public bool CanMoveTo(DungeonRoom room) => State == DungeonRunState.Exploring && Current.IsNextTo(room);

        /// <summary>옆방으로 이동한다. 적이 있으면 바로 전투가 시작된다 (State가 InBattle이 된다).</summary>
        public void MoveTo(DungeonRoom room)
        {
            if (!CanMoveTo(room)) throw new InvalidOperationException("이동할 수 없는 방입니다.");
            _previous = Current;
            Current = room;
            room.IsVisited = true;
            if (room.HasEnemies) State = DungeonRunState.InBattle;
        }

        /// <summary>치트: 어디에 있든 마지막 전투 방으로 옮겨 전투를 시작한다. 도망치면 원래 있던 방으로 돌아간다.</summary>
        public void JumpToFinalRoom()
        {
            if (State != DungeonRunState.Exploring) throw new InvalidOperationException("탐험 중이 아닙니다.");
            _previous = Current;
            Current = Map.FinalRoom;
            Current.IsVisited = true;
            State = DungeonRunState.InBattle;
        }

        /// <summary>지금 방에 있는 적의 무리. 1열부터 순서대로.</summary>
        public IReadOnlyList<EnemyKind> CurrentEnemies
        {
            get
            {
                if (!Current.HasEnemies) return Array.Empty<EnemyKind>();
                if (Current.Type == RoomType.FinalBattle) return EnemyCatalog.BossGroup;
                return Current.BattleIndex == 0 ? EnemyCatalog.SmallGroup : EnemyCatalog.GuardedGroup;
            }
        }

        /// <summary>
        /// 전투 결과를 반영한다. 이기면 방이 비워지고, 도망치면 직전 방으로 돌아가며 적은 그 방에 남는다.
        /// 적을 모두 쓰러뜨린 뒤 정체를 드러낸 도플갱어에게서 도망쳤으면 방은 비워지고, 마지막 전투였으면 클리어다.
        /// </summary>
        /// <param name="enemiesDefeated">적이 모두 죽었는지. 정체를 드러낸 도플갱어는 적으로 치지 않는다.</param>
        public void FinishBattle(BattleOutcome outcome, bool enemiesDefeated)
        {
            if (State != DungeonRunState.InBattle) throw new InvalidOperationException("전투 중이 아닙니다.");
            switch (outcome)
            {
                case BattleOutcome.Victory:
                    Current.IsCleared = true;
                    State = Current.Type == RoomType.FinalBattle ? DungeonRunState.Cleared : DungeonRunState.Exploring;
                    break;
                case BattleOutcome.Escaped:
                    Current.IsCleared = enemiesDefeated;
                    if (enemiesDefeated && Current.Type == RoomType.FinalBattle)
                    {
                        State = DungeonRunState.Cleared;
                        break;
                    }
                    Current = _previous;
                    State = DungeonRunState.Exploring;
                    break;
                case BattleOutcome.Defeat:
                    State = DungeonRunState.Failed;
                    break;
                default:
                    throw new ArgumentException("아직 끝나지 않은 전투입니다.", nameof(outcome));
            }
            HasFought = true;
        }
    }
}
