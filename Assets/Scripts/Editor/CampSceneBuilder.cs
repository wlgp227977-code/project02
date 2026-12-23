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
    /// 캠프 씬(게임 시작 화면)을 에디터 API로 생성한다.
    /// 배경과 건물은 UI 뒤의 월드(CampStage)에 SpriteRenderer로 놓고, 조작 UI만 캔버스에 둔다.
    /// </summary>
    public static class CampSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Camp.unity";

        private const float BarHeight = 200f;
        private static readonly Vector2 BuildingsOrigin = new Vector2(0f, BarHeight - 110f); // 화면 아래 가운데에서. 아래쪽 바 위로 올린다
        private const string BuildingArtFolder = "Assets/Imported/Buildings/";
        private const string UiImageFolder = "Assets/Imported/UI Image/";
        private const string BackgroundArtPath = "Assets/Imported/Backgrounds/camp_background.png";
        private static readonly Vector2 NameplateSize = new Vector2(360f, 78.75f); // 배너 그림은 모두 1024x224

        private const string OutlineName = "Outline";
        private const string NameplateName = "Nameplate";

        private const float SlotWidth = 150f;
        private const float SlotHeight = 176f;

        // 월드에 그리는 순서. 건물은 놓은 차례대로 2씩 커진다 (외곽선, 그림).
        private const int BackgroundOrder = 0;
        private const int ShadowOrder = 1;
        private const int FirstBuildingOrder = 10;
        private const int NameplateOrder = 100; // 앞 건물에 가리지 않게 맨 위에 그린다.

        private static readonly Color AmbientColor = new Color(0.163f, 0.1054f, 0.217f);
        private static readonly Color FireLight = new Color(1f, 0.55f, 0.22f);
        private static readonly Color BarColor = new Color(0.09f, 0.07f, 0.06f);
        private static readonly Color BarEdge = new Color(0.35f, 0.24f, 0.15f);
        private static readonly Color PlateColor = new Color(0.08f, 0.06f, 0.05f, 0.85f);
        private static readonly Color RosterBackColor = new Color(0.10f, 0.08f, 0.07f, 0.45f); // 뒤의 마을이 비쳐 보이는 반투명
        private static readonly Color ExpeditionColor = new Color(0.45f, 0.13f, 0.11f);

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
            SceneText.Set(title, "camp.title");
            title.fontStyle = FontStyles.Bold;

            // --- 오른쪽 보유 용병 목록 ---
            var (roster, rosterHeader, content, empty) = B.RosterPanel(root, BarHeight, RosterBackColor,
                "camp.roster_empty");

            // 파티나 치료소의 용병을 목록으로 끌어 놓으면 거기서 빠진다.
            var rosterDrop = roster.gameObject.AddComponent<CampDropTarget>();
            rosterDrop.Set(CampDropZone.Roster);
            var dropHighlight = B.Stretch("DropHighlight", roster, new Color(0.85f, 0.66f, 0.25f, 0.16f));
            var dropLabel = B.Text("Label", dropHighlight.rectTransform, 28, B.LightText, TextAlignmentOptions.Bottom, 0f, 24f);
            SceneText.Set(dropLabel, "camp.drop_to_camp");

            // --- 치료소 창 (상세 창보다 뒤에 그린다) ---
            var infirmary = InfirmaryUi(root, BuildingsOrigin);

            // --- 용병 상세 ---
            var detailAnchor = B.AnchorPoint("DetailAnchor", root, new Vector2(0.5f, 0f));
            detailAnchor.anchoredPosition = BuildingsOrigin;
            // 왼쪽은 이름·초상화·세부 정보를 세로 한 줄로, 오른쪽은 스킬 4칸과 설명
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
            portraitRect.localScale = Vector3.one * 0.62f;
            portraitRect.anchoredPosition = new Vector2(0f, 330f - PortraitView.Height * 0.62f);
            var detailPortrait = portraitRect.gameObject.AddComponent<PortraitView>();
            // 초상화 아래쪽에 겹쳐 두는 맨얼굴 보기 버튼 (기획서 2.2 용병 모습)
            var bareFace = B.Button("BareFaceButton", detail.rectTransform, new Vector2(-346, -2), new Vector2(230, 52), new Color(0.16f, 0.12f, 0.1f, 0.92f), "Bare Face", B.LightText, 26);

            var detailName = B.Text("Name", B.Box("NameArea", detail.rectTransform, new Vector2(-346, 330), new Vector2(400, 56), Color.clear).rectTransform,
                40, B.LightText, TextAlignmentOptions.Left);
            detailName.fontStyle = FontStyles.Bold;
            var detailInfo = B.Text("Info", B.Box("InfoArea", detail.rectTransform, new Vector2(-346, -205), new Vector2(400, 310), Color.clear).rectTransform,
                28, B.LightText, TextAlignmentOptions.TopLeft);
            detailInfo.lineSpacing = 18f;
            var close = B.Button("CloseButton", detail.rectTransform, new Vector2(528, 340), new Vector2(54, 50), B.RejectColor, "X", B.LightText, 28);
            var dismiss = B.Button("DismissButton", detail.rectTransform, new Vector2(451, -326), new Vector2(190, 60), B.RejectColor, "Dismiss", B.LightText, 28);
            var openInfirmary = B.Button("InfirmaryButton", detail.rectTransform, new Vector2(226, -326), new Vector2(240, 60), B.ButtonColor, "camp.detail.open_infirmary", B.LightText, 28);
            openInfirmary.button.gameObject.SetActive(false); // 치료소에 있는 용병일 때 CampView가 켠다
            var skills = SkillsUi(detail.rectTransform);
            detail.gameObject.SetActive(false); // 용병을 누를 때 CampView가 연다

            // --- 아래쪽 바: 골드 · 파티 4칸 · 탐험 · 모집 ---
            var bar = B.NewRect("BottomBar", root);
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.sizeDelta = new Vector2(0f, BarHeight);
            var barImage = B.AddImage(bar.gameObject, BarColor);
            barImage.raycastTarget = true;
            var edge = B.NewRect("Edge", bar);
            edge.anchorMin = new Vector2(0f, 1f);
            edge.anchorMax = new Vector2(1f, 1f);
            edge.pivot = new Vector2(0.5f, 1f);
            edge.sizeDelta = new Vector2(0f, 6f);
            B.AddImage(edge.gameObject, BarEdge);

            var barLeft = B.AnchorPoint("LeftAnchor", bar, new Vector2(0f, 0.5f));
            var barCenter = B.AnchorPoint("CenterAnchor", bar, new Vector2(0.5f, 0.5f));
            var barRight = B.AnchorPoint("RightAnchor", bar, new Vector2(1f, 0.5f));
            B.Circle("Coin", barLeft, new Vector2(60, 30), new Vector2(46, 46), new Color(0.85f, 0.66f, 0.25f));
            var gold = B.Text("GoldText", B.Box("GoldArea", barLeft, new Vector2(210, 30), new Vector2(260, 70), Color.clear).rectTransform,
                36, B.LightText, TextAlignmentOptions.Left);
            var partyHeader = B.Text("PartyHeader", B.Box("PartyHeaderArea", barLeft, new Vector2(180, -40), new Vector2(320, 50), Color.clear).rectTransform,
                30, new Color(0.75f, 0.69f, 0.60f), TextAlignmentOptions.Left);

            // 파티 4칸: 오른쪽이 1열(최전방)
            var slots = new PartySlotView[4];
            for (var rank = 1; rank <= 4; rank++)
                slots[rank - 1] = PartySlot(barLeft, rank, new Vector2(420 + (4 - rank) * (SlotWidth + 10), 0));

            var expedition = B.Button("ExpeditionButton", barCenter, new Vector2(250, 0), new Vector2(380, 80), ExpeditionColor, "camp.go_expedition", B.LightText, 36);
            expedition.label.fontStyle = FontStyles.Bold;
            var barRecruit = B.Button("RecruitButton", barRight, new Vector2(-200, 0), new Vector2(320, 76), B.ButtonColor, "camp.recruitment_tent", B.LightText, 32);

            // --- 탐험 결과 (맨 위에 그린다) ---
            var expeditionResult = ExpeditionResultUi(root);

            // --- 던전 입구 연출 ---
            var dungeonEntrance = DungeonEntranceUi(canvasGo, stage, dungeonBuilding, buildings);

            // --- View 연결 ---
            var view = canvasGo.AddComponent<CampView>();
            var so = new SerializedObject(view);
            so.FindProperty("goldText").objectReferenceValue = gold;
            so.FindProperty("expeditionButton").objectReferenceValue = expedition.button;
            var recruitButtons = so.FindProperty("recruitButtons");
            recruitButtons.arraySize = 2;
            recruitButtons.GetArrayElementAtIndex(0).objectReferenceValue = tent;
            recruitButtons.GetArrayElementAtIndex(1).objectReferenceValue = barRecruit.button;
            so.FindProperty("rosterHeader").objectReferenceValue = rosterHeader;
            so.FindProperty("rosterContent").objectReferenceValue = content;
            so.FindProperty("rosterEmptyText").objectReferenceValue = empty;
            so.FindProperty("detailPanel").objectReferenceValue = detail.gameObject;
            so.FindProperty("detailPortrait").objectReferenceValue = detailPortrait;
            so.FindProperty("detailNameText").objectReferenceValue = detailName;
            so.FindProperty("detailInfoText").objectReferenceValue = detailInfo;
            so.FindProperty("detailCloseButton").objectReferenceValue = close.button;
            so.FindProperty("dismissButton").objectReferenceValue = dismiss.button;
            so.FindProperty("dismissLabel").objectReferenceValue = dismiss.label;
            so.FindProperty("bareFaceButton").objectReferenceValue = bareFace.button;
            so.FindProperty("bareFaceLabel").objectReferenceValue = bareFace.label;
            so.FindProperty("detailInfirmaryButton").objectReferenceValue = openInfirmary.button;
            so.FindProperty("detailSkills").objectReferenceValue = skills;
            so.FindProperty("dungeonButton").objectReferenceValue = dungeonButton;
            so.FindProperty("dungeonEntrance").objectReferenceValue = dungeonEntrance;
            so.FindProperty("infirmaryButton").objectReferenceValue = infirmaryButton;
            so.FindProperty("infirmary").objectReferenceValue = infirmary;
            so.FindProperty("expeditionResult").objectReferenceValue = expeditionResult;
            var slotsProperty = so.FindProperty("partySlots");
            slotsProperty.arraySize = slots.Length;
            for (var i = 0; i < slots.Length; i++)
                slotsProperty.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            so.FindProperty("partyHeader").objectReferenceValue = partyHeader;
            so.FindProperty("rosterDropHighlight").objectReferenceValue = dropHighlight.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException($"Failed to save scene {ScenePath}");

            B.SetBuildScenes();
            AssetDatabase.SaveAssets();
            return $"Built {ScenePath}. Build scenes: {string.Join(", ", Array.ConvertAll(EditorBuildSettings.scenes, s => s.path))}";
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
        private static ExpeditionResultView ExpeditionResultUi(RectTransform root)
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

        /// <summary>치료소 창: 3칸씩 3줄. 용병 목록과 아래쪽 바를 가리지 않는 자리에 두고, 처음에는 닫혀 있다.</summary>
        private static InfirmaryPanel InfirmaryUi(RectTransform root, Vector2 anchorOffset)
        {
            const int columns = 3;
            const float columnGap = 28f;
            const float rowGap = 44f;
            const float rightPadding = 36f;
            const float titleHeight = 90f;
            var slotSize = new Vector2(230f, 180f);
            var size = new Vector2(1108f, 770f);
            // 칸은 오른쪽에 붙이고, 왼쪽 공간의 아래에 업그레이드 버튼을 둔다.
            var gridLeft = size.x / 2f - rightPadding - columns * slotSize.x - (columns - 1) * columnGap;

            var anchor = B.AnchorPoint("InfirmaryAnchor", root, new Vector2(0.5f, 0f));
            anchor.anchoredPosition = anchorOffset;
            var box = B.Box("InfirmaryPanel", anchor, Vector2.zero, size, B.PanelColor);
            box.rectTransform.pivot = new Vector2(0.5f, 0f); // 자리가 모자라면 아래쪽 가운데를 기준으로 줄어든다 (InfirmaryPanel)
            box.rectTransform.anchoredPosition = new Vector2(-78f, 144f);
            box.raycastTarget = true;
            var outline = box.gameObject.AddComponent<Outline>();
            outline.effectColor = BarEdge;
            outline.effectDistance = new Vector2(3f, -3f);

            var title = TopText("Title", box.rectTransform, 12, 50, 38, B.LightText, TextAlignmentOptions.Center);
            SceneText.Set(title, "camp.infirmary.title");
            title.fontStyle = FontStyles.Bold;
            var close = B.Button("CloseButton", box.rectTransform, new Vector2(size.x / 2f - 42f, size.y / 2f - 37f), new Vector2(54, 50), B.RejectColor, "X", B.LightText, 28);

            var panel = box.gameObject.AddComponent<InfirmaryPanel>();

            // 버튼 아래쪽을 마지막 줄 칸의 아래쪽에 맞춘다.
            var leftCenter = (gridLeft - size.x / 2f) / 2f;
            var openSlots = B.Text("Text", B.Box("OpenSlots", box.rectTransform, new Vector2(leftCenter, -205f), new Vector2(270f, 44f), Color.clear).rectTransform,
                28, B.LightText, TextAlignmentOptions.Center);
            var upgrade = B.Button("UpgradeButton", box.rectTransform, new Vector2(leftCenter, -283f), new Vector2(250f, 100f), B.ButtonColor, "Upgrade", B.LightText, 32);
            B.SetRefs(panel, ("closeButton", close.button), ("openSlotsText", openSlots), ("upgradeButton", upgrade.button), ("upgradeLabel", upgrade.label));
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
            const float width = SkillCatalog.SkillsPerJob * slotSize + (SkillCatalog.SkillsPerJob - 1) * gap;

            var area = B.Box("Skills", detail, new Vector2(216, 41), new Vector2(width, 634), Color.clear).rectTransform;
            var title = TopText("Title", area, 0, 56, 32, B.LightText, TextAlignmentOptions.Left);
            SceneText.Set(title, "camp.skills.title");
            title.margin = new Vector4(-8f, 0f, 0f, 0f); // TopText의 안쪽 여백만큼 당겨 칸의 왼쪽 끝에 맞춘다.
            title.fontStyle = FontStyles.Bold;

            var panel = area.gameObject.AddComponent<SkillPanel>();
            var so = new SerializedObject(panel);
            var slots = so.FindProperty("slots");
            var labels = so.FindProperty("slotLabels");
            slots.arraySize = labels.arraySize = SkillCatalog.SkillsPerJob;
            for (var i = 0; i < SkillCatalog.SkillsPerJob; i++)
            {
                var x = -width / 2f + slotSize / 2f + i * (slotSize + gap);
                var slot = B.Button($"SkillSlot{i + 1}", area, new Vector2(x, 180), new Vector2(slotSize, slotSize), Color.white, "", B.LightText, 26);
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

            var box = B.Box("SkillDescription", area, new Vector2(0, -112), new Vector2(width, 394), new Color(0.11f, 0.08f, 0.07f)).rectTransform;
            var skillName = TopText("Name", box, 20, 50, 34, B.LightText, TextAlignmentOptions.Left);
            skillName.margin = new Vector4(16f, 0f, 16f, 0f);
            skillName.fontStyle = FontStyles.Bold;
            var description = B.Text("Description", box, 28, B.LightText, TextAlignmentOptions.TopLeft, 24f);
            description.rectTransform.offsetMax = new Vector2(-24f, -84f);
            so.FindProperty("nameText").objectReferenceValue = skillName;
            so.FindProperty("descriptionText").objectReferenceValue = description;
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        /// <summary>치료소 한 칸. 파티 칸처럼 끌어 놓기 대상이자 끌기 시작점이고, 누르면 칸 가운데에 빼기 버튼이 나온다.</summary>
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

        /// <summary>파티 한 칸. 끌어 놓기 대상이자 끌기 시작점이고, 누르면 그 용병의 상세가 열린다.</summary>
        private static PartySlotView PartySlot(RectTransform parent, int rank, Vector2 position)
        {
            var background = B.Box($"PartySlot{rank}", parent, position, new Vector2(SlotWidth, SlotHeight), Color.white);
            background.raycastTarget = true;
            var rt = background.rectTransform;
            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var outline = background.gameObject.AddComponent<Outline>();
            outline.effectColor = BarEdge;
            outline.effectDistance = new Vector2(2f, -2f);

            background.gameObject.AddComponent<CampDropTarget>().Set(CampDropZone.Party, rank);
            background.gameObject.AddComponent<CampDragItem>();

            var rankText = TopText("Rank", rt, 4, 28, 24, B.LightText, TextAlignmentOptions.TopLeft);
            rankText.fontStyle = FontStyles.Bold;
            var warning = TopText("Warning", rt, 6, 26, 20, new Color(0.93f, 0.45f, 0.38f), TextAlignmentOptions.TopRight);
            SceneText.Set(warning, "camp.party.out_of_range");

            var face = B.NewRect("FaceArea", rt);
            face.anchorMin = face.anchorMax = new Vector2(0.5f, 1f);
            face.pivot = new Vector2(0.5f, 1f);
            face.anchoredPosition = new Vector2(0f, -34f);
            face.sizeDelta = new Vector2(84f, 84f);

            var name = TopText("Name", rt, 120, 28, 24, B.LightText, TextAlignmentOptions.Top);
            name.fontStyle = FontStyles.Bold;
            var role = TopText("Role", rt, 148, 24, 20, new Color(0.75f, 0.69f, 0.60f), TextAlignmentOptions.Top);
            var empty = B.Text("Empty", rt, 22, new Color(0.55f, 0.50f, 0.44f), TextAlignmentOptions.Center);
            SceneText.Set(empty, "camp.party.empty");

            var view = background.gameObject.AddComponent<PartySlotView>();
            var so = new SerializedObject(view);
            so.FindProperty("rank").intValue = rank;
            so.FindProperty("background").objectReferenceValue = background;
            so.FindProperty("button").objectReferenceValue = button;
            so.FindProperty("faceArea").objectReferenceValue = face;
            so.FindProperty("rankText").objectReferenceValue = rankText;
            so.FindProperty("nameText").objectReferenceValue = name;
            so.FindProperty("roleText").objectReferenceValue = role;
            so.FindProperty("warningText").objectReferenceValue = warning;
            so.FindProperty("emptyText").objectReferenceValue = empty;
            so.ApplyModifiedPropertiesWithoutUndo();
            rankText.text = $"Rank {rank}";
            return view;
        }

        /// <summary>칸 위쪽에서 top만큼 내려온 한 줄 글자.</summary>
        private static TextMeshProUGUI TopText(string name, RectTransform parent, float top, float height, float size, Color color, TextAlignmentOptions alignment)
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
        private static Button Clickable(SpriteRenderer art)
        {
            var button = art.transform.parent.gameObject.AddComponent<Button>();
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
            Picture("Art", group, sprite, Vector2.zero, new Vector2(279f, 186f), NextBuildingOrder(group), false);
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

        /// <summary>건물 꼭대기 위의 이름판. 평소에는 안 보이고 외곽선이 빛날 때 함께 나타난다. BuildingArt 다음에 부른다. 이름은 배너 그림에 그려져 있다.</summary>
        private static void Nameplate(Transform parent, Vector2 position, string bannerFile)
        {
            var plate = Picture(NameplateName, parent, BuildingOutlineBaker.ImportSprite(UiImageFolder + bannerFile, false),
                position, NameplateSize, NameplateOrder, false);
            plate.color = Color.clear;
            B.SetRefs(parent.GetComponent<BuildingHoverGlow>(), ("nameplate", plate));
        }
    }
}
