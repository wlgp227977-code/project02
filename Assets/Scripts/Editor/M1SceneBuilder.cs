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
    /// 씬·에셋 파일을 텍스트로 직접 수정하지 않기 위한 도구다. 아트는 임시 도형이다.
    /// </summary>
    public static class M1SceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Recruitment.unity";
        public const string PoolPath = "Assets/Data/ApplicantPool.asset";
        private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";

        private static readonly Color TentColor = new Color(0.30f, 0.17f, 0.14f);
        private static readonly Color TentStripeColor = new Color(0.26f, 0.14f, 0.12f);
        private static readonly Color OutsideColor = new Color(0.10f, 0.09f, 0.13f);
        private static readonly Color FlapColor = new Color(0.36f, 0.21f, 0.17f);
        private static readonly Color TableColor = new Color(0.45f, 0.29f, 0.17f);
        private static readonly Color TableEdgeColor = new Color(0.33f, 0.20f, 0.11f);
        internal static readonly Color PaperColor = new Color(0.93f, 0.89f, 0.79f);
        private static readonly Color CardColor = new Color(0.82f, 0.75f, 0.60f);
        private static readonly Color BookColor = new Color(0.42f, 0.12f, 0.12f);
        internal static readonly Color InkColor = new Color(0.16f, 0.11f, 0.08f);
        internal static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);
        private static readonly Color TitleBarColor = new Color(0.36f, 0.25f, 0.17f);
        private static readonly Color HireColor = new Color(0.27f, 0.42f, 0.27f);
        internal static readonly Color RejectColor = new Color(0.55f, 0.18f, 0.16f);
        internal static readonly Color ButtonColor = new Color(0.40f, 0.30f, 0.21f);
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

            var count = BuildScene();
            AddSceneToBuildSettings();
            return $"Built {ScenePath} with {count} applicants.";
        }

        [MenuItem("Tools/Not my Companion/Reset Applicant Pool (seed data)")]
        public static string ResetApplicantPool()
        {
            AssetDatabase.DeleteAsset(PoolPath);
            var pool = CreateOrLoadApplicantPool();
            return $"Recreated {PoolPath} with {pool.applicants.Count} applicants.";
        }

        // ------------------------------------------------------------------
        // Applicant data
        // ------------------------------------------------------------------

        private static ApplicantPool CreateOrLoadApplicantPool()
        {
            var existing = AssetDatabase.LoadAssetAtPath<ApplicantPool>(PoolPath);
            if (existing != null) return existing;

            EnsureAssetFolder(Path.GetDirectoryName(PoolPath));
            var pool = ScriptableObject.CreateInstance<ApplicantPool>();
            pool.applicants = CreateSeedApplicants();
            AssetDatabase.CreateAsset(pool, PoolPath);
            AssetDatabase.SaveAssets();
            // 저장 과정에서 에셋이 다시 임포트되면 위 인스턴스가 파괴될 수 있으므로 다시 불러온다.
            return AssetDatabase.LoadAssetAtPath<ApplicantPool>(PoolPath);
        }

        private static RecordEntry Record(string name, string job, string affiliation, string origin, AppearanceInfo appearance)
        {
            return new RecordEntry { identity = new IdentityInfo(name, job, affiliation, origin), appearance = appearance };
        }

        private static ApplicantDefinition Human(string id, RecordEntry record)
        {
            return new ApplicantDefinition
            {
                id = id,
                trueIdentity = TrueIdentity.Human,
                actualIdentity = record.identity.Clone(),
                visibleAppearance = record.appearance.Clone(),
                submittedDocuments = record.identity.Clone(),
                idCard = Copy(record),
                hasRosterRecord = true,
                rosterRecord = Copy(record),
            };
        }

        private static ApplicantDefinition Doppelganger(string id, RecordEntry mimicked, Action<ApplicantDefinition> flaw)
        {
            var applicant = Human(id, mimicked);
            applicant.trueIdentity = TrueIdentity.Doppelganger;
            applicant.actualIdentity = new IdentityInfo("알 수 없음", "도플갱어", "없음", "알 수 없음");
            flaw(applicant);
            return applicant;
        }

        private static RecordEntry Copy(RecordEntry source)
        {
            return new RecordEntry { identity = source.identity.Clone(), appearance = source.appearance.Clone() };
        }

        private static List<ApplicantDefinition> CreateSeedApplicants()
        {
            var bran = Record("브란", "창병", "잿빛 늑대단", "북부 요새",
                new AppearanceInfo(HairStyle.Short, HairColor.Brown, EyeColor.Gray, BodyBuild.Sturdy, DistinctMark.LeftCheekScar));
            var elis = Record("엘리스", "궁수", "은화살 용병단", "강변 마을",
                new AppearanceInfo(HairStyle.Long, HairColor.Blonde, EyeColor.Green, BodyBuild.Slim, DistinctMark.FaceTattoo));
            var doren = Record("도렌", "방패병", "철벽단", "광산 도시",
                new AppearanceInfo(HairStyle.Shaved, HairColor.Black, EyeColor.Brown, BodyBuild.Large, DistinctMark.CrookedNose));
            var mira = Record("미라", "약초사", "순례자 동맹", "남부 수도원",
                new AppearanceInfo(HairStyle.Bob, HairColor.Red, EyeColor.Blue, BodyBuild.Average, DistinctMark.Freckles));
            var kael = Record("카엘", "검사", "잿빛 늑대단", "국경 마을",
                new AppearanceInfo(HairStyle.Long, HairColor.Black, EyeColor.Brown, BodyBuild.Average, DistinctMark.Earring));
            var seira = Record("세이라", "척후병", "밤까마귀단", "숲 마을",
                new AppearanceInfo(HairStyle.Tied, HairColor.Silver, EyeColor.Gray, BodyBuild.Slim, DistinctMark.NeckScar));
            var osric = Record("오스릭", "도끼병", "철벽단", "북부 요새",
                new AppearanceInfo(HairStyle.Bearded, HairColor.Red, EyeColor.Blue, BodyBuild.Sturdy, DistinctMark.None));
            var rine = Record("리네", "석궁병", "은화살 용병단", "항구 도시",
                new AppearanceInfo(HairStyle.Braided, HairColor.Brown, EyeColor.Green, BodyBuild.Average, DistinctMark.EyePatch));

            var applicants = new List<ApplicantDefinition>
            {
                Human("A01_bran", bran),
                // 생김새 불일치: 서류는 완벽하지만 눈 색이 붉다.
                Doppelganger("A02_elis", elis, a => a.visibleAppearance.eyeColor = EyeColor.Red),
                Human("A03_doren", doren),
                // 서류 불일치: 생김새는 같지만 제출 서류의 직업이 다르다.
                Doppelganger("A04_mira", mira, a => a.submittedDocuments.job = "치유사"),
                Human("A05_kael", kael),
                // 서류 불일치: 신분증의 출신지가 다르다.
                Doppelganger("A06_seira", seira, a => a.idCard.identity.origin = "강변 마을"),
                // 생김새 불일치: 명부에는 붉은 머리로 기록되어 있지만 갈색 머리다. 신분증도 위조됨.
                Doppelganger("A07_osric", osric, a =>
                {
                    a.visibleAppearance.hairColor = HairColor.Brown;
                    a.idCard.appearance.hairColor = HairColor.Brown;
                }),
                Human("A08_rine", rine),
            };

            foreach (var applicant in applicants)
            {
                if (!JudgmentRule.IsConsistent(applicant, out var report))
                    throw new InvalidOperationException($"Seed applicant {applicant.id} is inconsistent: verdict {report.Verdict}");
            }

            return applicants;
        }

        // ------------------------------------------------------------------
        // Scene
        // ------------------------------------------------------------------

        private static int BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // NewScene이 참조되지 않은 에셋을 언로드하므로, 지원자 세트는 씬을 만든 뒤에 불러온다.
            var pool = CreateOrLoadApplicantPool();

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
            SetRefs(recruitmentManager, ("applicantPool", pool), ("adventurerManager", adventurerManager));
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

            // --- 천막 배경 ---
            var tent = Stretch("Tent", root, TentColor);
            for (var i = 0; i < 8; i++)
                Box($"Stripe{i}", tent.rectTransform, new Vector2(-840 + i * 240, 0), new Vector2(70, 1080), TentStripeColor);
            Box("Opening", tent.rectTransform, new Vector2(0, 200), new Vector2(760, 900), OutsideColor);
            Rotate(Box("FlapL", tent.rectTransform, new Vector2(-420, 260), new Vector2(160, 900), FlapColor), -8f);
            Rotate(Box("FlapR", tent.rectTransform, new Vector2(420, 260), new Vector2(160, 900), FlapColor), 8f);
            Box("Pole", tent.rectTransform, new Vector2(0, 520), new Vector2(1920, 40), TentStripeColor);
            Circle("LampGlow", tent.rectTransform, new Vector2(0, 60), new Vector2(1100, 900), new Color(1f, 0.75f, 0.4f, 0.07f));

            // --- 지원자 (테이블 뒤에 서도록 테이블보다 먼저 그린다) ---
            // 화면 비율이 달라도 배치가 유지되도록 위쪽 구석·아래쪽 가운데 기준점에 붙인다.
            var topLeft = AnchorPoint("TopLeftAnchor", root, new Vector2(0f, 1f));
            var topRight = AnchorPoint("TopRightAnchor", root, new Vector2(1f, 1f));

            var portraitRect = NewRect("Applicant", root);
            portraitRect.anchorMin = portraitRect.anchorMax = new Vector2(0.5f, 0f);
            portraitRect.pivot = new Vector2(0.5f, 0f);
            portraitRect.sizeDelta = new Vector2(PortraitView.Width, PortraitView.Height);
            portraitRect.anchoredPosition = new Vector2(0f, 290f);
            var portrait = portraitRect.gameObject.AddComponent<PortraitView>();
            var portraitGroup = portraitRect.gameObject.AddComponent<CanvasGroup>();
            portraitGroup.blocksRaycasts = false;

            // --- 나무 테이블 ---
            var table = NewRect("Table", root);
            table.anchorMin = new Vector2(0f, 0f);
            table.anchorMax = new Vector2(1f, 0f);
            table.pivot = new Vector2(0.5f, 0f);
            table.sizeDelta = new Vector2(0f, 370f);
            table.anchoredPosition = Vector2.zero;
            AddImage(table.gameObject, TableColor);
            var edge = NewRect("Edge", table);
            edge.anchorMin = new Vector2(0f, 1f);
            edge.anchorMax = new Vector2(1f, 1f);
            edge.pivot = new Vector2(0.5f, 1f);
            edge.sizeDelta = new Vector2(0f, 26f);
            AddImage(edge.gameObject, TableEdgeColor);

            var tableArea = AnchorPoint("TableItems", root, new Vector2(0.5f, 0f));

            var rosterItem = TableButton("Item_Roster", tableArea, new Vector2(-700, 180), new Vector2(240, 180), BookColor, "용병단 명부", LightText, 0f);
            var idItem = TableButton("Item_IdCard", tableArea, new Vector2(-300, 190), new Vector2(230, 150), CardColor, "신분증", InkColor, 3f);
            var docItem = TableButton("Item_Documents", tableArea, new Vector2(-10, 175), new Vector2(210, 250), PaperColor, "제출 서류", InkColor, -4f);
            var hire = TableButton("HireStamp", tableArea, new Vector2(520, 180), new Vector2(210, 150), HireColor, "고용", LightText, 0f);
            var reject = TableButton("RejectStamp", tableArea, new Vector2(770, 180), new Vector2(210, 150), RejectColor, "거절", LightText, 0f);

            // --- 벽에 붙은 메모: 진행 상황, 보유 용병 ---
            var header = Text("Header", Box("HeaderNote", topLeft, new Vector2(210, -60), new Vector2(330, 80), PaperColor).rectTransform,
                34, InkColor, TextAlignmentOptions.Center);
            header.fontStyle = FontStyles.Bold;
            var listNote = Box("AdventurerNote", topRight, new Vector2(-230, -270), new Vector2(380, 440), PaperColor);
            Circle("Pin", listNote.rectTransform, new Vector2(0, 205), new Vector2(26, 26), RejectColor);
            var adventurerList = Text("AdventurerList", listNote.rectTransform, 26, InkColor, TextAlignmentOptions.TopLeft, 26f);
            var campButton = Button("CampButton", topLeft, new Vector2(210, -155), new Vector2(330, 70), ButtonColor, "캠프로 돌아가기", LightText, 28);

            // --- 펼친 서류 창 ---
            var docLayer = NewRect("DocumentLayer", root);
            docLayer.anchorMin = Vector2.zero;
            docLayer.anchorMax = Vector2.one;
            docLayer.sizeDelta = Vector2.zero;
            var windows = new[]
            {
                DocumentWindowUi(docLayer, InspectionTarget.Roster, new Vector2(-420, 130)),
                DocumentWindowUi(docLayer, InspectionTarget.IdCard, new Vector2(-80, 90)),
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
            var resultConfirm = Button("ConfirmButton", resultBox.rectTransform, new Vector2(0, -95), new Vector2(360, 80), ButtonColor, "다음 지원자", LightText, 34);
            resultPanel.gameObject.SetActive(false);

            var finishedPanel = Stretch("FinishedPanel", root, DimColor);
            finishedPanel.raycastTarget = true;
            var finishedBox = Box("Box", finishedPanel.rectTransform, new Vector2(0, 40), new Vector2(980, 380), PanelColor);
            var finishedText = Text("FinishedText", finishedBox.rectTransform, 36, LightText, TextAlignmentOptions.Center, 40f, 120f);
            var restart = Button("RestartButton", finishedBox.rectTransform, new Vector2(-210, -120), new Vector2(380, 90), ButtonColor, "처음부터 다시", LightText, 34);
            var finishedCamp = Button("CampButton", finishedBox.rectTransform, new Vector2(210, -120), new Vector2(380, 90), ButtonColor, "캠프로 돌아가기", LightText, 34);
            finishedPanel.gameObject.SetActive(false);

            // --- View 연결 ---
            var view = canvasGo.AddComponent<RecruitmentView>();
            var so = new SerializedObject(view);
            so.FindProperty("gameManager").objectReferenceValue = gameManager;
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
            so.FindProperty("finishedPanel").objectReferenceValue = finishedPanel.gameObject;
            so.FindProperty("finishedText").objectReferenceValue = finishedText;
            so.FindProperty("restartButton").objectReferenceValue = restart.button;
            so.FindProperty("finishedCampButton").objectReferenceValue = finishedCamp.button;
            so.FindProperty("campButton").objectReferenceValue = campButton.button;
            so.FindProperty("adventurerListText").objectReferenceValue = adventurerList;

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
            return pool.applicants.Count;
        }

        private static DocumentWindow DocumentWindowUi(RectTransform parent, InspectionTarget target, Vector2 position)
        {
            var size = new Vector2(620, 440);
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
            bodyRect.offsetMax = new Vector2(-28f, -84f);
            body.lineSpacing = 12f;

            var window = paper.gameObject.AddComponent<DocumentWindow>();
            var so = new SerializedObject(window);
            so.FindProperty("target").enumValueIndex = (int)target;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("bodyText").objectReferenceValue = body;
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
        /// 빌드 씬 목록을 캠프(시작 씬) → 모집 순서로 맞춘다. 아직 만들지 않은 씬은 건너뛰고,
        /// 그 밖에 등록된 씬은 뒤에 그대로 둔다.
        /// </summary>
        internal static void SetBuildScenes()
        {
            var ordered = new[] { CampSceneBuilder.ScenePath, ScenePath }.Where(File.Exists).ToList();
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
        {
            var rt = NewRect(name, parent);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            return AddImage(rt.gameObject, color);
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
            text.text = label;
            return (button, text);
        }

        private static Button TableButton(string name, RectTransform parent, Vector2 position, Vector2 size,
            Color color, string label, Color labelColor, float rotation)
        {
            var b = Button(name, parent, position, size, color, label, labelColor, 30);
            b.label.fontStyle = FontStyles.Bold;
            var shadow = b.button.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            shadow.effectDistance = new Vector2(6f, -6f);
            Rotate(b.button.targetGraphic as Image, rotation);
            return b.button;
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
