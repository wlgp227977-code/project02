using System;
using System.IO;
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
    /// 캠프 씬(게임 시작 화면)을 에디터 API로 생성한다. 아트는 임시 도형이다.
    /// 배경 하늘·마을 실루엣은 Background 아래에, 건물은 Buildings 아래에 모아 두어 나중에 그림으로 바꿔 끼우기 쉽게 한다.
    /// </summary>
    public static class CampSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Camp.unity";

        private const float BarHeight = 110f;
        private const float RosterWidth = 430f;

        private static readonly Color SkyTop = new Color(0.08f, 0.05f, 0.07f);
        private static readonly Color SkyGlow = new Color(0.55f, 0.16f, 0.11f);
        private static readonly Color FarHills = new Color(0.13f, 0.07f, 0.08f);
        private static readonly Color GroundColor = new Color(0.15f, 0.11f, 0.10f);
        private static readonly Color WallColor = new Color(0.22f, 0.15f, 0.14f);
        private static readonly Color WallDark = new Color(0.17f, 0.11f, 0.11f);
        private static readonly Color RoofColor = new Color(0.12f, 0.08f, 0.08f);
        private static readonly Color WindowLit = new Color(0.95f, 0.55f, 0.22f);
        private static readonly Color TentColor = new Color(0.42f, 0.22f, 0.16f);
        private static readonly Color TentDark = new Color(0.28f, 0.14f, 0.11f);
        private static readonly Color LogColor = new Color(0.30f, 0.19f, 0.11f);
        private static readonly Color FlameOuter = new Color(0.93f, 0.42f, 0.13f);
        private static readonly Color FlameInner = new Color(1f, 0.80f, 0.35f);
        private static readonly Color BarColor = new Color(0.09f, 0.07f, 0.06f);
        private static readonly Color BarEdge = new Color(0.35f, 0.24f, 0.15f);
        private static readonly Color PanelBack = new Color(0.10f, 0.08f, 0.07f, 0.92f);
        private static readonly Color PlateColor = new Color(0.08f, 0.06f, 0.05f, 0.85f);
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

            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)canvasGo.transform;

            // --- 배경: 붉은 저녁 하늘, 먼 언덕, 땅 ---
            var background = B.Stretch("Background", root, SkyTop).rectTransform;
            var bgBottom = B.AnchorPoint("BottomAnchor", background, new Vector2(0.5f, 0f));
            for (var i = 0; i < 5; i++)
                B.Box($"Glow{i}", bgBottom, new Vector2(0, 470 + i * 60), new Vector2(3000, 120), new Color(SkyGlow.r, SkyGlow.g, SkyGlow.b, 0.30f - i * 0.055f));
            B.Circle("HillA", bgBottom, new Vector2(-620, 400), new Vector2(1100, 380), FarHills);
            B.Circle("HillB", bgBottom, new Vector2(300, 390), new Vector2(1400, 330), FarHills);
            var ground = B.NewRect("Ground", background);
            ground.anchorMin = new Vector2(0f, 0f);
            ground.anchorMax = new Vector2(1f, 0f);
            ground.pivot = new Vector2(0.5f, 0f);
            ground.sizeDelta = new Vector2(0f, 420f);
            B.AddImage(ground.gameObject, GroundColor);

            // --- 마을 건물: 모집 천막(왼쪽 아래) + 기능을 붙일 건물 5개 ---
            // 좌표는 화면 아래 가운데 기준. 오른쪽 용병 목록(폭 430)을 피해 x는 520보다 왼쪽에 둔다.
            var buildings = B.AnchorPoint("Buildings", root, new Vector2(0.5f, 0f));
            Building(buildings, "Building_Infirmary", "치료소", new Vector2(-420, 480), new Vector2(230, 260), 2);
            Building(buildings, "Building_Dungeon", "던전 입구", new Vector2(-130, 500), new Vector2(280, 360), 3);
            Building(buildings, "Building_Empty1", "미정", new Vector2(170, 460), new Vector2(210, 280), 2);
            Building(buildings, "Building_Empty2", "미정", new Vector2(390, 430), new Vector2(190, 240), 1);
            Building(buildings, "Building_Empty3", "미정", new Vector2(-830, 600), new Vector2(160, 210), 1);

            // 모닥불
            B.Circle("FireGlow", buildings, new Vector2(-300, 210), new Vector2(520, 300), new Color(1f, 0.55f, 0.22f, 0.10f));
            B.Rotate(B.Box("LogA", buildings, new Vector2(-300, 175), new Vector2(170, 26), LogColor), 14f);
            B.Rotate(B.Box("LogB", buildings, new Vector2(-300, 175), new Vector2(170, 26), LogColor), -14f);
            B.Circle("FlameOuter", buildings, new Vector2(-300, 222), new Vector2(90, 120), FlameOuter);
            B.Circle("FlameInner", buildings, new Vector2(-300, 212), new Vector2(48, 70), FlameInner);

            var tent = Tent(buildings, new Vector2(-700, 290));

            // --- 왼쪽 위 현판 ---
            var topLeft = B.AnchorPoint("TopLeftAnchor", root, new Vector2(0f, 1f));
            var plate = B.Box("CampPlate", topLeft, new Vector2(230, -56), new Vector2(400, 76), PlateColor);
            var title = B.Text("Title", plate.rectTransform, 38, B.LightText, TextAlignmentOptions.Center);
            title.text = "캠프";
            title.fontStyle = FontStyles.Bold;

            // --- 오른쪽 보유 용병 목록 ---
            var roster = B.NewRect("RosterPanel", root);
            roster.anchorMin = new Vector2(1f, 0f);
            roster.anchorMax = new Vector2(1f, 1f);
            roster.pivot = new Vector2(1f, 0.5f);
            roster.offsetMin = new Vector2(-RosterWidth, BarHeight);
            roster.offsetMax = Vector2.zero;
            var rosterImage = B.AddImage(roster.gameObject, PanelBack);
            rosterImage.raycastTarget = true;

            var rosterHeader = B.Text("Header", roster, 32, B.LightText, TextAlignmentOptions.Left, 22f);
            rosterHeader.rectTransform.anchorMin = new Vector2(0f, 1f);
            rosterHeader.rectTransform.offsetMin = new Vector2(22f, -70f);
            rosterHeader.rectTransform.offsetMax = new Vector2(-22f, -10f);
            rosterHeader.fontStyle = FontStyles.Bold;

            var viewport = B.NewRect("Viewport", roster);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(12f, 12f);
            viewport.offsetMax = new Vector2(-12f, -78f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var viewportImage = B.AddImage(viewport.gameObject, Color.clear);
            viewportImage.raycastTarget = true; // 빈 곳에서도 스크롤되도록

            var content = B.NewRect("Content", viewport);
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
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = roster.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            var empty = B.Text("EmptyText", viewport, 26, new Color(0.75f, 0.69f, 0.60f), TextAlignmentOptions.Top, 20f);
            empty.text = "아직 고용한 용병이 없다.\n모집 천막에서 지원자를 심사하자.";

            // --- 용병 상세 ---
            var detail = B.Box("DetailPanel", buildings, new Vector2(-220, 600), new Vector2(820, 470), B.PanelColor);
            detail.raycastTarget = true;
            var detailOutline = detail.gameObject.AddComponent<Outline>();
            detailOutline.effectColor = BarEdge;
            detailOutline.effectDistance = new Vector2(3f, -3f);

            var frame = B.Box("PortraitFrame", detail.rectTransform, new Vector2(-220, -10), new Vector2(320, 400), new Color(0.11f, 0.08f, 0.07f));
            frame.gameObject.AddComponent<RectMask2D>();
            var portraitRect = B.NewRect("Portrait", frame.rectTransform);
            portraitRect.anchorMin = portraitRect.anchorMax = new Vector2(0.5f, 0f);
            portraitRect.pivot = new Vector2(0.5f, 0f);
            portraitRect.sizeDelta = new Vector2(PortraitView.Width, PortraitView.Height);
            portraitRect.localScale = Vector3.one * 0.62f;
            portraitRect.anchoredPosition = new Vector2(0f, 400f - PortraitView.Height * 0.62f);
            var detailPortrait = portraitRect.gameObject.AddComponent<PortraitView>();

            var detailName = B.Text("Name", detail.rectTransform, 40, B.LightText, TextAlignmentOptions.TopLeft);
            detailName.rectTransform.offsetMin = new Vector2(420f, 360f);
            detailName.rectTransform.offsetMax = new Vector2(-70f, -24f);
            detailName.fontStyle = FontStyles.Bold;
            var detailInfo = B.Text("Info", detail.rectTransform, 28, B.LightText, TextAlignmentOptions.TopLeft);
            detailInfo.rectTransform.offsetMin = new Vector2(420f, 30f);
            detailInfo.rectTransform.offsetMax = new Vector2(-30f, -100f);
            detailInfo.lineSpacing = 18f;
            var close = B.Button("CloseButton", detail.rectTransform, new Vector2(370, 195), new Vector2(54, 50), B.RejectColor, "X", B.LightText, 28);

            // --- 아래쪽 바: 골드 · 탐험 · 모집 ---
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
            B.Circle("Coin", barLeft, new Vector2(60, 0), new Vector2(46, 46), new Color(0.85f, 0.66f, 0.25f));
            var gold = B.Text("GoldText", B.Box("GoldArea", barLeft, new Vector2(210, 0), new Vector2(260, 70), Color.clear).rectTransform,
                36, B.LightText, TextAlignmentOptions.Left);
            var expedition = B.Button("ExpeditionButton", barCenter, new Vector2(0, 0), new Vector2(440, 80), ExpeditionColor, "탐험 다녀오기", B.LightText, 36);
            expedition.label.fontStyle = FontStyles.Bold;
            var barRecruit = B.Button("RecruitButton", barRight, new Vector2(-200, 0), new Vector2(320, 76), B.ButtonColor, "모집 천막", B.LightText, 32);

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
            so.ApplyModifiedPropertiesWithoutUndo();

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException($"Failed to save scene {ScenePath}");

            B.SetBuildScenes();
            AssetDatabase.SaveAssets();
            return $"Built {ScenePath}. Build scenes: {string.Join(", ", Array.ConvertAll(EditorBuildSettings.scenes, s => s.path))}";
        }

        /// <summary>지붕·벽·불 켜진 창문과 이름판으로 된 임시 건물. 아직 기능이 없어 누를 수 없다.</summary>
        private static void Building(RectTransform parent, string name, string label, Vector2 position, Vector2 size, int windows)
        {
            var group = B.AnchorPoint(name, parent, new Vector2(0.5f, 0.5f));
            group.anchoredPosition = position;

            var roofSize = size.x * 0.74f;
            B.Rotate(B.Box("Roof", group, new Vector2(0, size.y * 0.5f), new Vector2(roofSize, roofSize), RoofColor), 45f);
            B.Box("Wall", group, Vector2.zero, size, WallColor);
            B.Box("Door", group, new Vector2(0, -size.y * 0.5f + 45), new Vector2(54, 90), WallDark);
            for (var i = 0; i < windows; i++)
            {
                var x = (i - (windows - 1) * 0.5f) * 62f;
                B.Box($"Window{i}", group, new Vector2(x, size.y * 0.18f), new Vector2(34, 46), WindowLit);
            }

            Nameplate(group, label, new Vector2(0, -size.y * 0.5f - 26));
        }

        /// <summary>모집 천막. 누르면 모집 씬으로 간다.</summary>
        private static Button Tent(RectTransform parent, Vector2 position)
        {
            var group = B.AnchorPoint("Building_RecruitTent", parent, new Vector2(0.5f, 0.5f));
            group.anchoredPosition = position;

            var body = B.Box("Body", group, Vector2.zero, new Vector2(380, 230), TentColor);
            body.raycastTarget = true;
            B.Rotate(B.Box("RoofL", group, new Vector2(-98, 150), new Vector2(250, 44), TentDark), 26f);
            B.Rotate(B.Box("RoofR", group, new Vector2(98, 150), new Vector2(250, 44), TentDark), -26f);
            B.Box("Door", group, new Vector2(0, -35), new Vector2(120, 160), TentDark);
            B.Box("Lamp", group, new Vector2(0, 60), new Vector2(30, 30), WindowLit);

            var button = body.gameObject.AddComponent<Button>();
            button.targetGraphic = body;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.25f, 1.2f, 1.1f);
            button.colors = colors;

            Nameplate(group, "모집 천막", new Vector2(0, -145));
            return button;
        }

        private static void Nameplate(RectTransform parent, string label, Vector2 position)
        {
            var plate = B.Box("Nameplate", parent, position, new Vector2(Mathf.Max(130, label.Length * 34 + 40), 42), PlateColor);
            var text = B.Text("Label", plate.rectTransform, 26, B.LightText, TextAlignmentOptions.Center);
            text.text = label;
        }
    }
}
