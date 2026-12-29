using System;
using System.IO;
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
    /// 훈련소, 대장간, 상점은 기능이 아직 없어 빈칸과 안내만 있다. 치료소의 내용은 CampSceneBuilder가 만든다.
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

        private static readonly Color SlotColor = new Color(0.13f, 0.10f, 0.09f);
        private static readonly Color ShelfColor = new Color(0.26f, 0.17f, 0.11f);
        private static readonly Color PlateColor = new Color(0f, 0f, 0f, 0.4f);
        private static readonly Color TitleColor = new Color(0.98f, 0.84f, 0.56f); // 보급품 상점의 제목과 같다
        private static readonly Color HintColor = new Color(0.55f, 0.50f, 0.44f);

        /// <summary>창을 열 수 있는 건물. CampView의 facilityButtons와 facilityWindows가 이 순서다.</summary>
        private static readonly string[] Buildings = { "TrainingGround", "Blacksmith", "Shop" };

        /// <summary>씬을 새로 만들지 않고, 지금 캠프 씬의 치료소 창과 건물 창만 새로 만든다.</summary>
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

        private static CampWindow Window(RectTransform root, string building, string buildingArtFile, string artFile, string noticeKey)
        {
            var window = CampSceneBuilder.WindowUi<CampWindow>(root, building + "Window", WindowSize, null, WindowPosition);
            var box = (RectTransform)window.transform;
            Header(box, building, buildingArtFile);
            Keeper(box, artFile, ContentBottom);
            var notice = Label("Notice", box, new Vector2(ContentX, ContentBottom + 30f), new Vector2(ContentWidth, 60f), 26f, B.LightText);
            SceneText.Set(notice, noticeKey);
            return window;
        }

        /// <summary>훈련할 용병이 들어갈 자리 4개.</summary>
        private static CampWindow TrainingGround(RectTransform root)
        {
            const float gap = 22f;
            var size = new Vector2((ContentWidth - gap) / 2f, 245f);
            var window = Window(root, "TrainingGround", "training_ground.png", "훈련소허수아비.png", "camp.training.notice");
            for (var i = 0; i < 4; i++)
            {
                var seat = Slot($"Seat{i + 1}", window.transform, new Vector2(
                    ContentLeft + size.x / 2f + i % 2 * (size.x + gap),
                    ContentTop - size.y / 2f - i / 2 * (size.y + gap)), size);
                SceneText.Set(Label("Empty", seat, Vector2.zero, size, 26f, HintColor), "camp.infirmary.empty");
            }

            return window;
        }

        /// <summary>장비 종류마다 한 줄씩. 종류는 던전 화면의 장착 아이템 칸과 같다.</summary>
        private static CampWindow Blacksmith(RectTransform root)
        {
            const int columns = 4;
            const float slotSize = 136f;
            const float gap = 14f;
            const float rowStep = 172f;
            var kinds = new[] { "weapon", "armor", "trinket" };
            var window = Window(root, "Blacksmith", "blacksmith.png", "대장장이.png", "camp.blacksmith.notice");
            var right = ContentLeft + ContentWidth;
            for (var row = 0; row < kinds.Length; row++)
            {
                var y = ContentTop - slotSize / 2f - row * rowStep;
                var label = Label("Kind_" + kinds[row], (RectTransform)window.transform, new Vector2(ContentLeft + 75f, y), new Vector2(150f, 60f), 28f, B.LightText);
                label.alignment = TextAlignmentOptions.Left;
                label.fontStyle = FontStyles.Bold;
                SceneText.Set(label, "equipment." + kinds[row]);
                for (var i = 0; i < columns; i++)
                    Slot($"Slot_{kinds[row]}{i + 1}", window.transform,
                        new Vector2(right - slotSize / 2f - (columns - 1 - i) * (slotSize + gap), y), Vector2.one * slotSize);
            }

            return window;
        }

        /// <summary>물건이 놓일 진열대 두 줄.</summary>
        private static CampWindow Shop(RectTransform root)
        {
            const int columns = 4;
            const float gap = 22f;
            const float rowStep = 262f;
            var size = new Vector2((ContentWidth - (columns - 1) * gap) / columns, 210f);
            var window = Window(root, "Shop", "보랏빛 판타지 연금술 상점가.png", "캠프상점주인.png", "camp.shop.notice");
            for (var row = 0; row < 2; row++)
            {
                var y = ContentTop - size.y / 2f - row * rowStep;
                for (var i = 0; i < columns; i++)
                    Slot($"Goods{row * columns + i + 1}", window.transform, new Vector2(ContentLeft + size.x / 2f + i * (size.x + gap), y), size);
                B.Box($"Shelf{row + 1}", window.transform, new Vector2(ContentX, y - size.y / 2f - 12f), new Vector2(ContentWidth, 14f), ShelfColor);
            }

            return window;
        }

        private static RectTransform Slot(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var slot = B.Box(name, parent, position, size, SlotColor);
            var edge = slot.gameObject.AddComponent<Outline>();
            edge.effectColor = CampSceneBuilder.BarEdge;
            edge.effectDistance = new Vector2(2f, -2f);
            return slot.rectTransform;
        }

        private static TextMeshProUGUI Label(string name, RectTransform parent, Vector2 position, Vector2 size, float fontSize, Color color)
            => B.Text("Text", B.Box(name, parent, position, size, Color.clear).rectTransform, fontSize, color, TextAlignmentOptions.Center);
    }
}
