using System;
using System.Collections.Generic;
using System.Linq;

namespace NotMyCompanion.Dungeon
{
    /// <summary>던전 하나의 지도와 그것을 만드는 규칙 (docs/dungeon-structure.md 2·3장, 임시값).</summary>
    public sealed class DungeonMap
    {
        public const int Columns = 4;
        public const int Rows = 3;
        public const int RoomCount = 6;
        public const int BattleCount = 2;

        /// <summary>입구에서 마지막 전투까지 가장 짧은 길의 최소 이동 횟수. 입구를 넣어 이만큼의 방을 지나야 마지막 전투에 닿는다.</summary>
        public const int MinFinalDistance = 4;

        private readonly List<DungeonRoom> _rooms;

        public IReadOnlyList<DungeonRoom> Rooms => _rooms;
        public DungeonRoom Entrance { get; private set; }
        public DungeonRoom FinalRoom { get; private set; }

        private DungeonMap(List<DungeonRoom> rooms) => _rooms = rooms;

        /// <summary>새 지도를 만든다. 마지막 전투가 너무 가깝거나 싸우지 않고 갈 수 있으면 처음부터 다시 만든다.</summary>
        public static DungeonMap Create(Random rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            while (true)
            {
                var map = new DungeonMap(PlaceRooms(rng));
                if (map.TryAssignTypes(rng)) return map;
            }
        }

        public IEnumerable<DungeonRoom> NeighborsOf(DungeonRoom room) => _rooms.Where(room.IsNextTo);

        /// <summary>한 방에서 각 방까지 가장 짧은 길의 이동 횟수.</summary>
        public Dictionary<DungeonRoom, int> DistancesFrom(DungeonRoom start)
        {
            var distances = new Dictionary<DungeonRoom, int> { { start, 0 } };
            var queue = new Queue<DungeonRoom>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var room = queue.Dequeue();
                foreach (var next in NeighborsOf(room))
                {
                    if (distances.ContainsKey(next)) continue;
                    distances.Add(next, distances[room] + 1);
                    queue.Enqueue(next);
                }
            }

            return distances;
        }

        /// <summary>한 칸에서 시작해 이미 놓인 방에 붙은 빈칸을 하나씩 더한다. 그래서 외딴 방이 생기지 않는다.</summary>
        private static List<DungeonRoom> PlaceRooms(Random rng)
        {
            var cells = new List<DungeonRoom>();
            for (var column = 0; column < Columns; column++)
            for (var row = 0; row < Rows; row++)
                cells.Add(new DungeonRoom(column, row));

            var rooms = new List<DungeonRoom>();
            Take(Pick(cells, rng));
            while (rooms.Count < RoomCount)
                Take(Pick(cells.Where(cell => rooms.Any(cell.IsNextTo)).ToList(), rng));
            return rooms;

            void Take(DungeonRoom cell)
            {
                cells.Remove(cell);
                rooms.Add(cell);
            }
        }

        private bool TryAssignTypes(Random rng)
        {
            var fewest = _rooms.Min(room => NeighborsOf(room).Count());
            Entrance = Pick(_rooms.Where(room => NeighborsOf(room).Count() == fewest).ToList(), rng);

            var distances = DistancesFrom(Entrance);
            var farthest = distances.Values.Max();
            if (farthest < MinFinalDistance) return false;
            FinalRoom = Pick(_rooms.Where(room => distances[room] == farthest).ToList(), rng);

            Entrance.Type = RoomType.Entrance;
            FinalRoom.Type = RoomType.FinalBattle;
            var rest = _rooms.Where(room => room != Entrance && room != FinalRoom).ToList();
            for (var i = 0; i < BattleCount; i++)
            {
                var room = Pick(rest, rng);
                room.Type = RoomType.Battle;
                room.BattleIndex = i;
                rest.Remove(room);
            }

            if (CanReachFinalWithoutBattle()) return false;

            // 입구에는 언제나 상자가 있다. 마지막 전투 방에는 놓지 않는다.
            Entrance.Curio = Curio.Create(CurioKind.Chest, rng);
            foreach (var room in _rooms.Where(room => room != Entrance && room != FinalRoom))
                if (rng.NextDouble() < (room.Type == RoomType.Empty ? Curio.EmptyRoomChance : Curio.BattleRoomChance)) room.Curio = Curio.Create(rng);

            // 함정으로 방의 종류를 짐작할 수 없게 모든 방의 확률이 같다.
            foreach (var room in _rooms)
                if (rng.NextDouble() < Trap.RoomChance) room.Trap = Trap.Create(rng);

            return true;
        }

        /// <summary>일반 전투를 한 번도 하지 않고 마지막 전투까지 가는 길이 있는지.</summary>
        private bool CanReachFinalWithoutBattle()
        {
            var reached = new HashSet<DungeonRoom> { Entrance };
            var queue = new Queue<DungeonRoom>(reached);
            while (queue.Count > 0)
                foreach (var next in NeighborsOf(queue.Dequeue()))
                    if (next.Type != RoomType.Battle && reached.Add(next)) queue.Enqueue(next);
            return reached.Contains(FinalRoom);
        }

        private static DungeonRoom Pick(List<DungeonRoom> rooms, Random rng) => rooms[rng.Next(rooms.Count)];
    }
}
