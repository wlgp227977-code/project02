using System;
using System.IO;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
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
    /// <summary>
    /// 캠프 건물을 누르면 열리는 창을 만든다. 왼쪽에는 건물을 지키는 인물 그림, 오른쪽에는 내용이 있다.
    /// 훈련소에는 스킬을 강화하는 노드가, 상점에는 장착 아이템의 진열대가 있다. 대장간에는 강화할 장착 아이템의 칸이 있다. 치료소의 내용은 CampSceneBuilder가 만든다.
    /// </summary>
    internal static class CampFacilityBuilder
    {
        /// <summary>용병 목록, 아래쪽 바, 왼쪽 위 날짜를 가리지 않는 크기와 자리.</summary>
        internal static readonly Vector2 WindowSize = new Vector2(1408f, 770f);
        internal static readonly Vector2 WindowPosition = new Vector2(-228f, 118f);

        internal const string HealerArt = "치료소 치료사.png";
        internal const string DungeonMerchantArt = "던전상인.png";
        private const string ArtFolder = "Assets/Imported/Buildings/";

        // 창 가운데 기준
        internal const float KeeperX = -391f;
        private const float KeeperWidth = 600f;
        private const float KeeperTop = 272f; // 왼쪽 위의 아이콘과 이름에 닿지 않는 높이
        private const float ContentLeft = -78f;
        private const float ContentWidth = 746f;
        private const float ContentTop = 295f;
        private const float ContentBottom = -333f;
        private const float ContentX = ContentLeft + ContentWidth / 2f;

        // 가진 장착 아이템의 작은 칸
        internal const int SmallSlotColumns = 4;
        internal const float SmallSlotSize = 72f;
        internal const float SmallSlotGap = 9f;

        // 상점과 대장간: 위쪽의 탭, 그 아래 왼쪽의 칸들과 오른쪽의 상세 설명
        private const float TabHeight = 58f;
        private const float BodyTop = ContentTop - TabHeight - 20f;
        private const float BodyHeight = 477f;
        private const float GridWidth = SmallSlotColumns * SmallSlotSize + (SmallSlotColumns - 1) * SmallSlotGap;
        private const float SideDetailWidth = ContentWidth - GridWidth - 20f;

        private static readonly Color SlotColor = new Color(0.13f, 0.10f, 0.09f);
        private static readonly Color ShelfColor = new Color(0.26f, 0.17f, 0.11f);
        private static readonly Color PlateColor = new Color(0f, 0f, 0f, 0.4f);
        private static readonly Color TitleColor = new Color(0.98f, 0.84f, 0.56f); // 보급품 상점의 제목과 같다
        private static readonly Color HintColor = new Color(0.55f, 0.50f, 0.44f);
        private static readonly Color SlotEdge = new Color(0.72f, 0.52f, 0.24f); // 용병을 놓을 수 있는 칸

        /// <summary>창을 열 수 있는 건물. CampView의 facilityButtons와 facilityWindows가 이 순서다.</summary>
        private static readonly string[] Buildings = { "TrainingGround", "Blacksmith", "Shop" };

        /// <summary>씬을 새로 만들지 않고, 지금 캠프 씬의 치료소 창과 건물 창, 인벤토리 창만 새로 만든다.</summary>
        [MenuItem("Tools/Not my Companion/16. Rebuild Building Windows In Camp Scene")]
        public static string AddToScene()
        {
            var scene = EditorSceneManager.OpenScene(CampSceneBuilder.ScenePath, OpenSceneMode.Single);
            var view = Object.FindAnyObjectByType<CampView>(FindObjectsInactive.Include)
                       ?? throw new InvalidOperationException("캠프 씬에 CampView가 없습니다.");
            var root = (RectTransform)view.transform;

            var oldInfirmary = root.Find("InfirmaryAnchor");
            var index = oldInfirmary.GetSiblingIndex();
            Object.DestroyImmediate(oldInfirmary.gameObject);
            foreach (var building in Buildings)
            {
                var old = root.Find(building + "WindowAnchor");
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }

            var infirmary = CampSceneBuilder.InfirmaryUi(root);
            infirmary.transform.parent.SetSiblingIndex(index);
            B.SetRefs(view, ("infirmary", infirmary));
            Build(root, view, GameObject.Find("Buildings").transform);
            foreach (var building in Buildings) root.Find(building + "WindowAnchor").SetSiblingIndex(++index);

            var oldInventory = root.Find("InventoryWindowAnchor");
            index = oldInventory.GetSiblingIndex();
            Object.DestroyImmediate(oldInventory.gameObject);
            var inventory = CampSceneBuilder.InventoryUi(root);
            inventory.transform.parent.SetSiblingIndex(index);
            B.SetRefs(view, ("inventory", inventory));

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("캠프 씬을 저장하지 못했습니다.");
            return "Rebuilt the building windows in the camp scene.";
        }

        /// <summary>훈련소, 대장간, 상점 창을 만들고, 건물을 누르면 열리게 연결한다.</summary>
        internal static void Build(RectTransform root, CampView view, Transform buildings)
        {
            var windows = new Object[] { TrainingGround(root), Blacksmith(root), Shop(root) };
            var buttons = Array.ConvertAll(Buildings, building => (Object)CampSceneBuilder.Clickable(buildings.Find("Building_" + building)));
            B.SetRefArray(view, "facilityButtons", buttons);
            B.SetRefArray(view, "facilityWindows", windows);
            B.SetRefs(view, ("training", windows[0]), ("blacksmith", windows[1]), ("shop", windows[2]));
        }

        /// <summary>인물 그림. 상반신 그림의 잘린 밑면이 떠 보이지 않게 아래에 선반을 댄다.</summary>
        internal static void Keeper(RectTransform window, string artFile, float bottom)
        {
            Picture("Keeper", window, artFile, new Vector2(KeeperX, bottom), new Vector2(KeeperWidth, KeeperTop - bottom));
            B.Box("KeeperShelf", window, new Vector2(KeeperX, bottom - 4f), new Vector2(KeeperWidth, 12f), ShelfColor);
        }

        /// <summary>밑면의 가운데를 bottom에 두고, 비율을 지키며 maxSize 안에 꽉 차게 그림을 놓는다.</summary>
        internal static Image Picture(string name, RectTransform parent, string artFile, Vector2 bottom, Vector2 maxSize)
        {
            var sprite = BuildingOutlineBaker.ImportSprite(ArtFolder + artFile, false);
            if (sprite == null) throw new InvalidOperationException($"그림이 없습니다: {ArtFolder + artFile}. Assets/Imported 저장소를 먼저 받으세요.");
            var pixels = sprite.rect.size;
            var size = pixels * Mathf.Min(maxSize.x / pixels.x, maxSize.y / pixels.y);
            var image = B.Box(name, parent, bottom, size, Color.white);
            image.rectTransform.pivot = new Vector2(0.5f, 0f);
            image.sprite = sprite;
            return image;
        }

        /// <summary>창 왼쪽 위, 인물 그림 위쪽의 건물 아이콘과 이름. 아이콘은 캠프에서 누른 건물의 그림이다.</summary>
        internal static void Header(RectTransform window, string building, string buildingArtFile)
        {
            const float size = 84f;
            const float iconRoom = 80f;
            var left = -WindowSize.x / 2f + 20f;
            var y = WindowSize.y / 2f - 14f - size / 2f;
            B.Box("TitlePlate", window, new Vector2(left + 220f, y), new Vector2(440f, size), PlateColor);
            var frame = Slot("TitleIcon", window, new Vector2(left + size / 2f, y), Vector2.one * size);

            var (pixels, content) = Content(ArtFolder + buildingArtFile);
            // 작아도 알아보게 칸을 꽉 채우고, 넘치는 양옆은 자른다.
            var scale = iconRoom / Mathf.Min(content.width, content.height);
            var area = B.NewRect("Area", frame);
            area.sizeDelta = Vector2.one * iconRoom;
            area.gameObject.AddComponent<RectMask2D>();
            var icon = B.Box("Icon", area, (pixels / 2f - content.center) * scale, pixels * scale, Color.white);
            icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + buildingArtFile);

            var title = Label("Title", window, new Vector2(left + size + 20f + 160f, y), new Vector2(320f, size), 40f, TitleColor);
            title.alignment = TextAlignmentOptions.Left;
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            SceneText.Set(title, "camp.building." + building);
        }

        /// <summary>그림의 크기와, 투명한 여백을 뺀 부분 (픽셀, 왼쪽 아래부터).</summary>
        private static (Vector2 size, Rect content) Content(string path)
        {
            var source = new Texture2D(2, 2);
            source.LoadImage(File.ReadAllBytes(path));
            var pixels = source.GetPixels32();
            int width = source.width, height = source.height;
            Object.DestroyImmediate(source);
            int left = width, right = 0, bottom = height, top = 0;
            for (var i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a < 128) continue;
                left = Mathf.Min(left, i % width);
                right = Mathf.Max(right, i % width + 1);
                bottom = Mathf.Min(bottom, i / width);
                top = Mathf.Max(top, i / width + 1);
            }

            return (new Vector2(width, height), Rect.MinMaxRect(left, bottom, right, top));
        }

        private static T Window<T>(RectTransform root, string building, string buildingArtFile, string artFile) where T : CampWindow
        {
            var window = CampSceneBuilder.WindowUi<T>(root, building + "Window", WindowSize, null, WindowPosition);
            var box = (RectTransform)window.transform;
            Header(box, building, buildingArtFile);
            Keeper(box, artFile, ContentBottom);
            return window;
        }

        /// <summary>위쪽에 용병을 끌어다 놓는 칸, 왼쪽에 스킬 설명, 오른쪽에 스킬마다 한 줄로 이어진 강화 노드.</summary>
        private static TrainingPanel TrainingGround(RectTransform root)
        {
            const float slotSize = 104f;
            const float bodyTop = ContentTop - slotSize - 14f;
            const float detailWidth = 262f;
            const float skillWidth = 150f;
            const float nodeSize = 56f;
            const float link = 24f;
            const float rowHeight = (bodyTop - ContentBottom) / SkillCatalog.SkillsPerJob;
            var window = Window<TrainingPanel>(root, "TrainingGround", "training_ground.png", "훈련소허수아비.png");
            var box = (RectTransform)window.transform;
            var content = B.StretchRect("Content", box);

            var slotCenter = new Vector2(ContentLeft + slotSize / 2f, ContentTop - slotSize / 2f);
            var slot = Slot("Slot", content, slotCenter, Vector2.one * slotSize);
            var slotEdge = slot.GetComponent<Outline>();
            slotEdge.effectColor = SlotEdge;
            slotEdge.effectDistance = new Vector2(3f, -3f);
            var plus = B.StretchRect("Empty", slot);
            B.Box("Across", plus, Vector2.zero, new Vector2(40f, 6f), HintColor).raycastTarget = false;
            B.Box("Down", plus, Vector2.zero, new Vector2(6f, 40f), HintColor).raycastTarget = false;
            var face = B.StretchRect("Face", slot);
            face.offsetMin = Vector2.one * 4f;
            face.offsetMax = Vector2.one * -4f;
            var name = LeftLabel("Name", content, new Vector2(ContentLeft + slotSize + 20f, ContentTop - 32f), new Vector2(560f, 44f), 34f, TitleColor);
            name.fontStyle = FontStyles.Bold;
            var job = LeftLabel("Job", content, new Vector2(ContentLeft + slotSize + 20f, ContentTop - 74f), new Vector2(560f, 34f), 24f, B.LightText);

            var detail = Slot("Detail", content, new Vector2(ContentLeft + detailWidth / 2f, (bodyTop + ContentBottom) / 2f), new Vector2(detailWidth, bodyTop - ContentBottom));
            var skillName = LeftLabel("SkillName", detail, new Vector2(16f - detailWidth / 2f, 227f), new Vector2(detailWidth - 32f, 40f), 28f, TitleColor);
            skillName.fontStyle = FontStyles.Bold;
            skillName.enableAutoSizing = true;
            skillName.fontSizeMin = 18f;
            skillName.fontSizeMax = 28f;
            var level = LeftLabel("Level", detail, new Vector2(16f - detailWidth / 2f, 193f), new Vector2(detailWidth - 32f, 30f), 20f, HintColor);
            var description = LeftLabel("Description", detail, new Vector2(16f - detailWidth / 2f, -42f), new Vector2(detailWidth - 32f, 415f), 22f, B.LightText);
            description.alignment = TextAlignmentOptions.TopLeft;
            description.lineSpacing = 8f;
            description.enableAutoSizing = true;
            description.fontSizeMin = 16f;
            description.fontSizeMax = 22f;

            var skillButtons = new Object[SkillCatalog.SkillsPerJob];
            var skillLabels = new Object[SkillCatalog.SkillsPerJob];
            var costs = new Object[SkillCatalog.SkillsPerJob];
            var nodes = new Object[SkillCatalog.SkillsPerJob * GameRules.MaxSkillUpgrades];
            var marks = new Object[nodes.Length];
            var links = new Object[nodes.Length];
            var right = ContentLeft + ContentWidth;
            var nodesLeft = right - GameRules.MaxSkillUpgrades * (nodeSize + link);
            for (var row = 0; row < SkillCatalog.SkillsPerJob; row++)
            {
                var y = bodyTop - rowHeight * (row + 0.5f) + 12f; // 노드 아래에 비용이 들어간다.
                var skill = B.Button($"Skill{row + 1}", content, new Vector2(nodesLeft - skillWidth / 2f, y), new Vector2(skillWidth, 76f), Color.white, "", B.LightText, 24f);
                Edge(skill.button.image);
                skill.label.margin = new Vector4(8f, 4f, 8f, 4f);
                skill.label.enableAutoSizing = true;
                skill.label.fontSizeMin = 16f;
                skill.label.fontSizeMax = 24f;
                skillButtons[row] = skill.button;
                skillLabels[row] = skill.label;
                for (var step = 0; step < GameRules.MaxSkillUpgrades; step++)
                {
                    var index = row * GameRules.MaxSkillUpgrades + step;
                    var x = nodesLeft + link + nodeSize / 2f + step * (nodeSize + link);
                    links[index] = B.Box($"Link{row + 1}_{step + 1}", content, new Vector2(x - (nodeSize + link) / 2f, y), new Vector2(link, 5f), Color.white);
                    var node = B.Button($"Node{row + 1}_{step + 1}", content, new Vector2(x, y), Vector2.one * nodeSize, Color.white, "", B.LightText, 20f);
                    Object.DestroyImmediate(node.label.gameObject);
                    Edge(node.button.image);
                    // 누를 수 없는 노드의 색은 TrainingPanel이 정한다.
                    var colors = node.button.colors;
                    colors.disabledColor = Color.white;
                    node.button.colors = colors;
                    marks[index] = B.Rotate(B.Box("Mark", node.button.transform, Vector2.zero, Vector2.one * 22f, Color.white), 45f);
                    nodes[index] = node.button;
                }

                costs[row] = CostLabel($"Cost{row + 1}", content, new Vector2(nodesLeft, y - 46f));
            }

            // 칸을 살짝 벗어나 놓아도 되게 창 전체가 받는다.
            window.gameObject.AddComponent<CampDropTarget>().Set(CampDropZone.Training);
            var hint = B.Box("DropHint", content, slotCenter, Vector2.one * slotSize, Color.white);
            hint.raycastTarget = false;
            hint.gameObject.SetActive(false);

            B.SetRefs(window, ("dropHint", hint), ("emptyMark", plus.gameObject), ("faceArea", face),
                ("nameText", name), ("jobText", job), ("skillNameText", skillName), ("levelText", level), ("detailText", description));
            B.SetRefArray(window, "skillButtons", skillButtons);
            B.SetRefArray(window, "skillLabels", skillLabels);
            B.SetRefArray(window, "costTexts", costs);
            B.SetRefArray(window, "nodes", nodes);
            B.SetRefArray(window, "nodeMarks", marks);
            B.SetRefArray(window, "nodeLinks", links);
            return window;
        }

        /// <summary>다음 노드 아래로 옮겨 다니는 비용. 글자 자체를 옮기므로 상자에 넣지 않는다.</summary>
        private static TextMeshProUGUI CostLabel(string name, RectTransform parent, Vector2 position)
        {
            var text = B.Text(name, parent, 20f, TitleColor, TextAlignmentOptions.Center);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            text.rectTransform.sizeDelta = new Vector2(120f, 28f);
            text.rectTransform.anchoredPosition = position;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        /// <param name="left">왼쪽 끝의 가운데.</param>
        private static TextMeshProUGUI LeftLabel(string name, RectTransform parent, Vector2 left, Vector2 size, float fontSize, Color color)
        {
            var text = Label(name, parent, left + new Vector2(size.x / 2f, 0f), size, fontSize, color);
            text.alignment = TextAlignmentOptions.Left;
            return text;
        }

        internal static void Edge(Image image)
        {
            var edge = image.gameObject.AddComponent<Outline>();
            edge.effectColor = CampSceneBuilder.BarEdge;
            edge.effectDistance = new Vector2(2f, -2f);
        }

        /// <summary>위쪽의 탭으로 인벤토리와 장착 중인 아이템을 오간다. 왼쪽에 아이템 칸, 오른쪽에 고른 아이템의 확률과 바뀔 수치가 있다.</summary>
        private static BlacksmithPanel Blacksmith(RectTransform root)
        {
            const float arrowSize = 50f;
            const float pageWidth = 80f;
            var window = Window<BlacksmithPanel>(root, "Blacksmith", "blacksmith.png", "대장장이.png");
            var box = (RectTransform)window.transform;
            var tabs = window.gameObject.AddComponent<PanelTabs>();
            B.SetRefArray(tabs, "tabs", Tab(box, "InventoryTab", 0, "camp.inventory.title"), Tab(box, "EquippedTab", 1, "camp.blacksmith.equipped"));

            var pager = B.NewRect("Pager", box);
            pager.anchoredPosition = new Vector2(ContentLeft + ContentWidth - arrowSize - pageWidth / 2f, ContentTop - TabHeight / 2f);
            var previous = Arrow("Previous", -1f, "<");
            var next = Arrow("Next", 1f, ">");
            var page = CardLabel("Page", pager, 0f, pageWidth, 40f, 26f, B.LightText);

            B.SetRefArray(window, "cards", SmallCards(box, new Vector2(ContentLeft, BodyTop)));
            B.SetRefs(window, ("tabs", tabs), ("detail", SideDetail(box)), ("notice", BottomNotice(box)), ("pager", pager.gameObject),
                ("previousButton", previous), ("nextButton", next), ("pageText", page));
            return window;

            Button Arrow(string name, float side, string mark)
            {
                var arrow = B.Button(name, pager, new Vector2(side * (pageWidth + arrowSize) / 2f, 0f), Vector2.one * arrowSize, B.ButtonColor, "", B.LightText, 28f);
                arrow.label.text = mark;
                return arrow.button;
            }
        }

        /// <summary>창 위쪽의 탭 단추.</summary>
        private static Button Tab(RectTransform window, string name, int index, string key)
        {
            const float width = 200f;
            var tab = B.Button(name, window, new Vector2(ContentLeft + width / 2f + index * (width + 10f), ContentTop - TabHeight / 2f),
                new Vector2(width, TabHeight), Color.white, key, B.LightText, 28f);
            Edge(tab.button.image);
            return tab.button;
        }

        /// <summary>작은 칸들의 오른쪽에 놓는, 가격과 버튼이 있는 상세 설명.</summary>
        private static EquipmentDetail SideDetail(RectTransform page)
            => Detail(page, new Vector2(ContentLeft + ContentWidth - SideDetailWidth / 2f, BodyTop - BodyHeight / 2f), new Vector2(SideDetailWidth, BodyHeight), true);

        private static TextMeshProUGUI BottomNotice(RectTransform page)
            => Label("Notice", page, new Vector2(ContentX, ContentBottom + 24f), new Vector2(ContentWidth, 44f), 24f, B.LightText);

        /// <summary>위쪽의 탭으로 구매와 판매를 오간다. 탭마다 왼쪽에 아이템 칸, 오른쪽에 고른 아이템의 상세 설명이 있다.</summary>
        private static ShopPanel Shop(RectTransform root)
        {
            const int goodsColumns = 2;
            const float goodsGap = 13f;
            var window = Window<ShopPanel>(root, "Shop", "보랏빛 판타지 연금술 상점가.png", "캠프상점주인.png");
            var box = (RectTransform)window.transform;
            var buyPage = B.StretchRect("BuyPage", box);
            var sellPage = B.StretchRect("SellPage", box);
            var tabs = window.gameObject.AddComponent<PanelTabs>();
            B.SetRefArray(tabs, "tabs", Tab(box, "BuyTab", 0, "camp.shop.buy"), Tab(box, "SellTab", 1, "camp.shop.sell"));
            B.SetRefArray(tabs, "pages", buyPage.gameObject, sellPage.gameObject);

            var size = new Vector2((GridWidth - (goodsColumns - 1) * goodsGap) / goodsColumns, 176f);
            var goodsCards = new Object[GameRules.ShopGoodsCount];
            var contents = new Object[goodsCards.Length];
            var prices = new Object[goodsCards.Length];
            for (var i = 0; i < goodsCards.Length; i++)
            {
                var button = CardButton($"Goods{i + 1}", buyPage, new Vector2(ContentLeft + size.x / 2f + i % goodsColumns * (size.x + goodsGap),
                    BodyTop - size.y / 2f - i / goodsColumns * (size.y + goodsGap)), size);
                var content = B.StretchRect("Content", button.transform);
                contents[i] = content.gameObject.AddComponent<CanvasGroup>();
                var rarity = CardLabel("Rarity", content, 70f, size.x, 24f, 18f, B.LightText);
                var name = CardLabel("Name", content, -34f, size.x, 28f, 21f, B.LightText);
                prices[i] = CardLabel("Price", content, -66f, size.x, 28f, 20f, TitleColor);
                goodsCards[i] = Card(button, content, 21f, 1.1f, rarity, name);
            }

            B.SetRefArray(window, "goodsCards", goodsCards);
            B.SetRefArray(window, "contents", contents);
            B.SetRefArray(window, "priceTexts", prices);
            B.SetRefArray(window, "ownedCards", SmallCards(sellPage, new Vector2(ContentLeft, BodyTop)));
            B.SetRefs(window, ("tabs", tabs), ("goodsDetail", SideDetail(buyPage)), ("ownedDetail", SideDetail(sellPage)),
                ("buyNotice", BottomNotice(buyPage)), ("sellNotice", BottomNotice(sellPage)));
            sellPage.gameObject.SetActive(false);
            return window;
        }

        /// <summary>가진 장착 아이템이 모두 들어가는 작은 칸들. 그림만 보인다. 상점의 판매 탭, 대장간, 인벤토리 창, 용병 상세 창에 쓴다.</summary>
        /// <param name="topLeft">첫 칸의 왼쪽 위.</param>
        internal static Object[] SmallCards(RectTransform parent, Vector2 topLeft, float size = SmallSlotSize)
        {
            var step = size + SmallSlotGap;
            var cards = new Object[GameRules.MaxEquipment];
            for (var i = 0; i < cards.Length; i++)
            {
                var position = topLeft + new Vector2(size / 2f + i % SmallSlotColumns * step, -size / 2f - i / SmallSlotColumns * step);
                var button = CardButton($"Slot{i + 1}", parent, position, Vector2.one * size);
                cards[i] = Card(button, button.image.rectTransform, 0f, 0.95f * size / SmallSlotSize, null, null);
            }

            return cards;
        }

        /// <summary>누를 수 있는 장착 아이템 칸의 바탕. 색은 EquipmentCard가 정한다.</summary>
        private static Button CardButton(string name, RectTransform parent, Vector2 position, Vector2 size)
        {
            var (button, label) = B.Button(name, parent, position, size, SlotColor, "", B.LightText, 20f);
            Object.DestroyImmediate(label.gameObject);
            Edge(button.image);
            var colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;
            return button;
        }

        /// <param name="content">그림을 넣을 곳. 칸과 같은 크기다.</param>
        /// <param name="rarity">작은 칸이면 null.</param>
        /// <param name="name">작은 칸이면 null.</param>
        private static EquipmentCard Card(Button button, RectTransform content, float iconY, float iconScale, TMP_Text rarity, TMP_Text name)
        {
            var card = button.gameObject.AddComponent<EquipmentCard>();
            B.SetRefs(card, ("button", button), ("edge", button.GetComponent<Outline>()), ("icon", ItemIcon(content, iconY, iconScale)),
                ("rarityText", rarity), ("nameText", name));
            return card;
        }

        /// <summary>장착 아이템의 그림(가로세로 60)이 들어가는 곳.</summary>
        private static RectTransform ItemIcon(RectTransform parent, float y, float scale)
        {
            var icon = B.NewRect("Icon", parent);
            icon.sizeDelta = Vector2.one * 60f;
            icon.anchoredPosition = new Vector2(0f, y);
            icon.localScale = Vector3.one * scale;
            return icon;
        }

        /// <summary>고른 장착 아이템의 상세 설명. 위에서부터 등급, 그림, 이름, 종류, 효과, 설명이고, 거래할 수 있으면 맨 아래에 가격과 버튼이 있다.</summary>
        /// <param name="hasPrice">canTrade일 때 가격을 보여 줄지. 아니면 버튼만 둔다.</param>
        internal static EquipmentDetail Detail(RectTransform parent, Vector2 position, Vector2 size, bool canTrade, bool hasPrice = true)
        {
            var top = size.y / 2f;
            var box = Slot("Detail", parent, position, size);
            var content = B.StretchRect("Content", box);
            var rarity = CardLabel("Rarity", content, top - 26f, size.x, 32f, 24f, B.LightText);
            var icon = ItemIcon(content, top - 88f, 1.4f);
            var name = CardLabel("Name", content, top - 151f, size.x, 42f, 32f, B.LightText);
            name.fontStyle = FontStyles.Bold;
            var kind = CardLabel("Kind", content, top - 183f, size.x, 28f, 20f, HintColor);
            var effect = Label("Effect", content, new Vector2(0f, top - 229f), new Vector2(size.x - 24f, 60f), 24f, B.LightText);
            effect.fontStyle = FontStyles.Bold;
            var description = Label("Description", content, new Vector2(0f, top - 311f), new Vector2(size.x - 48f, 90f), 22f, B.LightText);
            description.alignment = TextAlignmentOptions.Top;
            description.enableAutoSizing = true;
            description.fontSizeMin = 16f;
            description.fontSizeMax = 22f;
            var hint = Label("Hint", box, Vector2.zero, new Vector2(size.x - 48f, 100f), 23f, HintColor);
            SceneText.Set(hint, "equipment.select_hint");

            var detail = box.gameObject.AddComponent<EquipmentDetail>();
            B.SetRefs(detail, ("content", content.gameObject), ("hint", hint.gameObject), ("icon", icon), ("rarityText", rarity),
                ("nameText", name), ("kindText", kind), ("effectText", effect), ("descriptionText", description));
            if (!canTrade) return detail;

            var price = hasPrice ? CardLabel("Price", content, 100f - top, size.x, 36f, 28f, TitleColor) : null;
            var trade = hasPrice
                ? B.Button("TradeButton", content, new Vector2(0f, 46f - top), new Vector2(220f, 60f), B.ButtonColor, "", B.LightText, 28f)
                : B.Button("TradeButton", content, new Vector2(0f, 36f - top), new Vector2(size.x - 40f, 50f), B.ButtonColor, "", B.LightText, 26f);
            if (!hasPrice) // 바꿀 아이템의 이름이 들어가 길어질 수 있다.
            {
                trade.label.enableAutoSizing = true;
                trade.label.fontSizeMin = 16f;
                trade.label.fontSizeMax = 26f;
            }

            B.SetRefs(detail, ("priceText", price), ("tradeButton", trade.button), ("tradeLabel", trade.label));
            return detail;
        }

        /// <summary>용병 상세 창의 장착 아이템 탭. 위에 장착한 칸 4개, 왼쪽 아래에 인벤토리, 오른쪽 아래에 고른 아이템의 설명이 있다.</summary>
        internal static EquipPanel Equip(RectTransform parent, Vector2 position, Vector2 size)
        {
            const float gap = 20f;
            const float slotHeight = 128f;
            const float smallSize = 63f;
            var area = B.Box("Equipment", parent, position, size, Color.clear).rectTransform;
            var kinds = new[] { "weapon", "armor", "trinket", "trinket" };
            var width = (size.x - gap * (kinds.Length - 1)) / kinds.Length;
            var slots = new Object[kinds.Length];
            for (var i = 0; i < kinds.Length; i++)
            {
                var button = CardButton($"Equipped{i + 1}", area, new Vector2((width - size.x) / 2f + i * (width + gap), (size.y - slotHeight) / 2f), new Vector2(width, slotHeight));
                var kind = CardLabel("Kind", button.image.rectTransform, 48f, width, 24f, 18f, HintColor);
                SceneText.Set(kind, "equipment." + kinds[i]);
                var name = CardLabel("Name", button.image.rectTransform, -46f, width, 28f, 20f, B.LightText);
                slots[i] = Card(button, button.image.rectTransform, 2f, 1f, null, name);
            }

            var top = size.y / 2f - slotHeight - 14f;
            var height = size.y - slotHeight - 14f;
            var gridWidth = SmallSlotColumns * smallSize + (SmallSlotColumns - 1) * SmallSlotGap;
            var detailWidth = size.x - gridWidth - gap;
            var owned = SmallCards(area, new Vector2(-size.x / 2f, top), smallSize);
            var detail = Detail(area, new Vector2((size.x - detailWidth) / 2f, top - height / 2f), new Vector2(detailWidth, height), true, false);
            var panel = area.gameObject.AddComponent<EquipPanel>();
            B.SetRefArray(panel, "slots", slots);
            B.SetRefArray(panel, "ownedCards", owned);
            B.SetRefs(panel, ("detail", detail));
            return panel;
        }

        /// <summary>칸 너비에 맞춰 줄어드는 한 줄짜리 글자.</summary>
        private static TextMeshProUGUI CardLabel(string name, RectTransform parent, float y, float width, float height, float fontSize, Color color)
        {
            var text = B.Text(name, parent, fontSize, color, TextAlignmentOptions.Center);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            text.rectTransform.sizeDelta = new Vector2(width - 12f, height);
            text.rectTransform.anchoredPosition = new Vector2(0f, y);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMin = 12f;
            text.fontSizeMax = fontSize;
            return text;
        }

        private static RectTransform Slot(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var slot = B.Box(name, parent, position, size, SlotColor);
            Edge(slot);
            return slot.rectTransform;
        }

        private static TextMeshProUGUI Label(string name, RectTransform parent, Vector2 position, Vector2 size, float fontSize, Color color)
            => B.Text("Text", B.Box(name, parent, position, size, Color.clear).rectTransform, fontSize, color, TextAlignmentOptions.Center);
    }
}
