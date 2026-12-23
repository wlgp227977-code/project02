using NotMyCompanion.Dungeon;
using NotMyCompanion.UI;
using UnityEngine;
using UnityEngine.UI;
using B = NotMyCompanion.EditorTools.M1SceneBuilder;

namespace NotMyCompanion.EditorTools
{
    /// <summary>탐험 화면의 지도 패널을 만든다. 방의 위치와 길은 실행할 때 DungeonMapView가 정한다.</summary>
    internal static class DungeonMapUiBuilder
    {
        public const float Width = 490f;

        private static readonly Vector2 RoomSize = new Vector2(98f, 58f);
        private static readonly Color BackColor = new Color(0.045f, 0.035f, 0.055f);
        private static readonly Color EdgeColor = new Color(0.35f, 0.24f, 0.15f);

        /// <param name="bottomPanel">화면 아래 조작 패널. 지도는 그 오른쪽 끝에 붙는다.</param>
        /// <param name="screen">탐험 화면 전체. 왼쪽 위에 나가기 버튼을 둔다.</param>
        public static DungeonMapView Build(RectTransform bottomPanel, RectTransform screen)
        {
            var panel = B.Stretch("Map", bottomPanel, BackColor).rectTransform;
            panel.anchorMin = new Vector2(1f, 0f);
            panel.pivot = new Vector2(1f, 0.5f);
            panel.offsetMin = new Vector2(-Width, 0f);
            panel.offsetMax = new Vector2(0f, -6f); // 패널 위쪽 테두리 아래
            var content = panel.gameObject.AddComponent<CanvasGroup>();
            var edge = B.Stretch("Edge", panel, EdgeColor).rectTransform;
            edge.anchorMax = new Vector2(0f, 1f);
            edge.sizeDelta = new Vector2(6f, 0f);

            var center = B.AnchorPoint("Center", panel, new Vector2(0.5f, 0.5f));
            var paths = B.NewRect("Paths", center);
            var rooms = B.NewRect("Rooms", center);
            var buttons = new Object[DungeonMap.RoomCount];
            var labels = new Object[DungeonMap.RoomCount];
            var frames = new Object[DungeonMap.RoomCount];
            for (var i = 0; i < DungeonMap.RoomCount; i++)
            {
                var room = B.Button($"Room{i + 1}", rooms, Vector2.zero, RoomSize, Color.white, "?", B.LightText, 20);
                // 갈 수 없는 방도 흐려지지 않게 한다. 갈 수 있는지는 테두리로 보여 준다.
                var colors = room.button.colors;
                colors.disabledColor = Color.white;
                room.button.colors = colors;
                buttons[i] = room.button;
                labels[i] = room.label;
                frames[i] = B.Stretch("Frame", room.button.transform, Color.clear);
            }

            var topLeft = B.AnchorPoint("TopLeftAnchor", screen, new Vector2(0f, 1f));
            var leave = B.Button("LeaveButton", topLeft, new Vector2(190, -60), new Vector2(300, 68), B.ButtonColor, "Leave Dungeon", B.LightText, 30);

            var view = panel.gameObject.AddComponent<DungeonMapView>();
            B.SetRefs(view, ("content", content), ("pathArea", paths), ("leaveButton", leave.button));
            B.SetRefArray(view, "roomButtons", buttons);
            B.SetRefArray(view, "roomLabels", labels);
            B.SetRefArray(view, "roomFrames", frames);
            return view;
        }
    }
}
