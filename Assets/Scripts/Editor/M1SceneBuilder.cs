using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NotMyCompanion.Adventurers;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using NotMyCompanion.Recruitment;
using NotMyCompanion.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace NotMyCompanion.EditorTools
{
    /// <summary>
    /// M1 모집 씬(천막 안 나무 테이블)과 지원자 세트를 에디터 API로 생성한다.
    /// 씬·에셋 파일을 텍스트로 직접 수정하지 않기 위한 도구다. 천막과 테이블, 그 위의 서류와 도장은 그림이고, 펼친 서류 창과 나머지 버튼은 임시 도형이다.
    /// </summary>
    public static class M1SceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Recruitment.unity";
        private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string TentArtFolder = "Assets/Imported/Tent/";
        private const string TentArtPath = TentArtFolder + "텐트내부.png";
        private const string TableArtPath = TentArtFolder + "테이블.png";
        private const float TableHeight = 360f; // 테이블 뒤쪽 모서리의 높이. 천막 그림에 그려진 테이블(357)을 덮는다.
        private const float OpeningX = 32f; // 천막 그림에서 입구의 가운데
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";

        internal static readonly Color PaperColor = new Color(0.93f, 0.89f, 0.79f);
        private static readonly Color PortraitBackColor = new Color(0.11f, 0.08f, 0.07f);
        internal static readonly Color InkColor = new Color(0.16f, 0.11f, 0.08f);
        internal static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);
        private static readonly Color TitleBarColor = new Color(0.36f, 0.25f, 0.17f);
        internal static readonly Color RejectColor = new Color(0.55f, 0.18f, 0.16f);
        internal static readonly Color ButtonColor = new Color(0.40f, 0.30f, 0.21f);
        private static readonly Color RosterBackColor = new Color(0.10f, 0.08f, 0.07f, 0.92f);
        internal static readonly Color PanelColor = new Color(0.20f, 0.15f, 0.13f);
        internal static readonly Color DimColor = new Color(0f, 0f, 0f, 0.6f);

        [MenuItem("Tools/Not my Companion/1. Import TMP Essentials")]
        public static string ImportTmpEssentials()
        {
            if (File.Exists(TmpSettingsPath))
                return "TMP Essentials already present.";
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            return "TMP Essentials import requested.";
        }

        [MenuItem("Tools/Not my Companion/2. Build M1 Recruitment Scene")]
        public static string BuildAll()
        {
            if (!File.Exists(TmpSettingsPath))
                throw new InvalidOperationException("TMP Essentials가 없습니다. 먼저 'Import TMP Essentials'를 실행하세요.");

            BuildScene();
            AddSceneToBuildSettings();
            return $"Built {ScenePath}.";
        }

        // ------------------------------------------------------------------
        // Scene
        // ------------------------------------------------------------------

        private static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);

            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            AssignProjectUiActions(eventSystemGo.AddComponent<InputSystemUIInputModule>());

            var systems = new GameObject("Systems");
            var adventurerManager = systems.AddComponent<AdventurerManager>();
            var recruitmentManager = systems.AddComponent<RecruitmentManager>();
            var gameManager = systems.AddComponent<GameManager>();
            SetRefs(recruitmentManager, ("adventurerManager", adventurerManager));
            SetRefs(gameManager, ("adventurerManager", adventurerManager), ("recruitmentManager", recruitmentManager));

            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)canvasGo.transform;

            // --- 천막 배경: 화면 아래 가운데 기준이라 화면 비율이 달라져도 서류·지원자와 어긋나지 않는다 ---
            var tent = Stretch("Tent", root, Color.black);
            var tentBottom = AnchorPoint("BottomAnchor", tent.rectTransform, new Vector2(0.5f, 0f));
            var tentArt = Box("Art", tentBottom, new Vector2(0, 540), new Vector2(1920, 1080), Color.white);
            tentArt.sprite = BuildingOutlineBaker.ImportSprite(TentArtPath, false);

            // --- 지원자 (테이블 뒤에 서도록 테이블보다 먼저 그린다) ---
            // 화면 비율이 달라도 배치가 유지되도록 위쪽 구석·아래쪽 가운데 기준점에 붙인다.
            var topLeft = AnchorPoint("TopLeftAnchor", root, new Vector2(0f, 1f));

            // 크기는 아래 가운데를 기준으로 바뀐다. 아래쪽은 늘 테이블에 가려져 작을 때도 떠 보이지 않는다.
            var portraitRect = NewRect("Applicant", root);
            portraitRect.anchorMin = portraitRect.anchorMax = new Vector2(0.5f, 0f);
            portraitRect.pivot = new Vector2(0.5f, 0f);
            portraitRect.sizeDelta = new Vector2(PortraitView.Width, PortraitView.Height);
            portraitRect.anchoredPosition = new Vector2(OpeningX, 290f);
            var portrait = portraitRect.gameObject.AddComponent<PortraitView>();
            var portraitGroup = portraitRect.gameObject.AddComponent<CanvasGroup>();
            portraitGroup.blocksRaycasts = false;

            // --- 나무 테이블 ---
            // 그림 위아래의 투명한 여백을 뺀 부분이 화면 아래 끝부터 TableHeight까지 차도록 맞춘다.
            const float artHeight = 724f, artTop = 78f, artBottom = 672f; // 그림 위쪽에서 잰 픽셀
            const float tableScale = TableHeight / (artBottom - artTop);
            var tableBottom = AnchorPoint("Table", root, new Vector2(0.5f, 0f));
            var tableArt = Box("Art", tableBottom, new Vector2(0, (artBottom - artHeight * 0.5f) * tableScale),
                new Vector2(1940, artHeight * tableScale), Color.white);
            tableArt.sprite = BuildingOutlineBaker.ImportSprite(TableArtPath, false);

            var tableArea = AnchorPoint("TableItems", root, new Vector2(0.5f, 0f));

            var rosterItem = TableArtButton("Item_Roster", tableArea, new Vector2(-700, 185), 320f, "용병단명부.png", 0f);
            var idItem = TableArtButton("Item_IdCard", tableArea, new Vector2(-330, 185), 270f, "ID 카드.png", 0f);
            var docItem = TableArtButton("Item_Documents", tableArea, new Vector2(-10, 180), 220f, "지원서.png", -4f);
            var hire = StampButton("HireStamp", tableArea, new Vector2(505, 205), "고용도장.png", "recruit.hire");
            var reject = StampButton("RejectStamp", tableArea, new Vector2(775, 205), "거절도장.png", "recruit.reject");

            // --- 벽에 붙은 메모: 진행 상황 ---
            var header = Text("Header", Box("HeaderNote", topLeft, new Vector2(210, -60), new Vector2(330, 80), PaperColor).rectTransform,
                34, InkColor, TextAlignmentOptions.Center);
            header.fontStyle = FontStyles.Bold;
            var campButton = Button("CampButton", topLeft, new Vector2(210, -155), new Vector2(330, 70), ButtonColor, "common.back_to_camp", LightText, 28);

            // --- 오른쪽 보유 용병 목록 (캠프와 같은 모양, 테이블 위까지) ---
            var (_, rosterHeader, rosterContent, rosterEmpty) = RosterPanel(root, TableHeight, RosterBackColor, "recruit.roster_empty");

            // --- 펼친 서류 창 ---
            var docLayer = NewRect("DocumentLayer", root);
            docLayer.anchorMin = Vector2.zero;
            docLayer.anchorMax = Vector2.one;
            docLayer.sizeDelta = Vector2.zero;
            // 명부는 지원자 얼굴의 왼쪽, 신분증은 오른쪽에 펼쳐 초상화와 얼굴을 나란히 대조하게 한다.
            var windows = new[]
            {
                DocumentWindowUi(docLayer, InspectionTarget.Roster, new Vector2(-540, 130)),
                DocumentWindowUi(docLayer, InspectionTarget.IdCard, new Vector2(544, 90)),
                DocumentWindowUi(docLayer, InspectionTarget.Documents, new Vector2(250, 50)),
            };

            // --- 연출용 화면 번쩍임 ---
            var flash = Stretch("FlashOverlay", root, Color.clear);

            // --- 결과 팝업 ---
            // 지원자의 모습(정체를 드러낸 얼굴 등)이 보이도록 어둡게 덮지 않고, 상자는 테이블 위에 띄운다.
            var resultPanel = Stretch("ResultPanel", root, new Color(0f, 0f, 0f, 0.2f));
            resultPanel.raycastTarget = true;
            var resultBottom = AnchorPoint("BottomAnchor", resultPanel.rectTransform, new Vector2(0.5f, 0f));
            var resultBox = Box("Box", resultBottom, new Vector2(0, 190), new Vector2(1040, 300), PanelColor);
            var resultText = Text("ResultText", resultBox.rectTransform, 34, LightText, TextAlignmentOptions.Center, 30f, 110f);
            var resultConfirm = Button("ConfirmButton", resultBox.rectTransform, new Vector2(200, -95), new Vector2(360, 80), ButtonColor, "Next Applicant", LightText, 34);
            var resultCamp = Button("CampButton", resultBox.rectTransform, new Vector2(-200, -95), new Vector2(360, 80), ButtonColor, "common.back_to_camp", LightText, 34);
            resultPanel.gameObject.SetActive(false);

            var finishedPanel = Stretch("FinishedPanel", root, DimColor);
            finishedPanel.raycastTarget = true;
            var finishedBox = Box("Box", finishedPanel.rectTransform, new Vector2(0, 40), new Vector2(980, 380), PanelColor);
            var finishedText = Text("FinishedText", finishedBox.rectTransform, 36, LightText, TextAlignmentOptions.Center, 40f, 120f);
            var finishedCamp = Button("CampButton", finishedBox.rectTransform, new Vector2(0, -120), new Vector2(380, 90), ButtonColor, "common.back_to_camp", LightText, 34);
            finishedPanel.gameObject.SetActive(false);

            var replacePopup = RosterReplacePopupUi(root);

            // --- View 연결 ---
            var view = canvasGo.AddComponent<RecruitmentView>();
            var so = new SerializedObject(view);
            so.FindProperty("recruitmentManager").objectReferenceValue = recruitmentManager;
            so.FindProperty("adventurerManager").objectReferenceValue = adventurerManager;
            so.FindProperty("headerText").objectReferenceValue = header;
            so.FindProperty("portrait").objectReferenceValue = portrait;
            so.FindProperty("portraitGroup").objectReferenceValue = portraitGroup;
            so.FindProperty("flashOverlay").objectReferenceValue = flash;
            so.FindProperty("hireButton").objectReferenceValue = hire;
            so.FindProperty("rejectButton").objectReferenceValue = reject;
            so.FindProperty("resultPanel").objectReferenceValue = resultPanel.gameObject;
            so.FindProperty("resultText").objectReferenceValue = resultText;
            so.FindProperty("resultConfirmButton").objectReferenceValue = resultConfirm.button;
            so.FindProperty("resultConfirmLabel").objectReferenceValue = resultConfirm.label;
            so.FindProperty("resultCampButton").objectReferenceValue = resultCamp.button;
            so.FindProperty("finishedPanel").objectReferenceValue = finishedPanel.gameObject;
            so.FindProperty("finishedText").objectReferenceValue = finishedText;
            so.FindProperty("finishedCampButton").objectReferenceValue = finishedCamp.button;
            so.FindProperty("replacePopup").objectReferenceValue = replacePopup;
            so.FindProperty("campButton").objectReferenceValue = campButton.button;
            so.FindProperty("rosterHeader").objectReferenceValue = rosterHeader;
            so.FindProperty("rosterContent").objectReferenceValue = rosterContent;
            so.FindProperty("rosterEmptyText").objectReferenceValue = rosterEmpty;

            var items = new[]
            {
                (InspectionTarget.Roster, rosterItem, false),
                (InspectionTarget.IdCard, idItem, true),
                (InspectionTarget.Documents, docItem, true),
            };
            var itemsProp = so.FindProperty("tableItems");
            itemsProp.arraySize = items.Length;
            for (var i = 0; i < items.Length; i++)
            {
                var element = itemsProp.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("target").enumValueIndex = (int)items[i].Item1;
                element.FindPropertyRelative("button").objectReferenceValue = items[i].Item2;
                element.FindPropertyRelative("submittedByApplicant").boolValue = items[i].Item3;
            }

            var windowsProp = so.FindProperty("documentWindows");
            windowsProp.arraySize = windows.Length;
            for (var i = 0; i < windows.Length; i++)
                windowsProp.GetArrayElementAtIndex(i).objectReferenceValue = windows[i];

            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureAssetFolder(Path.GetDirectoryName(ScenePath));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException($"Failed to save scene {ScenePath}");
        }

        /// <summary>화면 오른쪽 끝의 보유 용병 목록(스크롤). 줄은 실행 중에 RosterRow로 채운다. bottom은 아래쪽을 비워 둘 높이.</summary>
        internal static (RectTransform panel, TextMeshProUGUI header, RectTransform content, TextMeshProUGUI empty) RosterPanel(
            RectTransform root, float bottom, Color backColor, string emptyMessage)
        {
            const float width = 430f;
            var panel = NewRect("RosterPanel", root);
            panel.anchorMin = new Vector2(1f, 0f);
            panel.anchorMax = new Vector2(1f, 1f);
            panel.pivot = new Vector2(1f, 0.5f);
            panel.offsetMin = new Vector2(-width, bottom);
            panel.offsetMax = Vector2.zero;
            AddImage(panel.gameObject, backColor).raycastTarget = true;

            var header = Text("Header", panel, 32, LightText, TextAlignmentOptions.Left, 22f);
            header.rectTransform.anchorMin = new Vector2(0f, 1f);
            header.rectTransform.offsetMin = new Vector2(22f, -70f);
            header.rectTransform.offsetMax = new Vector2(-22f, -10f);
            header.fontStyle = FontStyles.Bold;

            var viewport = NewRect("Viewport", panel);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(12f, 12f);
            viewport.offsetMax = new Vector2(-12f, -78f);
            viewport.gameObject.AddComponent<RectMask2D>();
            AddImage(viewport.gameObject, Color.clear).raycastTarget = true; // 빈 곳에서도 스크롤되도록

            var content = NewRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            var empty = Text("EmptyText", viewport, 26, new Color(0.75f, 0.69f, 0.60f), TextAlignmentOptions.Top, 20f);
            SceneText.Set(empty, emptyMessage);
            return (panel, header, content, empty);
        }

        /// <summary>보유 용병이 가득 찼을 때 내보낼 용병을 고르는 창. 처음에는 닫혀 있다.</summary>
        private static RosterReplacePopup RosterReplacePopupUi(RectTransform root)
        {
            var panel = Stretch("RosterReplacePopup", root, DimColor);
            panel.raycastTarget = true;
            var box = Box("Box", panel.rectTransform, Vector2.zero, new Vector2(980, 900), PanelColor);

            var title = Text("Title", box.rectTransform, 34, LightText, TextAlignmentOptions.Center);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.offsetMin = new Vector2(30f, -130f);
            title.rectTransform.offsetMax = new Vector2(-30f, -20f);

            var viewport = NewRect("Viewport", box.rectTransform);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(30f, 140f);
            viewport.offsetMax = new Vector2(-30f, -140f);
            viewport.gameObject.AddComponent<RectMask2D>();
            AddImage(viewport.gameObject, Color.clear).raycastTarget = true;

            var content = NewRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            var confirm = Button("ConfirmButton", box.rectTransform, new Vector2(-210, -380), new Vector2(380, 90), RejectColor, "recruit.replace.confirm", LightText, 34);
            var cancel = Button("CancelButton", box.rectTransform, new Vector2(210, -380), new Vector2(380, 90), ButtonColor, "common.cancel", LightText, 34);

            var popup = panel.gameObject.AddComponent<RosterReplacePopup>();
            SetRefs(popup, ("titleText", title), ("listContent", content), ("confirmButton", confirm.button), ("cancelButton", cancel.button));
            panel.gameObject.SetActive(false);
            return popup;
        }

        private static DocumentWindow DocumentWindowUi(RectTransform parent, InspectionTarget target, Vector2 position)
        {
            // 명부와 신분증에는 실제 얼굴과 대조할 초상화가 왼쪽에 붙는다. 지원자의 얼굴을 가리지 않도록 글자 너비를 조금 줄인다.
            const float portraitScale = 0.4f;
            var portraitSize = new Vector2(PortraitView.Width, PortraitView.Height) * portraitScale;
            var hasPortrait = target == InspectionTarget.Roster || target == InspectionTarget.IdCard;
            var portraitSpace = hasPortrait ? portraitSize.x + 24f : 0f;
            var size = new Vector2(target == InspectionTarget.Roster ? 580f + portraitSpace : target == InspectionTarget.IdCard ? 480f + portraitSpace : 620f, 440f);
            var paper = Box($"Window_{target}", parent, position, size, target == InspectionTarget.Roster ? new Color(0.88f, 0.82f, 0.68f) : PaperColor);
            paper.raycastTarget = true;
            var shadow = paper.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
            shadow.effectDistance = new Vector2(8f, -8f);

            var titleBar = NewRect("TitleBar", paper.rectTransform);
            titleBar.anchorMin = new Vector2(0f, 1f);
            titleBar.anchorMax = new Vector2(1f, 1f);
            titleBar.pivot = new Vector2(0.5f, 1f);
            titleBar.sizeDelta = new Vector2(0f, 60f);
            var barImage = AddImage(titleBar.gameObject, TitleBarColor);
            barImage.raycastTarget = true;
            var title = Text("Title", titleBar, 28, LightText, TextAlignmentOptions.MidlineLeft, 20f);
            title.fontStyle = FontStyles.Bold;

            var close = Button("CloseButton", titleBar, Vector2.zero, new Vector2(48, 44), RejectColor, "X", LightText, 26);
            var closeRect = (RectTransform)close.button.transform;
            closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, 0.5f);
            closeRect.anchoredPosition = new Vector2(-34f, 0f);

            var body = Text("Body", paper.rectTransform, 28, InkColor, TextAlignmentOptions.TopLeft, 28f);
            var bodyRect = body.rectTransform;
            bodyRect.offsetMin = new Vector2(28f + portraitSpace, 28f);
            bodyRect.offsetMax = new Vector2(-28f, -84f);
            body.lineSpacing = 12f;

            PortraitView portrait = null;
            if (hasPortrait)
            {
                var frame = Box("PortraitFrame", paper.rectTransform, Vector2.zero, portraitSize, PortraitBackColor);
                frame.rectTransform.anchorMin = frame.rectTransform.anchorMax = new Vector2(0f, 1f);
                frame.rectTransform.pivot = new Vector2(0f, 1f);
                frame.rectTransform.anchoredPosition = new Vector2(28f, -88f);
                var portraitRect = NewRect("Portrait", frame.rectTransform);
                portraitRect.anchorMin = portraitRect.anchorMax = new Vector2(0.5f, 0f);
                portraitRect.pivot = new Vector2(0.5f, 0f);
                portraitRect.sizeDelta = new Vector2(PortraitView.Width, PortraitView.Height);
                portraitRect.localScale = Vector3.one * portraitScale;
                portrait = portraitRect.gameObject.AddComponent<PortraitView>();
            }

            var window = paper.gameObject.AddComponent<DocumentWindow>();
            var so = new SerializedObject(window);
            so.FindProperty("target").enumValueIndex = (int)target;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("bodyText").objectReferenceValue = body;
            so.FindProperty("portrait").objectReferenceValue = portrait;
            so.FindProperty("closeButton").objectReferenceValue = close.button;
            so.FindProperty("dragHandle").objectReferenceValue = titleBar;
            so.ApplyModifiedPropertiesWithoutUndo();

            paper.gameObject.SetActive(false);
            return window;
        }

        // ------------------------------------------------------------------
        // Settings
        // ------------------------------------------------------------------

        /// <summary>프로젝트의 InputSystem_Actions 에셋에 있는 UI 액션 맵을 UI 입력 모듈에 연결한다.</summary>
        internal static void AssignProjectUiActions(InputSystemUIInputModule module)
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath)
                        ?? throw new InvalidOperationException($"{InputActionsPath}를 찾을 수 없습니다.");
            var references = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath).OfType<InputActionReference>().ToList();

            InputActionReference Find(string actionName)
            {
                var reference = references.FirstOrDefault(r =>
                    r.action != null && r.action.actionMap.name == "UI" && r.action.name == actionName);
                if (reference == null)
                    throw new InvalidOperationException($"UI/{actionName} 액션이 {InputActionsPath}에 없습니다.");
                return reference;
            }

            module.actionsAsset = asset;
            module.point = Find("Point");
            module.leftClick = Find("Click");
            module.rightClick = Find("RightClick");
            module.middleClick = Find("MiddleClick");
            module.scrollWheel = Find("ScrollWheel");
            module.move = Find("Navigate");
            module.submit = Find("Submit");
            module.cancel = Find("Cancel");
            module.trackedDevicePosition = Find("TrackedDevicePosition");
            module.trackedDeviceOrientation = Find("TrackedDeviceOrientation");
        }

        /// <summary>AssetDatabase가 인식하도록 에셋 폴더를 만든다 (Directory.CreateDirectory 사용 금지).</summary>
        internal static void EnsureAssetFolder(string folder)
        {
            folder = folder.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(folder)) return;

            var parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(parent))
                throw new InvalidOperationException($"Invalid asset folder: {folder}");
            EnsureAssetFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        private static void AddSceneToBuildSettings() => SetBuildScenes();

        /// <summary>
        /// 빌드 씬 목록을 캠프(시작 씬) → 모집 → 던전 순서로 맞춘다. 아직 만들지 않은 씬은 건너뛰고,
        /// 그 밖에 등록된 씬은 뒤에 그대로 둔다.
        /// </summary>
        internal static void SetBuildScenes()
        {
            var ordered = new[] { CampSceneBuilder.ScenePath, ScenePath, DungeonSceneBuilder.ScenePath }.Where(File.Exists).ToList();
            var scenes = ordered.Select(p => new EditorBuildSettingsScene(p, true)).ToList();
            scenes.AddRange(EditorBuildSettings.scenes.Where(s => !ordered.Contains(s.path)));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ------------------------------------------------------------------
        // UI helpers (가운데 기준 좌표, 1920x1080)
        // ------------------------------------------------------------------

        internal static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>부모의 한 지점(anchor)에 붙은 크기 0의 기준점. 자식은 이 점에서의 상대 좌표로 배치한다.</summary>
        internal static RectTransform AnchorPoint(string name, Transform parent, Vector2 anchor)
        {
            var rt = NewRect(name, parent);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        internal static Image AddImage(GameObject go, Color color)
        {
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        internal static Image Stretch(string name, Transform parent, Color color)
            => AddImage(StretchRect(name, parent).gameObject, color);

        /// <summary>부모를 가득 채우는 빈 영역.</summary>
        internal static RectTransform StretchRect(string name, Transform parent)
        {
            var rt = NewRect(name, parent);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            return rt;
        }

        internal static Image Box(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            var rt = NewRect(name, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return AddImage(rt.gameObject, color);
        }

        internal static Image Circle(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            var image = Box(name, parent, position, size, color);
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            return image;
        }

        internal static Image Rotate(Image image, float degrees)
        {
            image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, degrees);
            return image;
        }

        internal static TextMeshProUGUI Text(string name, RectTransform parent, float size, Color color,
            TextAlignmentOptions alignment, float padding = 0f, float bottomPadding = -1f)
        {
            var rt = NewRect(name, parent);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, bottomPadding >= 0f ? bottomPadding : padding);
            rt.offsetMax = new Vector2(-padding, -padding);
            var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return text;
        }

        internal static (Button button, TextMeshProUGUI label) Button(string name, RectTransform parent, Vector2 position,
            Vector2 size, Color color, string label, Color labelColor, float fontSize)
        {
            var image = Box(name, parent, position, size, color);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var text = Text("Label", image.rectTransform, fontSize, labelColor, TextAlignmentOptions.Center);
            SceneText.Set(text, label);
            return (button, text);
        }

        /// <summary>그림으로 된 테이블 위 물건. 높이는 그림 비율에 맞추고, 가리키면 밝아진다.</summary>
        private static Button TableArtButton(string name, RectTransform parent, Vector2 position, float width, string artFile, float rotation)
        {
            var sprite = BuildingOutlineBaker.ImportSprite(TentArtFolder + artFile, false);
            var image = Box(name, parent, position, new Vector2(width, width * sprite.rect.height / sprite.rect.width), Color.white);
            image.sprite = sprite;
            image.raycastTarget = true;
            Rotate(image, rotation);

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color(0.86f, 0.86f, 0.86f);
            colors.selectedColor = colors.normalColor;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            colors.disabledColor = colors.normalColor; // 연출 중에 반투명해져 테이블이 비쳐 보이지 않게 한다.
            button.colors = colors;

            var shadow = image.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            shadow.effectDistance = new Vector2(6f, -6f);
            return button;
        }

        /// <summary>고용·거절 도장. 그림(1536x1024)의 도장 둘레에는 그림자가 넓게 번져 있어, 누르는 영역은 도장 몸통으로 좁힌다.</summary>
        private static Button StampButton(string name, RectTransform parent, Vector2 position, string artFile, string label)
        {
            const float width = 380f, scale = width / 1536f;
            var button = TableArtButton(name, parent, position, width, artFile, 0f);
            UnityEngine.Object.DestroyImmediate(button.GetComponent<Shadow>()); // 그림자는 그림에 들어 있다.
            // 왼쪽, 아래, 오른쪽, 위 여백. 좁히지 않으면 두 도장의 영역이 겹쳐 고용을 눌러도 거절될 수 있다.
            button.image.raycastPadding = new Vector4(300f, 208f, 302f, 222f) * scale;

            var text = Text("Label", (RectTransform)button.transform, 32, LightText, TextAlignmentOptions.Center);
            text.rectTransform.anchorMin = new Vector2(0f, 0f);
            text.rectTransform.anchorMax = new Vector2(1f, 0f);
            text.rectTransform.offsetMin = new Vector2(0f, -10f);
            text.rectTransform.offsetMax = new Vector2(0f, 40f);
            text.fontStyle = FontStyles.Bold;
            SceneText.Set(text, label);
            return button;
        }

        internal static void SetRefArray(UnityEngine.Object target, string field, params UnityEngine.Object[] values)
        {
            var so = new SerializedObject(target);
            var array = so.FindProperty(field) ?? throw new InvalidOperationException($"{target.GetType().Name}.{field} not found");
            array.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void SetRefs(UnityEngine.Object target, params (string field, UnityEngine.Object value)[] refs)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in refs)
            {
                var prop = so.FindProperty(field) ?? throw new InvalidOperationException($"{target.GetType().Name}.{field} not found");
                prop.objectReferenceValue = value;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
