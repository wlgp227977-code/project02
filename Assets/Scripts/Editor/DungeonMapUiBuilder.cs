using NotMyCompanion.Core;
using NotMyCompanion.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using B = NotMyCompanion.EditorTools.M1SceneBuilder;

namespace NotMyCompanion.EditorTools
{
    /// <summary>탐험 화면에서 지도와 인벤토리를 탭으로 번갈아 보는 패널을 만든다. 방의 위치와 길은 실행할 때 DungeonMapView가 정한다.</summary>
    internal static class DungeonMapUiBuilder
    {
        private const float TabWidth = 96f;
        private const float TabHeight = 148f;

        private const int SlotColumns = 6;
        private const int SlotRows = 2;
        private static readonly Vector2 SlotSize = new Vector2(112f, 136f);
        private static readonly Vector2 SlotSpacing = new Vector2(119f, 143f);

        private static readonly Vector2 RoomSize = new Vector2(122f, 68f);
        private static readonly Color BackColor = new Color(0.045f, 0.035f, 0.055f);
        private static readonly Color EdgeColor = new Color(0.35f, 0.24f, 0.15f);

        /// <param name="bottomPanel">화면 아래 조작 패널. 그 오른쪽 절반을 쓰고, 탭은 오른쪽 끝에 위아래로 놓인다.</param>
        /// <param name="screen">탐험 화면 전체. 왼쪽 위에 나가기 버튼을 둔다.</param>
        public static (DungeonMapView map, InventoryView inventory) Build(RectTransform bottomPanel, RectTransform screen)
        {
            var panel = B.Stretch("Map", bottomPanel, BackColor).rectTransform;
            panel.anchorMin = new Vector2(0.5f, 0f);
            panel.offsetMax = new Vector2(0f, -6f); // 패널 위쪽 테두리 아래
            var edge = B.Stretch("Edge", panel, EdgeColor).rectTransform;
            edge.anchorMax = new Vector2(0f, 1f);
            edge.sizeDelta = new Vector2(6f, 0f);

            var tabArea = B.AnchorPoint("Tabs", panel, new Vector2(1f, 0.5f));
            var mapTab = Tab("MapTab", 1f, "dungeon.tab.map");
            var inventoryTab = Tab("InventoryTab", -1f, "dungeon.tab.inventory");

            var mapPage = Page("MapPage");
            var content = mapPage.gameObject.AddComponent<CanvasGroup>();
            var inventory = BuildInventory(Page("InventoryPage"));

            var tabs = panel.gameObject.AddComponent<PanelTabs>();
            B.SetRefArray(tabs, "tabs", mapTab, inventoryTab);
            B.SetRefArray(tabs, "pages", mapPage.gameObject, inventory.gameObject);

            var topLeft = B.AnchorPoint("TopLeftAnchor", screen, new Vector2(0f, 1f));
            var leave = B.Button("LeaveButton", topLeft, new Vector2(190, -60), new Vector2(300, 68), B.ButtonColor, "dungeon.leave", B.LightText, 30);

            var view = panel.gameObject.AddComponent<DungeonMapView>();
            B.SetRefs(view, ("tabs", tabs), ("content", content), ("leaveButton", leave.button));
            BuildRooms(mapPage, view);
            return (view, inventory);

            Button Tab(string name, float side, string key)
            {
                var tab = B.Button(name, tabArea, new Vector2(-TabWidth * 0.5f - 4f, side * (TabHeight + 6f) * 0.5f), new Vector2(TabWidth, TabHeight),
                    B.ButtonColor, key, B.LightText, 20);
                return tab.button;
            }

            RectTransform Page(string name)
            {
                var page = B.StretchRect(name, panel);
                page.offsetMin = new Vector2(6f, 0f);
                page.offsetMax = new Vector2(-TabWidth - 8f, 0f);
                return page;
            }
        }

        /// <summary>방이 가장 많은 스테이지에 맞춰 방의 버튼을 만들고 지도에 연결한다. 이미 있으면 지우고 새로 만든다.</summary>
        internal static void BuildRooms(RectTransform mapPage, DungeonMapView view)
        {
            var old = mapPage.Find("Center");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var center = B.AnchorPoint("Center", mapPage, new Vector2(0.5f, 0.5f));
            var paths = B.NewRect("Paths", center);
            var rooms = B.NewRect("Rooms", center);
            var buttons = new Object[StageCatalog.MaxRoomCount];
            var labels = new Object[StageCatalog.MaxRoomCount];
            var frames = new Object[StageCatalog.MaxRoomCount];
            for (var i = 0; i < StageCatalog.MaxRoomCount; i++)
            {
                var room = B.Button($"Room{i + 1}", rooms, Vector2.zero, RoomSize, Color.white, "?", B.LightText, 23);
                // 갈 수 없는 방도 흐려지지 않게 한다. 갈 수 있는지는 테두리로 보여 준다.
                var colors = room.button.colors;
                colors.disabledColor = Color.white;
                room.button.colors = colors;
                buttons[i] = room.button;
                labels[i] = room.label;
                frames[i] = B.Stretch("Frame", room.button.transform, Color.clear);
            }

            B.SetRefs(view, ("pathArea", paths));
            B.SetRefArray(view, "roomButtons", buttons);
            B.SetRefArray(view, "roomLabels", labels);
            B.SetRefArray(view, "roomFrames", frames);
        }

        internal static InventoryView BuildInventory(RectTransform page)
        {
            var center = B.AnchorPoint("Slots", page, new Vector2(0.5f, 0.5f));
            const int count = SlotColumns * SlotRows;
            var slots = new Object[count];
            var contents = new Object[count];
            var icons = new Object[count];
            var names = new Object[count];
            var counts = new Object[count];
            for (var i = 0; i < count; i++)
            {
                var position = new Vector2((i % SlotColumns - (SlotColumns - 1) * 0.5f) * SlotSpacing.x, ((SlotRows - 1) * 0.5f - i / SlotColumns) * SlotSpacing.y);
                var image = B.Box($"Slot{i + 1}", center, position, SlotSize, Color.white);
                image.raycastTarget = true; // 빈 칸을 눌러도 걷지 않게 한다.
                var button = image.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                // 쓸 수 없는 것은 칸이 아니라 내용을 흐리게 한다.
                var colors = button.colors;
                colors.disabledColor = Color.white;
                button.colors = colors;

                var content = B.StretchRect("Content", image.rectTransform);
                var group = content.gameObject.AddComponent<CanvasGroup>();
                var icon = B.NewRect("Icon", content);
                icon.anchoredPosition = new Vector2(0f, 6f);
                var name = BattleUiBuilder.Label("Name", content, new Vector2(0f, -50f), new Vector2(SlotSize.x - 8f, 28f), 20, B.LightText);
                var amount = BattleUiBuilder.Label("Count", content, new Vector2(4f, 51f), new Vector2(92f, 28f), 24, B.LightText);
                amount.alignment = TextAlignmentOptions.Right; // 골드는 여러 자리다.
                amount.fontStyle = FontStyles.Bold;
                slots[i] = button;
                contents[i] = group;
                icons[i] = icon;
                names[i] = name;
                counts[i] = amount;
            }

            var view = page.gameObject.AddComponent<InventoryView>();
            B.SetRefArray(view, "slots", slots);
            B.SetRefArray(view, "contents", contents);
            B.SetRefArray(view, "icons", icons);
            B.SetRefArray(view, "nameTexts", names);
            B.SetRefArray(view, "countTexts", counts);
            page.gameObject.SetActive(false);
            return view;
        }
    }
}
