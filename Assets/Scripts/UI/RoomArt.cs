using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>가로로 긴 방의 임시 그림: 기둥, 횃불, 바닥 줄눈, 들어온 문과 나가는 문. 배경 그림이 생기면 바꾼다.</summary>
    public static class RoomArt
    {
        private const float PillarSpacing = 4f;
        private const float TileSpacing = 1.6f;
        private const float WallTop = 8f; // 세로로 긴 화면에서도 위쪽이 비지 않는 높이
        private const float FloorDepth = 7f;
        private const float EndWallWidth = 12f; // 가로로 아주 긴 화면에서도 방의 끝이 비지 않는 폭
        private const float DoorWidth = 1.7f;
        private const float DoorHeight = 2.1f;

        // 횃불이 가득 찼을 때의 색. 꺼져 가면 StageLight가 어둡게 덮으므로, 여기서 너무 어두우면 어두워지는 것이 보이지 않는다.
        public static readonly Color WallColor = new Color(0.12f, 0.09f, 0.165f);
        public static readonly Color FloorColor = new Color(0.175f, 0.13f, 0.225f);
        private static readonly Color PillarColor = new Color(0.23f, 0.18f, 0.31f);
        private static readonly Color PillarEdge = new Color(0.30f, 0.24f, 0.39f);
        private static readonly Color TileColor = new Color(0.125f, 0.09f, 0.165f);
        private static readonly Color EndWallColor = new Color(0.06f, 0.045f, 0.085f);
        private static readonly Color FrameColor = new Color(0.40f, 0.31f, 0.27f);
        private static readonly Color HoleColor = new Color(0.012f, 0.008f, 0.02f);
        private static readonly Color FlameColor = new Color(1f, 0.70f, 0.30f);
        private static readonly Color LightColor = new Color(1f, 0.55f, 0.20f, 0.16f);

        /// <param name="entranceX">들어온 문의 가운데. 방의 왼쪽 끝이다.</param>
        /// <param name="exitX">나가는 문의 가운데. 방의 오른쪽 끝이다.</param>
        /// <param name="firstOrder">그리는 순서의 시작. 이 값부터 5개를 쓴다.</param>
        public static Transform Create(Transform parent, float entranceX, float exitX, float floorY, int firstOrder)
        {
            var room = new GameObject("Room").transform;
            room.SetParent(parent, false);

            for (var x = entranceX; x <= exitX + 0.1f; x += TileSpacing)
                Box("Tile", x, floorY - FloorDepth, 0.05f, FloorDepth, TileColor, firstOrder);
            Box("FloorEdge", (entranceX + exitX) * 0.5f, floorY - 0.08f, exitX - entranceX, 0.08f, PillarEdge, firstOrder + 1);

            for (var x = entranceX + PillarSpacing * 0.5f; x < exitX - 1.5f; x += PillarSpacing)
            {
                Box("Pillar", x, floorY, 0.8f, WallTop, PillarColor, firstOrder);
                Box("PillarBase", x, floorY, 1.1f, 0.3f, PillarEdge, firstOrder + 1);
                var torchX = x + PillarSpacing * 0.5f;
                if (torchX > exitX - 1.5f) continue;
                Box("Torch", torchX, floorY + 2.4f, 0.1f, 0.45f, FrameColor, firstOrder + 1);
                Shape("Light", PlaceholderSprites.Glow, torchX, floorY + 2.95f, 3.4f, 3.4f, LightColor, firstOrder + 2);
                Shape("Flame", PlaceholderSprites.Circle, torchX, floorY + 2.95f, 0.18f, 0.3f, FlameColor, firstOrder + 3);
            }

            Box("EndWall", entranceX - DoorWidth * 0.5f - 0.3f - EndWallWidth * 0.5f, floorY - FloorDepth, EndWallWidth, FloorDepth + WallTop, EndWallColor, firstOrder + 4);
            Box("EndWall", exitX + DoorWidth * 0.5f + 0.3f + EndWallWidth * 0.5f, floorY - FloorDepth, EndWallWidth, FloorDepth + WallTop, EndWallColor, firstOrder + 4);
            Door(entranceX);
            Door(exitX);
            Shape("DoorLight", PlaceholderSprites.Glow, exitX, floorY + 1.6f, 5f, 5f, LightColor, firstOrder);
            return room;

            void Door(float x)
            {
                const float frame = 0.18f;
                Shape("DoorFrame", PlaceholderSprites.Circle, x, floorY + DoorHeight, DoorWidth + frame * 2f, DoorWidth + frame * 2f, FrameColor, firstOrder + 1);
                Box("DoorFrame", x, floorY, DoorWidth + frame * 2f, DoorHeight, FrameColor, firstOrder + 1);
                Shape("DoorHole", PlaceholderSprites.Circle, x, floorY + DoorHeight, DoorWidth, DoorWidth, HoleColor, firstOrder + 2);
                Box("DoorHole", x, floorY, DoorWidth, DoorHeight, HoleColor, firstOrder + 3);
            }

            void Box(string name, float x, float bottom, float width, float height, Color color, int order)
                => Shape(name, PlaceholderSprites.Square, x, bottom + height * 0.5f, width, height, color, order);

            void Shape(string name, Sprite sprite, float x, float y, float width, float height, Color color, int order)
                => WorldSprite.Create(name, room, sprite, new Vector2(x, y) * BattleStage.PixelsPerUnit,
                    new Vector2(width, height) * BattleStage.PixelsPerUnit, color, order);
        }
    }
}
