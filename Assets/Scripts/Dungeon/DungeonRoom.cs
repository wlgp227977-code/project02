namespace NotMyCompanion.Dungeon
{
    public enum RoomType
    {
        /// <summary>시작하는 방. 전투가 없다.</summary>
        Entrance,
        Empty,
        Battle,

        /// <summary>마지막 전투. 이기면 스테이지 클리어.</summary>
        FinalBattle,
    }

    /// <summary>지도의 방 하나. 바둑판의 상하좌우로 붙은 방끼리 이어져 있다.</summary>
    public sealed class DungeonRoom
    {
        /// <summary>바둑판의 칸 (0부터). 열은 왼쪽부터, 행은 아래부터 센다.</summary>
        public readonly int Column;
        public readonly int Row;

        public RoomType Type { get; internal set; }

        /// <summary>일반 전투 방 중 몇 번째인지 (0부터). 나오는 무리를 정한다. 다른 방이면 0.</summary>
        public int BattleIndex { get; internal set; }

        /// <summary>내용을 겪어 본 적이 있는지. 들어가서 적을 만나거나 끝까지 걸어야 참이 된다.</summary>
        public bool IsVisited { get; internal set; }

        /// <summary>적을 모두 쓰러뜨려 비워졌는지.</summary>
        public bool IsCleared { get; internal set; }

        /// <summary>길 한가운데에 놓인 조사할 물건. 없으면 null.</summary>
        public Curio Curio { get; internal set; }

        /// <summary>길바닥에 놓인 함정. 없으면 null.</summary>
        public Trap Trap { get; internal set; }

        public bool HasEnemies => !IsCleared && (Type == RoomType.Battle || Type == RoomType.FinalBattle);

        /// <summary>플레이어가 이 방의 내용을 아는지. 마지막 전투의 위치는 처음부터 보인다.</summary>
        public bool IsKnown => IsVisited || Type == RoomType.FinalBattle;

        internal DungeonRoom(int column, int row)
        {
            Column = column;
            Row = row;
            Type = RoomType.Empty;
        }

        public bool IsNextTo(DungeonRoom other)
        {
            var columns = System.Math.Abs(Column - other.Column);
            var rows = System.Math.Abs(Row - other.Row);
            return columns + rows == 1;
        }
    }
}
