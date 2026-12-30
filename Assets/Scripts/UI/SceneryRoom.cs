using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>가로로 긴 방의 그림: 이어 붙인 벽과 바닥, 들어온 문과 나가는 문.</summary>
    public class SceneryRoom : MonoBehaviour
    {
        private const float PixelsPerUnit = 114f; // 그림의 픽셀 수로 센 월드 1 단위. 작을수록 벽이 크게 보인다.
        private const float FloorDepth = 2.7f; // 그림의 바닥은 얕아서, 조작 창에 가려지는 곳까지 세로로 늘인다.
        private const float SideMargin = 12f; // 가로로 아주 긴 화면에서도 문 너머가 비지 않는 폭
        private const float TileOverlap = 0.01f; // 이어 붙인 자리에 틈이 보이지 않게 한다.
        private const float DoorHeight = 4.2f;
        private const float DoorSink = 0.1f; // 문턱이 바닥에 조금 묻히게 한다.

        private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.8f);

        private Sprite _wall;
        private Sprite _floor;
        private SpriteRenderer _exit;
        private SceneryArtSet.Entry _art;

        /// <param name="art">없으면 빈 방을 만든다.</param>
        /// <param name="entranceX">들어온 문의 가운데. 방의 왼쪽 끝이다.</param>
        /// <param name="exitX">나가는 문의 가운데. 방의 오른쪽 끝이다.</param>
        /// <param name="firstOrder">그리는 순서의 시작. 이 값부터 2개를 쓴다.</param>
        public static SceneryRoom Create(Transform parent, SceneryArtSet.Entry art, float entranceX, float exitX, float floorY, int firstOrder)
        {
            var go = new GameObject("Room");
            go.transform.SetParent(parent, false);
            var room = go.AddComponent<SceneryRoom>();
            if (art != null) room.Build(art, entranceX, exitX, floorY, firstOrder);
            return room;
        }

        private void Build(SceneryArtSet.Entry art, float entranceX, float exitX, float floorY, int firstOrder)
        {
            _art = art;
            var area = art.picture.rect;
            var floorPixels = area.height - art.floorLine;
            _floor = Cut(art.picture, new Rect(area.x, area.y, area.width, floorPixels));
            _wall = Cut(art.picture, new Rect(area.x, area.y + floorPixels, area.width, art.floorLine));

            var width = area.width / PixelsPerUnit;
            var wallHeight = art.floorLine / PixelsPerUnit;
            for (var left = entranceX - SideMargin; left < exitX + SideMargin; left += width)
            {
                var x = left + width * 0.5f;
                Draw("Wall", _wall, x, floorY, width + TileOverlap, wallHeight, firstOrder);
                Draw("Floor", _floor, x, floorY - FloorDepth, width + TileOverlap, FloorDepth, firstOrder);
                // 세로로 긴 화면에서도 위아래가 비지 않게, 뒤집은 그림을 이어 붙인다.
                Draw("WallAbove", _wall, x, floorY + wallHeight - TileOverlap, width + TileOverlap, wallHeight, firstOrder).flipY = true;
                Draw("FloorBelow", _floor, x, floorY - FloorDepth * 2f + TileOverlap, width + TileOverlap, FloorDepth, firstOrder).flipY = true;
            }

            Door("Entrance", entranceX);
            _exit = Door("Exit", exitX);

            SpriteRenderer Door(string label, float x)
            {
                var size = art.closedDoor.rect.size;
                return Draw(label, art.closedDoor, x, floorY - DoorSink, DoorHeight * size.x / size.y, DoorHeight, firstOrder + 1);
            }
        }

        /// <summary>나가는 문을 열거나 닫는다. 두 그림은 크기가 같다.</summary>
        public void SetExitOpen(bool isOpen)
        {
            if (_exit != null) _exit.sprite = isOpen ? _art.openDoor : _art.closedDoor;
        }

        /// <summary>방에 물건 하나를 그림자와 함께 놓는다. 물건은 방과 함께 흐른다.</summary>
        /// <param name="prop">그림이 준비되지 않았으면 null이고, 빈 오브젝트를 만든다.</param>
        /// <param name="order">물건을 그리는 순서. 그림자는 하나 앞의 순서를 쓴다.</param>
        public GameObject Place(string label, SceneryArtSet.Prop prop, float x, float y, int order)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            var picture = go.AddComponent<SpriteRenderer>();
            picture.sortingOrder = order;
            if (prop == null) return go;

            picture.sprite = prop.sprite;
            picture.color = new Color(prop.brightness, prop.brightness, prop.brightness);
            WorldSprite.Create("Shadow", go.transform, PlaceholderSprites.Shadow, prop.shadowCenter * BattleStage.PixelsPerUnit,
                prop.shadowSize * BattleStage.PixelsPerUnit, ShadowColor, order - 1);
            return go;
        }

        private SpriteRenderer Draw(string label, Sprite sprite, float x, float bottom, float width, float height, int order)
            => WorldSprite.Create(label, transform, sprite, new Vector2(x, bottom + height * 0.5f) * BattleStage.PixelsPerUnit,
                new Vector2(width, height) * BattleStage.PixelsPerUnit, Color.white, order);

        private static Sprite Cut(Sprite source, Rect area)
            => Sprite.Create(source.texture, area, Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect);

        private void OnDestroy()
        {
            Destroy(_wall);
            Destroy(_floor);
        }
    }
}
