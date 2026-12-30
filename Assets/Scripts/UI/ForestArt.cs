using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>가로로 긴 숲길의 임시 그림: 겹겹의 나무, 가지에 걸린 랜턴, 덤불, 들어온 길과 나가는 길. 배경 그림이 생기면 바꾼다.</summary>
    public static class ForestArt
    {
        private const float TreeSpacing = 3.4f;
        private const float FarTreeSpacing = 1.5f;
        private const float TreeTop = 8f; // 세로로 긴 화면에서도 위쪽이 비지 않는 높이
        private const float FloorDepth = 7f;
        private const float ThicketWidth = 12f; // 가로로 아주 긴 화면에서도 숲길의 끝이 비지 않는 폭
        private const float PathWidth = 1.9f;
        private const float PathHeight = 1.9f;
        private const float DoorClearance = 2f; // 드나드는 길을 가리지 않게 비우는 거리
        private const int Seed = 7; // 방마다 같은 숲이 나오게 한다.

        // RoomArt처럼 횃불이 가득 찼을 때의 색이다.
        public static readonly Color BackColor = new Color(0.075f, 0.105f, 0.115f);
        public static readonly Color FloorColor = new Color(0.135f, 0.145f, 0.110f);
        private static readonly Color MistColor = new Color(0.45f, 0.62f, 0.56f, 0.13f);
        private static readonly Color FarTreeColor = new Color(0.100f, 0.135f, 0.140f);
        private static readonly Color FarLeafColor = new Color(0.085f, 0.125f, 0.115f);
        private static readonly Color TrunkColor = new Color(0.175f, 0.135f, 0.150f);
        private static readonly Color TrunkLight = new Color(0.265f, 0.205f, 0.215f);
        private static readonly Color LeafColor = new Color(0.075f, 0.125f, 0.085f);
        private static readonly Color BushColor = new Color(0.115f, 0.185f, 0.115f);
        private static readonly Color GrassColor = new Color(0.215f, 0.255f, 0.140f);
        private static readonly Color DirtColor = new Color(0.105f, 0.105f, 0.085f);
        private static readonly Color ThicketColor = new Color(0.035f, 0.055f, 0.045f);
        private static readonly Color HoleColor = new Color(0.010f, 0.014f, 0.014f);
        private static readonly Color MetalColor = new Color(0.34f, 0.27f, 0.22f);
        private static readonly Color FlameColor = new Color(1f, 0.74f, 0.34f);
        private static readonly Color LightColor = new Color(1f, 0.58f, 0.22f, 0.17f);

        /// <param name="entranceX">들어온 길의 가운데. 숲길의 왼쪽 끝이다.</param>
        /// <param name="exitX">나가는 길의 가운데. 숲길의 오른쪽 끝이다.</param>
        /// <param name="firstOrder">그리는 순서의 시작. 이 값부터 8개를 쓴다.</param>
        public static Transform Create(Transform parent, float entranceX, float exitX, float floorY, int firstOrder)
        {
            var forest = new GameObject("Forest").transform;
            forest.SetParent(parent, false);
            var random = new System.Random(Seed);

            for (var x = entranceX; x <= exitX; x += FarTreeSpacing)
            {
                var width = Between(0.22f, 0.5f);
                Tilt(Box("FarTree", x + Between(-0.4f, 0.4f), floorY - 0.1f, width, TreeTop, FarTreeColor, 0), Between(-3f, 3f));
                Round("FarLeaves", x, floorY + Between(4.6f, 5.6f), Between(2.4f, 3.4f), Between(1.6f, 2.4f), FarLeafColor, 1);
                Round("FarBush", x, floorY, Between(1.2f, 2.2f), Between(0.6f, 1.3f), FarLeafColor, 1);
            }

            for (var x = entranceX; x <= exitX; x += 5f) Glow("Mist", x, floorY + 0.9f, 9f, 3.4f, MistColor, 1);

            // 먼 덤불과 안개가 땅 위로 비치지 않게 가린다.
            Box("Ground", (entranceX + exitX) * 0.5f, floorY - 0.8f, exitX - entranceX + 2f, 0.8f, FloorColor, 2);

            for (var x = entranceX + 0.6f; x < exitX; x += 1.3f)
                Round("Dirt", x, floorY - Between(0.9f, 5f), Between(0.7f, 1.8f), Between(0.08f, 0.16f), DirtColor, 0);
            Box("GrassEdge", (entranceX + exitX) * 0.5f, floorY - 0.07f, exitX - entranceX + 2f, 0.09f, GrassColor, 3);

            for (var x = entranceX + DoorClearance; x < exitX - DoorClearance; x += TreeSpacing)
            {
                Tree(x + Between(-0.3f, 0.3f));
                var lanternX = x + TreeSpacing * 0.5f;
                if (lanternX < exitX - DoorClearance) Lantern(lanternX);
            }

            for (var x = entranceX; x <= exitX; x += 1.7f)
                Round("Leaves", x, floorY + Between(5.4f, 5.9f), Between(2.6f, 3.4f), Between(1.6f, 2.2f), LeafColor, 5);

            Thicket(entranceX, -1f);
            Thicket(exitX, 1f);
            Path(entranceX);
            Path(exitX);
            Glow("PathLight", exitX, floorY + 1.5f, 5f, 5f, LightColor, 2);
            return forest;

            void Tree(float x)
            {
                var width = Between(0.6f, 0.95f);
                var lean = Between(-2.5f, 2.5f);
                Tilt(Box("Trunk", x, floorY - 0.05f, width, TreeTop, TrunkColor, 3), lean);
                Tilt(Box("TrunkLight", x - width * 0.3f, floorY, width * 0.16f, TreeTop, TrunkLight, 4), lean);
                foreach (var side in new[] { -1f, 1f })
                {
                    Tilt(Box("Root", x + side * width * 0.55f, floorY - 0.12f, 0.24f, 0.75f, TrunkColor, 3), side * 48f);
                    Tilt(Box("Branch", x + side * width * 1.05f, floorY + Between(3.2f, 4.2f), 0.15f, 1.5f, TrunkColor, 3), side * -58f);
                }

                var bushX = x + Between(0.7f, 1f) * (random.Next(2) * 2 - 1);
                Round("Bush", bushX, floorY + 0.12f, Between(1f, 1.5f), Between(0.6f, 0.9f), BushColor, 4);
                Round("Bush", bushX + 0.5f, floorY + 0.04f, 0.8f, 0.5f, BushColor, 4);
                for (var i = -1; i <= 1; i++) Tilt(Box("Grass", bushX - 0.9f + i * 0.09f, floorY - 0.03f, 0.05f, 0.34f, GrassColor, 5), i * -20f);
            }

            // 묘지의 횃불처럼 숲길을 밝힌다.
            void Lantern(float x)
            {
                var y = floorY + 2.75f;
                Box("Rope", x, y + 0.2f, 0.03f, 3f, MetalColor, 4);
                Box("Lantern", x, y - 0.24f, 0.32f, 0.46f, MetalColor, 5);
                Round("Flame", x, y - 0.02f, 0.18f, 0.28f, FlameColor, 6);
                Glow("Light", x, y, 3.4f, 3.4f, LightColor, 6);
            }

            // 길이 끝나는 곳은 덤불이 막는다.
            void Thicket(float x, float side)
            {
                var edge = x + side * (PathWidth * 0.5f + 0.35f);
                Box("Thicket", edge + side * ThicketWidth * 0.5f, floorY - FloorDepth, ThicketWidth, FloorDepth + TreeTop, ThicketColor, 7);
                for (var y = floorY + 0.2f; y < floorY + TreeTop; y += 0.8f) Round("ThicketEdge", edge, y, Between(0.7f, 1.2f), 1.1f, ThicketColor, 7);
            }

            // 휘어진 나무와 잎이 둥글게 감싼 어두운 길
            void Path(float x)
            {
                foreach (var side in new[] { -1f, 1f })
                    Tilt(Box("PathTree", x + side * (PathWidth * 0.5f + 0.1f), floorY - 0.05f, 0.34f, PathHeight + 0.4f, TrunkLight, 4), side * 4f);
                for (var angle = 0f; angle <= 180f; angle += 22.5f)
                {
                    var direction = Quaternion.Euler(0f, 0f, angle) * Vector3.right * (PathWidth * 0.5f + 0.12f);
                    Round("PathLeaves", x + direction.x, floorY + PathHeight + direction.y, 0.85f, 0.75f, BushColor, 5);
                }

                Round("PathHole", x, floorY + PathHeight, PathWidth, PathWidth, HoleColor, 6);
                Box("PathHole", x, floorY, PathWidth, PathHeight, HoleColor, 6);
            }

            float Between(float min, float max) => min + (float)random.NextDouble() * (max - min);

            Transform Box(string name, float x, float bottom, float width, float height, Color color, int order)
                => Shape(name, PlaceholderSprites.Square, x, bottom + height * 0.5f, width, height, color, order);

            void Round(string name, float x, float y, float width, float height, Color color, int order)
                => Shape(name, PlaceholderSprites.Circle, x, y, width, height, color, order);

            void Glow(string name, float x, float y, float width, float height, Color color, int order)
                => Shape(name, PlaceholderSprites.Glow, x, y, width, height, color, order);

            Transform Shape(string name, Sprite sprite, float x, float y, float width, float height, Color color, int order)
                => WorldSprite.Create(name, forest, sprite, new Vector2(x, y) * BattleStage.PixelsPerUnit,
                    new Vector2(width, height) * BattleStage.PixelsPerUnit, color, firstOrder + order).transform;
        }

        private static void Tilt(Transform part, float degrees) => part.localRotation = Quaternion.Euler(0f, 0f, degrees);
    }
}
