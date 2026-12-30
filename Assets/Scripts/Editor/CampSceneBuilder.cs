using System;
using System.Collections.Generic;
using System.IO;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using NotMyCompanion.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using B = NotMyCompanion.EditorTools.M1SceneBuilder;

namespace NotMyCompanion.EditorTools
{
    /// <summary>
    /// 캠프 씬(거점 화면)을 에디터 API로 생성한다.
    /// 배경과 건물은 UI 뒤의 월드(CampStage)에 SpriteRenderer로 놓고, 조작 UI만 캔버스에 둔다.
    /// </summary>
    public static class CampSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Camp.unity";

        internal const float BarHeight = 200f; // 던전 화면의 파티 구성 바
        private const float CampBarHeight = 140f;
        private const float BarArtMarginTop = 330f; // 바 그림(2172x724)에서 대리석 위아래의 투명한 여백
        private const float BarArtMarginBottom = 279f;
        private const string NightIconPath = "Assets/UI/night_icon.png";
        private const string NightIconOutlinePath = "Assets/UI/night_icon_outline.png";
        private const string InventoryIconOutlinePath = "Assets/UI/inventory_icon_outline.png";
        private const string QuestIconOutlinePath = "Assets/UI/quest_icon_outline.png";
        private const float IconButtonSize = 84f;
        private const float IconButtonSpacing = 116f; // 아래쪽 바의 오른쪽 끝부터 왼쪽으로 놓는다.
        private static readonly Vector2 BuildingsOrigin = new Vector2(0f, 90f); // 화면 아래 가운데에서. 배경 그림의 땅에 맞춘다
        private const string BuildingArtFolder = "Assets/Imported/Buildings/";
        private const string UiImageFolder = "Assets/Imported/UI Image/";
        private const string BackgroundArtPath = "Assets/Imported/Backgrounds/camp_background.png";
        private static readonly Vector2 NameplateSize = new Vector2(360f, 78.75f); // 배너 그림은 모두 1024x224

        private const string OutlineName = "Outline";
        private const string NameplateName = "Nameplate";
        private const string BuildingPrefix = "Building_";

        // 월드에 그리는 순서. 건물은 놓은 차례대로 2씩 커진다 (외곽선, 그림).
        private const int BackgroundOrder = 0;
        private const int ShadowOrder = 1;
        private const int FirstBuildingOrder = 10;
        private const int NameplateOrder = 100; // 앞 건물에 가리지 않게 맨 위에 그린다.

        private static readonly Color AmbientColor = new Color(0.163f, 0.1054f, 0.217f);
        private static readonly Color FireLight = new Color(1f, 0.55f, 0.22f);
        private static readonly Color BarColor = new Color(0.09f, 0.07f, 0.06f);
        internal static readonly Color BarEdge = new Color(0.35f, 0.24f, 0.15f);
        private static readonly Color NameplateTextColor = new Color(0.77f, 0.73f, 0.83f); // 배너 그림에 쓰인 글자색
        private static readonly Color PlateColor = new Color(0.08f, 0.06f, 0.05f, 0.85f);
        internal static readonly Color RosterBackColor = new Color(0.10f, 0.08f, 0.07f, 0.45f); // 뒤의 마을이 비쳐 보이는 반투명

        [MenuItem("Tools/Not my Companion/3. Build Camp Scene")]
        public static string Build()
        {
            if (!File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
                throw new InvalidOperationException("TMP Essentials가 없습니다. 먼저 'Import TMP Essentials'를 실행하세요.");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);

            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            B.AssignProjectUiActions(eventSystemGo.AddComponent<InputSystemUIInputModule>());

            // 배경과 건물은 월드에서 2D 라이트를 받고, 조작 UI는 그 위에 빛의 영향 없이 덮는다.
            Camp2DLighting.UseRenderer2D(camera);
            cameraGo.AddComponent<Physics2DRaycaster>(); // 건물의 Collider2D를 누를 수 있게 한다.

            var canvas = NewCanvas("Canvas");
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var canvasGo = canvas.gameObject;
            var root = (RectTransform)canvasGo.transform;

            // --- 배경 그림: 건물과 같은 화면 아래 가운데 기준이라 화면 비율이 달라져도 건물과 어긋나지 않는다 ---
            var stage = new GameObject("CampStage").AddComponent<CampStage>();
            var town = Group("Town", stage.transform, Vector2.zero);
            town.localPosition = new Vector3(0f, -5.4f, 0f); // 1920x1080의 아래쪽 끝. 실행하면 CampStage가 화면에 맞춘다.
            B.SetRefs(stage, ("view", camera), ("canvas", root), ("town", town));
            camera.orthographicSize = 5.4f;
            Picture("Background", town, BuildingOutlineBaker.ImportSprite(BackgroundArtPath, false),
                new Vector2(0, 540), new Vector2(1920, 1080), BackgroundOrder, true);
            Camp2DLighting.Ambient(town, AmbientColor, 0.8f);

            // --- 마을 건물: 가운데 모닥불을 둘러싸고 앞뒤로 겹쳐 모아 놓는다 ---
            // 좌표는 화면 아래 가운데 기준. 오른쪽 용병 목록(폭 430)을 피해 x는 520보다 왼쪽에 둔다.
            var buildings = Group("Buildings", town, BuildingsOrigin);
            // 먼저 놓은 건물이 뒤에 그려진다. 던전 → 훈련소 → 대장간 → 상점은 오른쪽 아래로 계단처럼 이어지고, 왼쪽은 치료소 앞에 모집 천막이 겹친다.
            var dungeonBuilding = ArtBuilding(buildings, "Building_Dungeon", "어둠 속 고딕 던전 입구.png", "DungeonOutline.png", new Vector2(-151, 714), 600f, new Vector2(4, 215), "banner_dungeon.png");
            ArtBuilding(buildings, "Building_TrainingGround", "training_ground.png", "TrainingGroundOutline.png", new Vector2(116, 608), 380f, new Vector2(-10, 162), "banner_training_ground.png");
            var infirmaryBuilding = ArtBuilding(buildings, "Building_Infirmary", "치료소.png", "InfirmaryOutline.png", new Vector2(-484, 617), 500f, new Vector2(65, 207), "banner_infirmary.png");
            ArtBuilding(buildings, "Building_Blacksmith", "blacksmith.png", "BlacksmithOutline.png", new Vector2(229, 464), 420f, new Vector2(0, 170), "banner_blacksmith.png");
            ArtBuilding(buildings, "Building_Shop", "보랏빛 판타지 연금술 상점가.png", "ShopOutline.png", new Vector2(298, 344), 540f, new Vector2(74, 212), "banner_shop.png");
            var dungeonButton = Clickable(dungeonBuilding);
            var infirmaryButton = Clickable(infirmaryBuilding);
            var tent = Tent(buildings, new Vector2(-660, 415));
            Campfire(buildings, new Vector2(-200, 319));
            AddShadows(buildings);

            // --- 왼쪽 위 현판 ---
            var topLeft = B.AnchorPoint("TopLeftAnchor", root, new Vector2(0f, 1f));
            var plate = B.Box("CampPlate", topLeft, new Vector2(230, -56), new Vector2(400, 76), PlateColor);
            var title = B.Text("Title", plate.rectTransform, 38, B.LightText, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold; // 글자는 날짜와 함께 CampView가 쓴다.

            // --- 오른쪽 보유 용병 목록 ---
            var (roster, rosterHeader, content, empty) = B.RosterPanel(root, CampBarHeight, RosterBackColor,
                "camp.roster_empty");

            // 치료소의 용병을 목록으로 끌어 놓으면 거기서 빠진다.
            var dropHighlight = RosterDropArea(roster);

            // --- 치료소 창 (상세 창보다 뒤에 그린다) ---
            var infirmary = InfirmaryUi(root);

            // --- 훈련소, 대장간, 상점 창 ---
            var view = canvasGo.AddComponent<CampView>();
            CampFacilityBuilder.Build(root, view, buildings);

            // --- 인벤토리와 할 일 ---
            var inventory = InventoryUi(root);
            var quests = QuestUi(root);

            // --- 용병 상세 ---
            var detail = DetailUi(root, true);

            // --- 아래쪽 바: 왼쪽에 골드, 오른쪽에 아이콘 버튼 ---
            var bar = BottomBar(root, CampBarHeight, BottomBarArt());
            var barLeft = B.AnchorPoint("LeftAnchor", bar, new Vector2(0f, 0.5f));
            // 그림(1536x1024)에서 코인 더미는 폭 1132라 화면에서는 56이 된다. 왼쪽 여백 70, 글자와의 간격 16.
            var coin = B.Box("Coin", barLeft, new Vector2(98, 1), new Vector2(1536, 1024) * (56f / 1132f), Color.white);
            coin.sprite = BuildingOutlineBaker.ImportSprite(UiImageFolder + "반짝이는 황금 코인 더미 아이콘.png", false);
            var gold = B.Text("GoldText", B.Box("GoldArea", barLeft, new Vector2(272, 0), new Vector2(260, 70), Color.clear).rectTransform,
                24, B.LightText, TextAlignmentOptions.Left);

            var nightButton = IconButtonUi(bar, "NightButton", 0, NightIconPath, NightIconOutlinePath, new Rect(0, 0, 256, 256), "camp.pass_night");
            // 그림(1536x1024)에서 투명한 여백을 뺀, 물건이 그려진 자리.
            var inventoryButton = IconButtonUi(bar, "InventoryButton", 1, UiImageFolder + "나무상자.png", InventoryIconOutlinePath, new Rect(414, 145, 719, 709), "camp.inventory.title");
            var questButton = IconButtonUi(bar, "QuestButton", 2, UiImageFolder + "퀘스트아이콘.png", QuestIconOutlinePath, new Rect(476, 310, 593, 448), "camp.quests.title");

            // --- 탐험 결과 (맨 위에 그린다) ---
            var expeditionResult = ExpeditionResultUi(root);

            // --- 던전 입구 연출 ---
            var dungeonEntrance = DungeonEntranceUi(canvasGo, stage, dungeonBuilding, buildings);

            // --- View 연결 ---
            var so = new SerializedObject(view);
            so.FindProperty("dayText").objectReferenceValue = title;
            so.FindProperty("goldText").objectReferenceValue = gold;
            so.FindProperty("nightButton").objectReferenceValue = nightButton;
            so.FindProperty("nightCurtain").objectReferenceValue = NightCurtainUi();
            so.FindProperty("inventoryButton").objectReferenceValue = inventoryButton;
            so.FindProperty("inventory").objectReferenceValue = inventory;
            so.FindProperty("questButton").objectReferenceValue = questButton;
            so.FindProperty("quests").objectReferenceValue = quests;
            so.FindProperty("recruitButton").objectReferenceValue = tent;
            so.FindProperty("rosterHeader").objectReferenceValue = rosterHeader;
            so.FindProperty("rosterContent").objectReferenceValue = content;
            so.FindProperty("rosterEmptyText").objectReferenceValue = empty;
            so.FindProperty("detail").objectReferenceValue = detail;
            so.FindProperty("dungeonButton").objectReferenceValue = dungeonButton;
            so.FindProperty("dungeonEntrance").objectReferenceValue = dungeonEntrance;
            so.FindProperty("infirmaryButton").objectReferenceValue = infirmaryButton;
            so.FindProperty("infirmary").objectReferenceValue = infirmary;
            so.FindProperty("expeditionResult").objectReferenceValue = expeditionResult;
            so.FindProperty("rosterDropHighlight").objectReferenceValue = dropHighlight;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException($"Failed to save scene {ScenePath}");

            B.SetBuildScenes();
            AssetDatabase.SaveAssets();
            return $"Built {ScenePath}. Build scenes: {string.Join(", ", Array.ConvertAll(EditorBuildSettings.scenes, s => s.path))}";
        }

        /// <summary>용병 세부창. campActions면 해고와 치료소 열기 버튼을 넣는다. 처음에는 닫혀 있다.</summary>
        internal static MercenaryDetailPanel DetailUi(RectTransform root, bool campActions)
        {
            var detailAnchor = B.AnchorPoint("DetailAnchor", root, new Vector2(0.5f, 0f));
            detailAnchor.anchoredPosition = BuildingsOrigin;
            // 왼쪽은 이름·초상화·능력치를 세로 한 줄로, 오른쪽은 탭으로 오가는 스킬과 장착 아이템
            var detail = B.Box("DetailPanel", detailAnchor, Vector2.zero, new Vector2(1140, 760), B.PanelColor);
            detail.rectTransform.pivot = new Vector2(0.5f, 0f); // 자리가 모자라면 아래쪽 가운데를 기준으로 줄어든다 (CampPanelFit)
            detail.rectTransform.anchoredPosition = new Vector2(-72f, 144f);
            detail.raycastTarget = true;
            var detailOutline = detail.gameObject.AddComponent<Outline>();
            detailOutline.effectColor = BarEdge;
            detailOutline.effectDistance = new Vector2(3f, -3f);

            var frame = B.Box("PortraitFrame", detail.rectTransform, new Vector2(-346, 131), new Vector2(400, 330), new Color(0.11f, 0.08f, 0.07f));
            frame.gameObject.AddComponent<RectMask2D>();
            var portraitRect = B.NewRect("Portrait", frame.rectTransform);
            portraitRect.anchorMin = portraitRect.anchorMax = new Vector2(0.5f, 0f);
            portraitRect.pivot = new Vector2(0.5f, 0f);
            portraitRect.sizeDelta = new Vector2(PortraitView.Width, PortraitView.Height);
            portraitRect.localScale = Vector3.one * MercenaryDetailPanel.BareFaceScale; // 무장한 그림은 MercenaryDetailPanel이 키운다.
            portraitRect.anchoredPosition = new Vector2(0f, 330f - PortraitView.Height * MercenaryDetailPanel.BareFaceScale);
            var detailPortrait = portraitRect.gameObject.AddComponent<PortraitView>();
            // 초상화 아래쪽에 겹쳐 두는 맨얼굴 보기 버튼 (기획서 2.2 용병 모습)
            var bareFace = B.Button("BareFaceButton", detail.rectTransform, new Vector2(-346, -2), new Vector2(230, 52), new Color(0.16f, 0.12f, 0.1f, 0.92f), "Bare Face", B.LightText, 26);

            var detailName = B.Text("Name", B.Box("NameArea", detail.rectTransform, new Vector2(-346, 330), new Vector2(400, 56), Color.clear).rectTransform,
                40, B.LightText, TextAlignmentOptions.Left);
            detailName.fontStyle = FontStyles.Bold;
            var detailInfo = B.Text("Info", B.Box("InfoArea", detail.rectTransform, new Vector2(-346, -205), new Vector2(400, 310), Color.clear).rectTransform,
                22, B.LightText, TextAlignmentOptions.TopLeft);
            detailInfo.textWrappingMode = TextWrappingModes.NoWrap;
            detailInfo.lineSpacing = 12f;
            var close = B.CloseArtButton(detail.rectTransform, new Vector2(1098, -40), 50f);
            var skills = SkillsUi(detail.rectTransform);
            var equipment = CampFacilityBuilder.Equip(detail.rectTransform, DetailBodyPosition, DetailBodySize);
            equipment.gameObject.SetActive(false);
            var tabs = detail.gameObject.AddComponent<PanelTabs>();
            B.SetRefArray(tabs, "tabs", Tab(0, "SkillTab", "camp.skills.title"), Tab(1, "EquipmentTab", "member.equipment"));
            B.SetRefArray(tabs, "pages", skills.gameObject, equipment.gameObject);

            var panel = detail.gameObject.AddComponent<MercenaryDetailPanel>();
            B.SetRefs(panel, ("portrait", detailPortrait), ("nameText", detailName), ("infoText", detailInfo), ("closeButton", close),
                ("bareFaceButton", bareFace.button), ("bareFaceLabel", bareFace.label), ("skills", skills), ("equipment", equipment), ("tabs", tabs));
            if (campActions)
            {
                var dismiss = B.Button("DismissButton", detail.rectTransform, new Vector2(451, -326), new Vector2(190, 60), B.RejectColor, "Dismiss", B.LightText, 28);
                var openInfirmary = B.Button("InfirmaryButton", detail.rectTransform, new Vector2(226, -326), new Vector2(240, 60), B.ButtonColor, "camp.detail.open_infirmary", B.LightText, 28);
                openInfirmary.button.gameObject.SetActive(false); // 치료소에 있는 용병일 때 MercenaryDetailPanel이 켠다
                B.SetRefs(panel, ("dismissButton", dismiss.button), ("dismissLabel", dismiss.label), ("infirmaryButton", openInfirmary.button));
            }

            detail.gameObject.SetActive(false); // 용병을 누를 때 연다
            return panel;

            Button Tab(int index, string name, string key)
            {
                const float tabWidth = 210f;
                var x = DetailBodyPosition.x - DetailBodySize.x / 2f + tabWidth / 2f + index * (tabWidth + 10f);
                var tab = B.Button(name, detail.rectTransform, new Vector2(x, 332f), new Vector2(tabWidth, 52f), Color.white, key, B.LightText, 26f).button;
                CampFacilityBuilder.Edge(tab.image);
                return tab;
            }
        }

        // 용병 상세 창에서 탭 아래의 내용이 놓이는 자리
        private static readonly Vector2 DetailBodyPosition = new Vector2(216f, 9f);
        private static readonly Vector2 DetailBodySize = new Vector2(660f, 570f);

        /// <summary>씬을 새로 만들지 않고, 지금 캠프와 던전 씬의 용병 상세 창만 새로 만든다. 끝나면 캠프 씬이 열려 있다.</summary>
        [MenuItem("Tools/Not my Companion/17. Rebuild Mercenary Detail In Camp And Dungeon Scenes")]
        public static string RebuildDetail()
        {
            Rebuild<PartySetupView>(DungeonSceneBuilder.ScenePath, false);
            Rebuild<CampView>(ScenePath, true);
            return "Rebuilt the mercenary detail panels.";

            void Rebuild<T>(string path, bool campActions) where T : MonoBehaviour
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var view = UnityEngine.Object.FindAnyObjectByType<T>(FindObjectsInactive.Include)
                           ?? throw new InvalidOperationException($"{path}에 {typeof(T).Name}가 없습니다.");
                var old = view.transform.Find("DetailAnchor");
                var index = old.GetSiblingIndex();
                UnityEngine.Object.DestroyImmediate(old.gameObject);
                var detail = DetailUi((RectTransform)view.transform, campActions);
                detail.transform.parent.SetSiblingIndex(index);
                B.SetRefs(view, ("detail", detail));
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException($"{path}를 저장하지 못했습니다.");
            }
        }

        /// <summary>목록을 끌어 놓을 수 있는 곳으로 만들고, 놓을 수 있을 때 켜는 표시를 돌려준다.</summary>
        internal static GameObject RosterDropArea(RectTransform roster)
        {
            roster.gameObject.AddComponent<CampDropTarget>().Set(CampDropZone.Roster);
            var highlight = B.Stretch("DropHighlight", roster, new Color(0.85f, 0.66f, 0.25f, 0.16f));
            var label = B.Text("Label", highlight.rectTransform, 28, B.LightText, TextAlignmentOptions.Bottom, 0f, 24f);
            SceneText.Set(label, "camp.drop_to_camp");
            return highlight.gameObject;
        }

        /// <summary>화면 아래쪽을 가로지르는 바. 그림(BottomBarArt)을 주지 않으면 단색으로 그린다.</summary>
        internal static RectTransform BottomBar(RectTransform root, float height, Sprite art = null)
        {
            var bar = B.NewRect("BottomBar", root);
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.sizeDelta = new Vector2(0f, height);
            var barImage = B.AddImage(bar.gameObject, art ? Color.clear : BarColor);
            barImage.raycastTarget = true;
            if (art)
            {
                // 그림 위아래의 투명한 여백을 바 밖으로 내보내 대리석 부분이 바를 꼭 채우게 한다.
                var artImage = B.Stretch("Art", bar, Color.white);
                artImage.sprite = art;
                artImage.type = Image.Type.Sliced;
                artImage.rectTransform.offsetMin = new Vector2(0f, -BarArtMarginBottom);
                artImage.rectTransform.offsetMax = new Vector2(0f, BarArtMarginTop);
                return bar;
            }

            var edge = B.NewRect("Edge", bar);
            edge.anchorMin = new Vector2(0f, 1f);
            edge.anchorMax = new Vector2(1f, 1f);
            edge.pivot = new Vector2(0.5f, 1f);
            edge.sizeDelta = new Vector2(0f, 6f);
            B.AddImage(edge.gameObject, BarEdge);
            return bar;
        }

        /// <summary>아래쪽 바에 놓는 글 없는 버튼. 가리키면 외곽선과 이름이 나타난다 (IconButton).</summary>
        /// <param name="index">오른쪽 끝에서 몇 번째인지 (0부터).</param>
        /// <param name="content">그림에서 버튼에 꽉 차게 보일 부분 (픽셀, 왼쪽 아래부터).</param>
        private static Button IconButtonUi(RectTransform bar, string name, int index, string iconPath, string outlinePath, Rect content, string nameKey)
        {
            var size = Vector2.one * IconButtonSize;
            var scale = IconButtonSize / Mathf.Max(content.width, content.height);
            var source = new Texture2D(2, 2);
            source.LoadImage(File.ReadAllBytes(iconPath));
            var pixels = new Vector2(source.width, source.height);
            UnityEngine.Object.DestroyImmediate(source);
            var artSize = pixels * scale;
            var artOffset = (pixels / 2f - content.center) * scale;
            var (icon, outline) = BuildingOutlineBaker.Bake(iconPath, outlinePath, artSize);
            var anchor = B.AnchorPoint(name + "Anchor", bar, new Vector2(1f, 0.5f));
            anchor.anchoredPosition = new Vector2(-76f - index * IconButtonSpacing, 0f);
            var area = B.Box(name, anchor, Vector2.zero, size, Color.clear);
            area.raycastTarget = true;

            var highlight = B.StretchRect("Highlight", area.transform);
            B.Box("Outline", highlight, artOffset, artSize + Vector2.one * (BuildingHoverGlow.OutlineMargin * 2f), Color.white).sprite = outline;
            // 오른쪽 끝의 버튼에서도 이름이 화면 밖으로 나가지 않게 왼쪽으로 뻗는다.
            var plate = B.Box("NamePlate", highlight, new Vector2(56f, 104f), new Vector2(230f, 52f), PlateColor);
            plate.rectTransform.pivot = new Vector2(1f, 0.5f);
            SceneText.Set(B.Text("Name", plate.rectTransform, 26, B.LightText, TextAlignmentOptions.Center), nameKey);
            var group = highlight.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            var art = B.Box("Icon", area.transform, artOffset, artSize, Color.white);
            art.sprite = icon;
            var button = area.gameObject.AddComponent<Button>();
            button.targetGraphic = art;
            B.SetRefs(area.gameObject.AddComponent<IconButton>(), ("highlight", group));
            return button;
        }

        /// <summary>캠프에 여는 창의 틀: 배경, 제목, 닫기 버튼.</summary>
        /// <param name="titleKey">위쪽 가운데의 제목. 건물 창처럼 제목을 따로 놓으면 null.</param>
        /// <param name="position">창 아래쪽 가운데의 자리. 건물들의 기준점(BuildingsOrigin)에서 잰다.</param>
        internal static T WindowUi<T>(RectTransform root, string name, Vector2 size, string titleKey, Vector2 position) where T : CampWindow
        {
            var anchor = B.AnchorPoint(name + "Anchor", root, new Vector2(0.5f, 0f));
            anchor.anchoredPosition = BuildingsOrigin;
            var box = B.Box(name, anchor, Vector2.zero, size, B.PanelColor);
            box.rectTransform.pivot = new Vector2(0.5f, 0f); // 자리가 모자라면 아래쪽 가운데를 기준으로 줄어든다 (CampPanelFit)
            box.rectTransform.anchoredPosition = position;
            box.raycastTarget = true;
            var outline = box.gameObject.AddComponent<Outline>();
            outline.effectColor = BarEdge;
            outline.effectDistance = new Vector2(3f, -3f);

            if (titleKey != null)
            {
                var title = TopText("Title", box.rectTransform, 12, 50, 38, B.LightText, TextAlignmentOptions.Center);
                SceneText.Set(title, titleKey);
                title.fontStyle = FontStyles.Bold;
            }

            var close = B.CloseArtButton(box.rectTransform, new Vector2(size.x - 42f, -37f), 50f);

            var window = box.gameObject.AddComponent<T>();
            B.SetRefs(window, ("closeButton", close));
            box.gameObject.SetActive(false);
            return window;
        }

        /// <summary>인벤토리 창. 왼쪽에 가진 장착 아이템의 칸, 오른쪽에 고른 아이템의 상세 설명이 있다.</summary>
        internal static StoragePanel InventoryUi(RectTransform root)
        {
            const float top = 250f;
            const float width = 760f;
            const float detailWidth = 420f;
            const float height = 477f;
            var window = WindowUi<StoragePanel>(root, "InventoryWindow", new Vector2(880f, 690f), "camp.inventory.title", new Vector2(-78f, 144f));
            var box = (RectTransform)window.transform;
            var slots = CampFacilityBuilder.SmallCards(box, new Vector2(-width / 2f, top));
            var detail = CampFacilityBuilder.Detail(box, new Vector2((width - detailWidth) / 2f, top - height / 2f), new Vector2(detailWidth, height), false);
            var empty = B.Text("Empty", B.Box("EmptyArea", box, new Vector2(0f, -285f), new Vector2(800f, 44f), Color.clear).rectTransform,
                26, B.LightText, TextAlignmentOptions.Center);
            SceneText.Set(empty, "camp.inventory.empty");
            B.SetRefArray(window, "slots", slots);
            B.SetRefs(window, ("detail", detail), ("emptyNotice", empty.gameObject));
            return window;
        }

        private static QuestWindow QuestUi(RectTransform root)
        {
            const float rowHeight = 76f;
            const float gap = 12f;
            var window = WindowUi<QuestWindow>(root, "QuestWindow", new Vector2(880f, 640f), "camp.quests.title", new Vector2(-78f, 144f));
            var so = new SerializedObject(window);
            var rows = so.FindProperty("rows");
            var labels = so.FindProperty("labels");
            var progress = so.FindProperty("progress");
            rows.arraySize = labels.arraySize = progress.arraySize = QuestLog.MaxQuests;
            for (var i = 0; i < QuestLog.MaxQuests; i++)
            {
                var row = B.Box($"Quest{i + 1}", window.transform, new Vector2(0f, 195f - i * (rowHeight + gap)), new Vector2(808f, rowHeight), new Color(0f, 0f, 0f, 0.35f));
                var mark = B.Box("Mark", row.transform, new Vector2(-372f, 0f), new Vector2(14f, 14f), BarEdge);
                mark.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
                var label = B.Text("Text", B.Box("Label", row.transform, new Vector2(-40f, 0f), new Vector2(616f, rowHeight), Color.clear).rectTransform,
                    28, B.LightText, TextAlignmentOptions.Left);
                var count = B.Text("Text", B.Box("Progress", row.transform, new Vector2(334f, 0f), new Vector2(108f, rowHeight), Color.clear).rectTransform,
                    28, B.LightText, TextAlignmentOptions.Right);
                rows.GetArrayElementAtIndex(i).objectReferenceValue = row.gameObject;
                labels.GetArrayElementAtIndex(i).objectReferenceValue = label;
                progress.GetArrayElementAtIndex(i).objectReferenceValue = count;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return window;
        }

        /// <summary>하룻밤이 지나는 연출. 조작 UI를 모두 덮는다.</summary>
        private static NightCurtain NightCurtainUi()
        {
            var canvas = NewCanvas("NightCanvas");
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var cover = B.Stretch("Curtain", canvas.transform, Color.black);
            cover.raycastTarget = true;
            var group = cover.gameObject.AddComponent<CanvasGroup>();
            var day = B.Text("Day", cover.rectTransform, 72, B.LightText, TextAlignmentOptions.Center);
            day.fontStyle = FontStyles.Bold;
            cover.gameObject.SetActive(false); // 하룻밤을 보낼 때 NightCurtain이 켠다

            var curtain = canvas.gameObject.AddComponent<NightCurtain>();
            B.SetRefs(curtain, ("curtain", group), ("dayText", day));
            return curtain;
        }

        /// <summary>검은 대리석 바 그림. 높이를 늘려도 테두리와 깎인 모서리가 늘어나지 않게 9-슬라이스로 자른다.</summary>
        private static Sprite BottomBarArt()
        {
            const string path = UiImageFolder + "검은색 대리석 HUD 하단 바.png";
            BuildingOutlineBaker.ImportSprite(path, false);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.maxTextureSize = 4096; // 그림의 폭이 2172
            importer.spriteBorder = new Vector4(30f, BarArtMarginBottom + 26f, 30f, BarArtMarginTop + 26f); // 왼쪽, 아래, 오른쪽, 위
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>월드의 빈 오브젝트. 위치는 UI와 같은 단위로 받는다.</summary>
        private static Transform Group(string name, Transform parent, Vector2 position)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position / BattleStage.PixelsPerUnit;
            return group;
        }

        /// <summary>월드의 그림 한 장. 위치와 크기는 UI와 같은 단위로 받는다.</summary>
        private static SpriteRenderer Picture(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 size, int order, bool lit)
        {
            var picture = WorldSprite.Create(name, parent, sprite, position, size, Color.white, order);
            Camp2DLighting.SetLit(picture, lit);
            return picture;
        }

        /// <summary>던전을 누르면 입구로 확대되는 연출. 화면을 덮는 검은 그림은 조작 UI보다 위의 캔버스에 둔다.</summary>
        private static DungeonEntrance DungeonEntranceUi(GameObject uiCanvas, CampStage stage, SpriteRenderer dungeonArt, Transform buildings)
        {
            var canvas = NewCanvas("TransitionCanvas");
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var blackout = B.Stretch("Blackout", canvas.transform, Color.black);
            blackout.raycastTarget = true;
            blackout.gameObject.SetActive(false); // 던전을 누를 때 DungeonEntrance가 켠다

            // 던전을 뺀 나머지 건물은 던전 그림을 가리지 않게 사라진다. 외곽선과 이름판은 마우스가 벗어나며 스스로 꺼진다.
            var fading = new List<SpriteRenderer>();
            foreach (var art in buildings.GetComponentsInChildren<SpriteRenderer>())
                if (art != dungeonArt && art.name != OutlineName && art.name != NameplateName) fading.Add(art);

            var entrance = canvas.gameObject.AddComponent<DungeonEntrance>();
            B.SetRefs(entrance, ("dungeonArt", dungeonArt), ("stage", stage), ("ui", uiCanvas.AddComponent<CanvasGroup>()), ("blackout", blackout));
            B.SetRefArray(entrance, "fadingArt", fading.ToArray());
            return entrance;
        }

        /// <summary>탐험 결과 화면. 처음에는 닫혀 있다.</summary>
        internal static ExpeditionResultView ExpeditionResultUi(RectTransform root)
        {
            var panel = B.Stretch("ExpeditionResult", root, B.DimColor);
            panel.raycastTarget = true;
            var box = B.Box("Box", panel.rectTransform, Vector2.zero, new Vector2(1040, 860), B.PanelColor);
            var outline = box.gameObject.AddComponent<Outline>();
            outline.effectColor = BarEdge;
            outline.effectDistance = new Vector2(3f, -3f);

            var title = TopText("Title", box.rectTransform, 30, 60, 44, B.LightText, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;

            var body = B.Text("Body", box.rectTransform, 28, B.LightText, TextAlignmentOptions.TopLeft);
            body.rectTransform.anchorMin = new Vector2(0f, 1f);
            body.rectTransform.anchorMax = new Vector2(1f, 1f);
            body.rectTransform.pivot = new Vector2(0.5f, 1f);
            body.rectTransform.offsetMin = new Vector2(60f, -480f);
            body.rectTransform.offsetMax = new Vector2(-60f, -110f);
            body.lineSpacing = 2f;
            body.enableAutoSizing = true; // 습격이 있으면 줄이 많아 아래의 범인 칸과 겹칠 수 있다.
            body.fontSizeMin = 20f;
            body.fontSizeMax = 28f;

            var culprits = B.NewRect("Culprits", box.rectTransform);
            culprits.anchorMin = new Vector2(0f, 1f);
            culprits.anchorMax = new Vector2(1f, 1f);
            culprits.pivot = new Vector2(0.5f, 1f);
            culprits.offsetMin = new Vector2(40f, -730f);
            culprits.offsetMax = new Vector2(-40f, -490f);
            var culpritText = TopText("Text", culprits, 0, 44, 30, B.LightText, TextAlignmentOptions.Top);
            culpritText.textWrappingMode = TextWrappingModes.Normal;
            var faces = B.NewRect("Faces", culprits);
            faces.anchorMin = new Vector2(0f, 1f);
            faces.anchorMax = new Vector2(1f, 1f);
            faces.pivot = new Vector2(0.5f, 1f);
            faces.offsetMin = new Vector2(0f, -180f);
            faces.offsetMax = new Vector2(0f, -60f);

            var dispose = B.Button("DisposeButton", box.rectTransform, new Vector2(0, -360), new Vector2(380, 90), B.RejectColor, "expedition.dispose", B.LightText, 36);
            dispose.label.fontStyle = FontStyles.Bold;
            var confirm = B.Button("ConfirmButton", box.rectTransform, new Vector2(0, -360), new Vector2(380, 90), B.ButtonColor, "common.ok", B.LightText, 36);

            var view = panel.gameObject.AddComponent<ExpeditionResultView>();
            B.SetRefs(view, ("titleText", title), ("bodyText", body), ("culpritArea", faces), ("culpritText", culpritText),
                ("disposeButton", dispose.button), ("confirmButton", confirm.button));
            panel.gameObject.SetActive(false);
            return view;
        }

        /// <summary>치료소 창: 왼쪽에 치료사, 오른쪽에 3칸씩 3줄. 용병 목록과 아래쪽 바를 가리지 않는 자리에 두고, 처음에는 닫혀 있다.</summary>
        internal static InfirmaryPanel InfirmaryUi(RectTransform root)
        {
            const int columns = 3;
            const float columnGap = 28f;
            const float rowGap = 44f;
            const float rightPadding = 36f;
            const float titleHeight = 90f;
            var slotSize = new Vector2(230f, 180f);
            var size = CampFacilityBuilder.WindowSize;
            // 칸은 오른쪽에 붙이고, 왼쪽에는 치료사와 그 아래의 업그레이드 버튼을 둔다.
            var gridLeft = size.x / 2f - rightPadding - columns * slotSize.x - (columns - 1) * columnGap;

            var anchor = B.AnchorPoint("InfirmaryAnchor", root, new Vector2(0.5f, 0f));
            anchor.anchoredPosition = BuildingsOrigin;
            var box = B.Box("InfirmaryPanel", anchor, Vector2.zero, size, B.PanelColor);
            box.rectTransform.pivot = new Vector2(0.5f, 0f); // 자리가 모자라면 아래쪽 가운데를 기준으로 줄어든다 (InfirmaryPanel)
            box.rectTransform.anchoredPosition = CampFacilityBuilder.WindowPosition;
            box.raycastTarget = true;
            var outline = box.gameObject.AddComponent<Outline>();
            outline.effectColor = BarEdge;
            outline.effectDistance = new Vector2(3f, -3f);

            CampFacilityBuilder.Header(box.rectTransform, "Infirmary", "치료소.png");
            var close = B.CloseArtButton(box.rectTransform, new Vector2(size.x - 42f, -37f), 50f);

            var panel = box.gameObject.AddComponent<InfirmaryPanel>();

            // 버튼 아래쪽을 마지막 줄 칸의 아래쪽에 맞춘다.
            const float leftCenter = CampFacilityBuilder.KeeperX;
            CampFacilityBuilder.Keeper(box.rectTransform, CampFacilityBuilder.HealerArt, -210f);
            var openSlots = B.Text("Text", B.Box("OpenSlots", box.rectTransform, new Vector2(leftCenter - 145f, -283f), new Vector2(290f, 44f), Color.clear).rectTransform,
                28, B.LightText, TextAlignmentOptions.Center);
            var upgrade = B.Button("UpgradeButton", box.rectTransform, new Vector2(leftCenter + 145f, -283f), new Vector2(250f, 100f), B.ButtonColor, "Upgrade", B.LightText, 32);
            B.SetRefs(panel, ("closeButton", close), ("openSlotsText", openSlots), ("upgradeButton", upgrade.button), ("upgradeLabel", upgrade.label));
            var so = new SerializedObject(panel);
            var slots = so.FindProperty("slots");
            slots.arraySize = GameRules.InfirmarySlots;
            for (var i = 0; i < GameRules.InfirmarySlots; i++)
            {
                var position = new Vector2(
                    gridLeft + slotSize.x / 2f + i % columns * (slotSize.x + columnGap),
                    size.y / 2f - titleHeight - slotSize.y / 2f - i / columns * (slotSize.y + rowGap));
                slots.GetArrayElementAtIndex(i).objectReferenceValue = InfirmarySlot(box.rectTransform, i + 1, position, slotSize);
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            box.gameObject.SetActive(false);
            return panel;
        }

        /// <summary>용병 상세 창 오른쪽의 스킬 4칸과, 누른 스킬의 설명이 나오는 상자.</summary>
        private static SkillPanel SkillsUi(RectTransform detail)
        {
            const float slotSize = 150f;
            const float gap = 20f;
            var width = DetailBodySize.x;

            var area = B.Box("Skills", detail, DetailBodyPosition, DetailBodySize, Color.clear).rectTransform;

            var panel = area.gameObject.AddComponent<SkillPanel>();
            var so = new SerializedObject(panel);
            var slots = so.FindProperty("slots");
            var labels = so.FindProperty("slotLabels");
            slots.arraySize = labels.arraySize = SkillCatalog.SkillsPerJob;
            for (var i = 0; i < SkillCatalog.SkillsPerJob; i++)
            {
                var x = -width / 2f + slotSize / 2f + i * (slotSize + gap);
                var slot = B.Button($"SkillSlot{i + 1}", area, new Vector2(x, 210), new Vector2(slotSize, slotSize), Color.white, "", B.LightText, 26);
                var outline = slot.button.gameObject.AddComponent<Outline>();
                outline.effectColor = BarEdge;
                outline.effectDistance = new Vector2(2f, -2f);
                slot.label.margin = new Vector4(8f, 8f, 8f, 8f);
                slot.label.enableAutoSizing = true;
                slot.label.fontSizeMin = 18f;
                slot.label.fontSizeMax = 26f;
                slots.GetArrayElementAtIndex(i).objectReferenceValue = slot.button;
                labels.GetArrayElementAtIndex(i).objectReferenceValue = slot.label;
            }

            var box = B.Box("SkillDescription", area, new Vector2(0, -82), new Vector2(width, 394), new Color(0.11f, 0.08f, 0.07f)).rectTransform;
            var skillName = TopText("Name", box, 20, 50, 34, B.LightText, TextAlignmentOptions.Left);
            skillName.margin = new Vector4(16f, 0f, 16f, 0f);
            skillName.fontStyle = FontStyles.Bold;
            var description = B.Text("Description", box, 28, B.LightText, TextAlignmentOptions.TopLeft, 24f);
            description.rectTransform.offsetMax = new Vector2(-24f, -76f);
            FitSkillDescription(description);
            so.FindProperty("nameText").objectReferenceValue = skillName;
            so.FindProperty("descriptionText").objectReferenceValue = description;
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        /// <summary>수치가 많은 스킬도 상자 안에 들어가게 글자를 줄인다.</summary>
        internal static void FitSkillDescription(TMP_Text description)
        {
            description.enableAutoSizing = true;
            description.fontSizeMin = 18f;
            description.fontSizeMax = 26f;
        }

        /// <summary>치료소 한 칸. 끌어 놓기 대상이자 끌기 시작점이고, 누르면 칸 가운데에 빼기 버튼이 나온다.</summary>
        private static InfirmarySlotView InfirmarySlot(RectTransform parent, int slot, Vector2 position, Vector2 size)
        {
            var background = B.Box($"InfirmarySlot{slot}", parent, position, size, Color.white);
            background.raycastTarget = true;
            var rt = background.rectTransform;
            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var outline = background.gameObject.AddComponent<Outline>();
            outline.effectColor = BarEdge;
            outline.effectDistance = new Vector2(2f, -2f);

            background.gameObject.AddComponent<CampDropTarget>().Set(CampDropZone.Infirmary, slot);
            background.gameObject.AddComponent<CampDragItem>();

            var face = B.NewRect("FaceArea", rt);
            face.anchorMin = face.anchorMax = new Vector2(0.5f, 1f);
            face.pivot = new Vector2(0.5f, 1f);
            face.anchoredPosition = new Vector2(0f, -10f);
            face.sizeDelta = new Vector2(96f, 96f);

            var name = TopText("Name", rt, 110, 28, 24, B.LightText, TextAlignmentOptions.Top);
            name.fontStyle = FontStyles.Bold;
            var health = TopText("Health", rt, 138, 24, 20, B.LightText, TextAlignmentOptions.Top);
            var empty = B.Text("Empty", rt, 22, new Color(0.55f, 0.50f, 0.44f), TextAlignmentOptions.Center);
            empty.text = "Empty";

            var view = background.gameObject.AddComponent<InfirmarySlotView>();
            B.SetRefs(view, ("background", background), ("button", button), ("faceArea", face),
                ("nameText", name), ("healthText", health), ("emptyText", empty));
            var so = new SerializedObject(view);
            so.FindProperty("slot").intValue = slot;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        /// <summary>칸 위쪽에서 top만큼 내려온 한 줄 글자.</summary>
        internal static TextMeshProUGUI TopText(string name, RectTransform parent, float top, float height, float size, Color color, TextAlignmentOptions alignment)
        {
            var text = B.Text(name, parent, size, color, alignment);
            var rt = text.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(8f, -top - height);
            rt.offsetMax = new Vector2(-8f, -top);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        /// <summary>모집 천막. 누르면 모집 씬으로 간다.</summary>
        private static Button Tent(Transform parent, Vector2 position)
        {
            var group = Group("Building_RecruitTent", parent, position);
            var tent = BuildingArt(group, "Recruiment tent.png", "RecruitTentOutline.png", new Vector2(0, 65), 520f);

            Nameplate(group, new Vector2(59, 276), "banner_recruitment_tent.png");
            return Clickable(tent);
        }

        /// <summary>건물 그림(BuildingArt)을 누를 수 있게 한다. 누를 수 있다는 표시는 BuildingHoverGlow가 맡는다.</summary>
        private static Button Clickable(SpriteRenderer art) => Clickable(art.transform.parent);

        /// <param name="building">건물 그림의 부모. 이미 누를 수 있으면 그 버튼을 그대로 쓴다.</param>
        internal static Button Clickable(Transform building)
        {
            if (!building.TryGetComponent<Button>(out var button)) button = building.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            return button;
        }

        /// <summary>그림으로 된 건물. 마우스를 올리면 빛나기만 하고, 누를 수 있는 건물은 Clickable을 더한다.</summary>
        private static SpriteRenderer ArtBuilding(Transform parent, string name, string artFile, string outlineFile,
            Vector2 position, float width, Vector2 nameplatePosition, string bannerFile)
        {
            var group = Group(name, parent, position);
            var art = BuildingArt(group, artFile, outlineFile, Vector2.zero, width);
            Nameplate(group, nameplatePosition, bannerFile);
            return art;
        }

        /// <summary>건물 그림을 폭 width로 놓고, 마우스를 올리면 그림 윤곽대로 빛나게 한다. 외곽선 그림은 새로 만든다.</summary>
        private static SpriteRenderer BuildingArt(Transform group, string artFile, string outlineFile, Vector2 position, float width)
        {
            var size = new Vector2(width, width * 1024f / 1536f); // 건물 그림은 모두 1536x1024
            var (sprite, outline) = BuildingOutlineBaker.Bake(BuildingArtFolder + artFile, BuildingArtFolder + outlineFile, size);
            var order = NextBuildingOrder(group);
            var glow = Picture(OutlineName, group, outline, position, size + Vector2.one * (BuildingHoverGlow.OutlineMargin * 2f), order, false);
            glow.color = Color.clear; // 마우스를 올릴 때 BuildingHoverGlow가 켠다.
            var art = Picture("Art", group, sprite, position, size, order + 1, true);
            art.gameObject.AddComponent<PolygonCollider2D>(); // 스프라이트의 윤곽대로 만들어져 투명한 곳은 눌리지 않는다.
            B.SetRefs(group.gameObject.AddComponent<BuildingHoverGlow>(), ("outline", glow));
            return art;
        }

        /// <summary>같은 부모에 먼저 놓은 건물보다 앞에 그리는 순서.</summary>
        private static int NextBuildingOrder(Transform group) => FirstBuildingOrder + group.GetSiblingIndex() * 2;

        /// <summary>
        /// 던전을 뺀 건물과 모닥불 밑에 그림자를 깐다. 앞 건물의 그림자가 뒤 건물을 덮지 않게 모든 건물보다 뒤에 모아 그린다.
        /// 그림자의 모닥불 쪽 가장자리가 불에서 멀어지게 기울어 있으므로, 건물을 모닥불 반대편으로 옮기면 다시 만들어야 한다.
        /// </summary>
        private static void AddShadows(Transform buildings)
        {
            var shadows = Group("Shadows", buildings, Vector2.zero);
            shadows.SetAsFirstSibling();
            var fire = buildings.Find("Campfire").localPosition;
            foreach (var name in new[] { "TrainingGround", "Infirmary", "Blacksmith", "Shop", "RecruitTent" })
            {
                var group = buildings.Find("Building_" + name);
                AddShadow(shadows, group, name, fire.x < group.localPosition.x ? -1 : 1);
            }

            // 돌이 둥글게 놓여 양옆의 밑면이 더 높으므로 땅에 닿은 것으로 보는 범위를 넓힌다.
            AddShadow(shadows, buildings.Find("Campfire"), "Campfire", 0, 0.4f, 0.08f);
        }

        private static void AddShadow(Transform shadows, Transform group, string name, int lightSide, float spread = 1f, float groundTolerance = 0.05f)
        {
            var art = group.Find("Art").GetComponent<SpriteRenderer>();
            var size = (Vector2)art.bounds.size * BattleStage.PixelsPerUnit;
            var position = (Vector2)(group.localPosition + art.transform.localPosition) * BattleStage.PixelsPerUnit;
            var sprite = BuildingShadowBaker.Bake(art.sprite.texture, BuildingArtFolder + name + "Shadow.png", size, lightSide, spread, groundTolerance);
            Picture("Shadow_" + name, shadows, sprite, position, size + Vector2.one * (BuildingShadowBaker.Margin * 2f),
                ShadowOrder + shadows.childCount, false);
        }

        /// <summary>모닥불. 스스로 빛나므로 그림은 라이트를 받지 않고, 주변은 2D 라이트로 밝힌다. 누르거나 빛나는 외곽선은 없다.</summary>
        private static void Campfire(Transform parent, Vector2 position)
        {
            var group = Group("Campfire", parent, position);
            var sprite = BuildingOutlineBaker.ImportSprite(BuildingArtFolder + "campfire.png", true); // 그림자를 만들 때 픽셀을 읽는다
            Picture("Art", group, sprite, new Vector2(25f, 0f), new Vector2(279f, 186f), NextBuildingOrder(group), false);
            Camp2DLighting.Point("FireLight2D", group, FireLight, 7f, 5.94f);
        }

        /// <summary>1920x1080 기준으로 화면에 맞춰 커지는 캔버스.</summary>
        internal static Canvas NewCanvas(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>건물 꼭대기 위의 이름판. 평소에는 안 보이고 외곽선이 빛날 때 함께 나타난다. BuildingArt 다음에 부른다. 영어 이름은 배너 그림에 그려져 있다.</summary>
        private static void Nameplate(Transform parent, Vector2 position, string bannerFile)
        {
            var plate = Picture(NameplateName, parent, BuildingOutlineBaker.ImportSprite(UiImageFolder + bannerFile, false),
                position, NameplateSize, NameplateOrder, false);
            plate.color = Color.clear;
            B.SetRefs(parent.GetComponent<BuildingHoverGlow>(), ("nameplate", plate));
            NameplateLabel(parent);
        }

        /// <summary>영어가 아닐 때 빈 배너 위에 쓰는 이름. 글자는 스트링 테이블의 camp.building.{건물}에 있다.</summary>
        internal static void NameplateLabel(Transform building)
        {
            var label = new GameObject("NameplateLabel", typeof(RectTransform)).AddComponent<TextMeshPro>();
            label.transform.SetParent(building, false);
            label.transform.localPosition = building.Find(NameplateName).localPosition;
            label.rectTransform.sizeDelta = new Vector2(290f, 40f) / BattleStage.PixelsPerUnit; // 배너 그림에서 글자를 쓸 수 있는 넓이
            label.fontSize = 28f * 10f / BattleStage.PixelsPerUnit; // 월드의 TextMeshPro는 글자 크기 10이 1 단위다.
            label.fontStyle = FontStyles.Bold;
            label.color = NameplateTextColor;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.sortingOrder = NameplateOrder + 1;
            SceneText.Set(label, "camp.building." + building.name.Substring(BuildingPrefix.Length));
            label.alpha = 0f; // 마우스를 올릴 때 BuildingHoverGlow가 켠다.
            B.SetRefs(building.GetComponent<BuildingHoverGlow>(), ("nameplateLabel", label),
                ("blankNameplate", BuildingOutlineBaker.ImportSprite(UiImageFolder + "banner_blank.png", false)));
        }
    }
}
