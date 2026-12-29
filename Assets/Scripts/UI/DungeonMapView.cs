using System;
using System.Linq;
using NotMyCompanion.Core;
using NotMyCompanion.Dungeon;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 탐험 화면 오른쪽 아래의 지도. 탭으로 인벤토리(InventoryView)와 번갈아 본다. 방과 이어진 길, 지금 있는 방을 보여 준다.
    /// 이어진 옆방을 누르면 onRoomChosen으로 알리고, 이동과 전투는 DungeonView가 처리한다.
    /// </summary>
    public class DungeonMapView : MonoBehaviour
    {
        private const float ColumnSpacing = 156f;
        private const float RowSpacing = 98f;
        private const float EdgeMargin = 4f; // 가로로 긴 지도와 패널 끝 사이의 최소 간격
        private const float PathThickness = 8f;

        [Tooltip("첫 번째가 지도다")]
        [SerializeField] private PanelTabs tabs;
        [SerializeField] private CanvasGroup content;
        [Tooltip("방 사이의 길을 그리는 곳. 방보다 뒤에 있어야 한다")]
        [SerializeField] private RectTransform pathArea;
        [Tooltip("StageCatalog.MaxRoomCount개. 방이 적은 스테이지에서는 남는 것을 숨긴다")]
        [SerializeField] private Button[] roomButtons = new Button[0];
        [SerializeField] private TMP_Text[] roomLabels = new TMP_Text[0];
        [SerializeField] private Image[] roomFrames = new Image[0];
        [SerializeField] private Button leaveButton;

        private static readonly Color UnknownColor = new Color(0.14f, 0.12f, 0.18f);
        private static readonly Color SafeColor = new Color(0.28f, 0.24f, 0.33f);
        private static readonly Color EnemyColor = new Color(0.42f, 0.14f, 0.13f);
        private static readonly Color CurrentFrame = new Color(1f, 0.78f, 0.36f);
        private static readonly Color ReachableFrame = new Color(0.62f, 0.55f, 0.72f);
        private static readonly Color PathColor = new Color(0.22f, 0.18f, 0.27f);

        private DungeonRun _run;
        private Action<DungeonRoom> _onRoomChosen;
        private Action _onLeave;

        private void Awake()
        {
            for (var i = 0; i < roomButtons.Length; i++)
            {
                var index = i;
                roomButtons[i].onClick.AddListener(() => _onRoomChosen?.Invoke(_run.Map.Rooms[index]));
                // 임시 도형은 씬에 저장되지 않아 실행할 때 넣는다.
                roomButtons[i].image.sprite = PlaceholderSprites.Rounded;
                roomButtons[i].image.type = Image.Type.Sliced;
                roomFrames[i].sprite = PlaceholderSprites.RoundedFrame;
                roomFrames[i].type = Image.Type.Sliced;
            }

            leaveButton.onClick.AddListener(() => _onLeave?.Invoke());
        }

        private void OnEnable() => GameSettings.LanguageChanged += ShowLabels;

        private void OnDisable() => GameSettings.LanguageChanged -= ShowLabels;

        /// <summary>새 탐험의 지도를 그린다.</summary>
        public void Show(DungeonRun run, Action<DungeonRoom> onRoomChosen, Action onLeave)
        {
            _run = run;
            _onRoomChosen = onRoomChosen;
            _onLeave = onLeave;
            tabs.Open(0);
            PlaceRooms();
            Refresh();
        }

        /// <summary>인벤토리를 보고 있었어도 지도를 편다.</summary>
        public void OpenMap() => tabs.Open(0);

        /// <summary>화면이 바뀌는 동안과 전투 중에는 키보드로도 누를 수 없게 끈다.</summary>
        public void SetInput(bool enabled)
        {
            content.interactable = enabled;
            leaveButton.interactable = enabled;
        }

        /// <summary>방의 상태를 다시 그린다. 나가기 버튼은 전투 중이 아닐 때만 보인다.</summary>
        public void Refresh()
        {
            for (var i = 0; i < _run.Map.Rooms.Count; i++)
            {
                var room = _run.Map.Rooms[i];
                var isCurrent = room == _run.Current;
                var reachable = _run.CanMoveTo(room);
                roomButtons[i].interactable = reachable;
                roomButtons[i].image.color = !room.IsKnown ? UnknownColor : room.HasEnemies ? EnemyColor : SafeColor;
                roomFrames[i].color = isCurrent ? CurrentFrame : reachable ? ReachableFrame : Color.clear;
            }

            ShowLabels();
            leaveButton.gameObject.SetActive(_run.IsPeaceful);
        }

        private void ShowLabels()
        {
            if (_run == null) return;
            for (var i = 0; i < _run.Map.Rooms.Count; i++) roomLabels[i].text = Describe(_run.Map.Rooms[i]);
        }

        private static string Describe(DungeonRoom room)
        {
            if (!room.IsKnown) return "?";
            switch (room.Type)
            {
                case RoomType.Entrance: return GameText.Get("dungeon.map.entrance");
                case RoomType.Battle: return GameText.Get(room.IsCleared ? "dungeon.map.cleared" : "dungeon.map.enemies");
                case RoomType.FinalBattle: return GameText.Get("dungeon.map.final");
                default: return GameText.Get("dungeon.map.empty");
            }
        }

        /// <summary>방을 바둑판 위치에 놓고 이어진 방 사이에 길을 그린다. 지도 전체가 패널 가운데에 온다.</summary>
        private void PlaceRooms()
        {
            foreach (Transform path in pathArea) Destroy(path.gameObject);

            var rooms = _run.Map.Rooms;
            for (var i = 0; i < roomButtons.Length; i++) roomButtons[i].gameObject.SetActive(i < rooms.Count);
            var center = new Vector2(
                (rooms.Min(r => r.Column) + rooms.Max(r => r.Column)) * 0.5f,
                (rooms.Min(r => r.Row) + rooms.Max(r => r.Row)) * 0.5f);
            // 화면이 좁으면 가로로 긴 지도가 패널을 넘지 않게 방의 간격을 줄인다.
            var columns = Mathf.Max(1, rooms.Max(r => r.Column) - rooms.Min(r => r.Column));
            var roomWidth = ((RectTransform)roomButtons[0].transform).rect.width;
            var spacing = Mathf.Min(ColumnSpacing, (((RectTransform)content.transform).rect.width - EdgeMargin * 2f - roomWidth) / columns);
            Vector2 PositionOf(DungeonRoom room)
                => new Vector2((room.Column - center.x) * spacing, (room.Row - center.y) * RowSpacing);

            for (var i = 0; i < rooms.Count; i++)
            {
                var from = PositionOf(rooms[i]);
                ((RectTransform)roomButtons[i].transform).anchoredPosition = from;
                for (var j = i + 1; j < rooms.Count; j++)
                    if (rooms[i].IsNextTo(rooms[j])) DrawPath(from, PositionOf(rooms[j]));
            }
        }

        private void DrawPath(Vector2 from, Vector2 to)
        {
            var path = new GameObject("Path", typeof(RectTransform)).GetComponent<RectTransform>();
            path.SetParent(pathArea, false);
            path.anchoredPosition = (from + to) * 0.5f;
            path.sizeDelta = new Vector2(Mathf.Abs(from.x - to.x) + PathThickness, Mathf.Abs(from.y - to.y) + PathThickness);
            var image = path.gameObject.AddComponent<Image>();
            image.color = PathColor;
            image.raycastTarget = false;
        }
    }
}
