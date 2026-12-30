using System;
using NotMyCompanion.Core;
using NotMyCompanion.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using B = NotMyCompanion.EditorTools.M1SceneBuilder;
using Object = UnityEngine.Object;

namespace NotMyCompanion.EditorTools
{
    /// <summary>탐험 화면에서 지도와 인벤토리를 탭으로 번갈아 보는 패널을 만든다. 전투 중에는 지도 대신 적 정보가 나온다. 방의 위치와 길은 실행할 때 DungeonMapView가 정한다.</summary>
    internal static class DungeonMapUiBuilder
    {
        private const float TabWidth = 96f;
        private const float TabHeight = 148f;

        private const int SlotColumns = 6;
        private const int SlotRows = 2;
        private static readonly Vector2 SlotSize = new Vector2(112f, 136f);
        private static readonly Vector2 SlotSpacing = new Vector2(119f, 143f);

        private static readonly Vector2 RoomSize = new Vector2(122f, 68f);
        private static readonly Color SlotColor = new Color(0.10f, 0.08f, 0.11f);
        private static readonly Color FaintText = new Color(0.70f, 0.64f, 0.55f);
        private static readonly Color HealthColor = new Color(0.93f, 0.42f, 0.34f);
        private static readonly Color BackColor = new Color(0.045f, 0.035f, 0.055f);
        private static readonly Color EdgeColor = new Color(0.35f, 0.24f, 0.15f);

        /// <param name="bottomPanel">화면 아래 조작 패널. 그 오른쪽 절반을 쓰고, 탭은 오른쪽 끝에 위아래로 놓인다.</param>
        /// <param name="screen">탐험 화면 전체. 왼쪽 위에 나가기 버튼을 둔다.</param>
        public static (DungeonMapView map, InventoryView inventory, EnemyPanel enemy) Build(RectTransform bottomPanel, RectTransform screen)
        {
            var panel = B.Stretch("Map", bottomPanel, BackColor).rectTransform;
            panel.anchorMin = new Vector2(0.5f, 0f);
            panel.offsetMax = new Vector2(0f, -6f); // 패널 위쪽 테두리 아래
            var edge = B.Stretch("Edge", panel, EdgeColor).rectTransform;
            edge.anchorMax = new Vector2(0f, 1f);
            edge.sizeDelta = new Vector2(6f, 0f);

            var tabArea = B.AnchorPoint("Tabs", panel, new Vector2(1f, 0.5f));
            Tab("MapTab", tabArea, 1f, "dungeon.tab.map");
            Tab("InventoryTab", tabArea, -1f, "dungeon.tab.inventory");

            var mapPage = Page("MapPage", panel);
            var content = mapPage.gameObject.AddComponent<CanvasGroup>();
            var inventory = BuildInventory(Page("InventoryPage", panel));

            var tabs = panel.gameObject.AddComponent<PanelTabs>();
            var enemy = BuildEnemy(panel);

            var topLeft = B.AnchorPoint("TopLeftAnchor", screen, new Vector2(0f, 1f));
            var leave = B.Button("LeaveButton", topLeft, new Vector2(190, -60), new Vector2(300, 68), B.ButtonColor, "dungeon.leave", B.LightText, 30);

            var view = panel.gameObject.AddComponent<DungeonMapView>();
            B.SetRefs(view, ("tabs", tabs), ("content", content), ("leaveButton", leave.button));
            BuildRooms(mapPage, view);
            return (view, inventory, enemy);
        }

        private static Button Tab(string name, RectTransform tabArea, float side, string key)
            => B.Button(name, tabArea, new Vector2(-TabWidth * 0.5f - 4f, side * (TabHeight + 6f) * 0.5f), new Vector2(TabWidth, TabHeight),
                B.ButtonColor, key, B.LightText, 20).button;

        private static RectTransform Page(string name, RectTransform panel)
        {
            var page = B.StretchRect(name, panel);
            page.offsetMin = new Vector2(6f, 0f);
            page.offsetMax = new Vector2(-TabWidth - 8f, 0f);
            return page;
        }

        /// <summary>씬을 새로 만들지 않고, 지금 던전 씬의 적 정보 탭과 화면만 새로 만든다.</summary>
        [MenuItem("Tools/Not my Companion/23. Rebuild Enemy Panel In Dungeon Scene")]
        public static string RebuildEnemy()
        {
            var scene = EditorSceneManager.OpenScene(DungeonSceneBuilder.ScenePath, OpenSceneMode.Single);
            var battle = Object.FindAnyObjectByType<BattleView>(FindObjectsInactive.Include)
                         ?? throw new InvalidOperationException("던전 씬에 BattleView가 없습니다.");
            var panel = (RectTransform)battle.transform.Find("CommandPanel/Map");
            foreach (var name in new[] { "Tabs/EnemyTab", "EnemyPage" })
            {
                var old = panel.Find(name);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }

            B.SetRefs(battle, ("enemyPanel", BuildEnemy(panel)));
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("던전 씬을 저장하지 못했습니다.");
            return "Rebuilt the enemy panel.";
        }

        /// <summary>
        /// 적 정보 탭과 화면을 만들고 지도, 인벤토리에 이어 세 번째 탭으로 연결한다. 왼쪽은 적의 그림, 오른쪽은 이름, 능력치와 저항, 걸린 효과다.
        /// 4:3 화면에서는 폭이 720쯤이므로 가운데에서 좌우 355 안에 놓는다. 꺼진 채로 돌려준다.
        /// </summary>
        private static EnemyPanel BuildEnemy(RectTransform panel)
        {
            var tabArea = (RectTransform)panel.Find("Tabs");
            var enemyTab = Tab("EnemyTab", tabArea, 1f, "dungeon.tab.enemy");
            var page = Page("EnemyPage", panel);
            page.SetSiblingIndex(panel.Find("InventoryPage").GetSiblingIndex() + 1);

            var center = B.AnchorPoint("Center", page, new Vector2(0.5f, 0.5f));
            var picture = B.Box("Picture", center, new Vector2(-275f, 0f), new Vector2(156f, 284f), SlotColor).rectTransform;
            var name = Line("Name", new Vector2(82f, 113f), new Vector2(538f, 50f), 34f, B.LightText, TextAlignmentOptions.Left);
            name.fontStyle = FontStyles.Bold;
            var rank = Line("Rank", new Vector2(82f, 76f), new Vector2(538f, 32f), 23f, FaintText, TextAlignmentOptions.Left);
            var stats = new Object[]
            {
                Stat("Health", "camp.detail.health", 0, 0, HealthColor), Stat("Attack", "stat.attack", 0, 1, B.LightText), Stat("Speed", "stat.speed", 0, 2, B.LightText),
                Stat("Dodge", "stat.dodge", 1, 0, B.LightText), Stat("Critical", "stat.critical", 1, 1, B.LightText), Stat("Protection", "stat.protection", 1, 2, B.LightText),
                Stat("StunResistance", "stat.stun_resistance", 2, 0, B.LightText), Stat("BleedingResistance", "stat.bleeding_resistance", 2, 1, B.LightText),
                Stat("PoisonResistance", "stat.poison_resistance", 2, 2, B.LightText),
            };
            B.Box("EffectsBack", center, new Vector2(78f, -118f), new Vector2(546f, 48f), SlotColor);
            var effectsLabel = Line("EffectsLabel", new Vector2(-145f, -118f), new Vector2(84f, 32f), 20f, FaintText, TextAlignmentOptions.Left);
            SceneText.Set(effectsLabel, "battle.enemy.effects");
            var effects = Line("Effects", new Vector2(123f, -118f), new Vector2(440f, 34f), 22f, B.LightText, TextAlignmentOptions.Left);

            var tabs = panel.GetComponent<PanelTabs>();
            var mapTab = panel.Find("Tabs/MapTab");
            B.SetRefArray(tabs, "tabs", mapTab.GetComponent<Button>(), panel.Find("Tabs/InventoryTab").GetComponent<Button>(), enemyTab);
            B.SetRefArray(tabs, "pages", panel.Find("MapPage").gameObject, panel.Find("InventoryPage").gameObject, page.gameObject);

            var view = page.gameObject.AddComponent<EnemyPanel>();
            B.SetRefs(view, ("tabs", tabs), ("mapTab", mapTab.gameObject), ("enemyTab", enemyTab.gameObject),
                ("pictureArea", picture), ("nameText", name), ("rankText", rank), ("effectsText", effects));
            B.SetRefArray(view, "statTexts", stats);
            enemyTab.gameObject.SetActive(false);
            page.gameObject.SetActive(false);
            return view;

            TextMeshProUGUI Stat(string objectName, string key, int column, int row, Color color)
            {
                var position = new Vector2(-105f + 183f * column, 30f - 48f * row);
                B.Box(objectName + "Back", center, position, new Vector2(180f, 44f), SlotColor);
                SceneText.Set(Line(objectName + "Label", position + new Vector2(-36f, 0f), new Vector2(92f, 32f), 20f, FaintText, TextAlignmentOptions.Left), key);
                return Line(objectName, position + new Vector2(46f, 0f), new Vector2(76f, 32f), 22f, color, TextAlignmentOptions.Right);
            }

            TextMeshProUGUI Line(string objectName, Vector2 position, Vector2 size, float fontSize, Color color, TextAlignmentOptions alignment)
            {
                var text = BattleUiBuilder.Label(objectName, center, position, size, fontSize, color);
                text.alignment = alignment;
                return text;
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
