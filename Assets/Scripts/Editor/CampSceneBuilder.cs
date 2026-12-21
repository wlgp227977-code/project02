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
    /// 씬 파일을 텍스트로 직접 수정하지 않기 위한 도구다.
    /// </summary>
    public static class CampSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Camp.unity";

        private static readonly Color SkyColor = new Color(0.07f, 0.08f, 0.13f);
        private static readonly Color GroundColor = new Color(0.17f, 0.14f, 0.11f);
        private static readonly Color TentColor = new Color(0.36f, 0.21f, 0.17f);
        private static readonly Color TentDarkColor = new Color(0.26f, 0.14f, 0.12f);
        private static readonly Color LogColor = new Color(0.30f, 0.19f, 0.11f);
        private static readonly Color FlameOuter = new Color(0.93f, 0.42f, 0.13f);
        private static readonly Color FlameInner = new Color(1f, 0.80f, 0.35f);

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

            // --- 밤하늘과 땅 ---
            B.Stretch("Sky", root, SkyColor);
            var ground = B.NewRect("Ground", root);
            ground.anchorMin = new Vector2(0f, 0f);
            ground.anchorMax = new Vector2(1f, 0f);
            ground.pivot = new Vector2(0.5f, 0f);
            ground.sizeDelta = new Vector2(0f, 400f);
            B.AddImage(ground.gameObject, GroundColor);

            var bottom = B.AnchorPoint("BottomAnchor", root, new Vector2(0.5f, 0f));
            var topLeft = B.AnchorPoint("TopLeftAnchor", root, new Vector2(0f, 1f));
            var top = B.AnchorPoint("TopAnchor", root, new Vector2(0.5f, 1f));

            // --- 모집 천막 (오른쪽) ---
            var tent = B.Box("RecruitTent", bottom, new Vector2(560, 560), new Vector2(460, 340), TentColor);
            B.Box("Door", tent.rectTransform, new Vector2(0, -70), new Vector2(150, 200), TentDarkColor);
            B.Rotate(B.Box("RoofL", tent.rectTransform, new Vector2(-118, 200), new Vector2(290, 50), TentDarkColor), 24f);
            B.Rotate(B.Box("RoofR", tent.rectTransform, new Vector2(118, 200), new Vector2(290, 50), TentDarkColor), -24f);
            var recruit = B.Button("RecruitButton", bottom, new Vector2(560, 330), new Vector2(380, 90), B.ButtonColor, "모집 천막으로", B.LightText, 32);

            // --- 모닥불 (가운데) ---
            B.Circle("Glow", bottom, new Vector2(0, 420), new Vector2(900, 640), new Color(1f, 0.6f, 0.25f, 0.08f));
            B.Rotate(B.Box("LogA", bottom, new Vector2(0, 400), new Vector2(240, 34), LogColor), 14f);
            B.Rotate(B.Box("LogB", bottom, new Vector2(0, 400), new Vector2(240, 34), LogColor), -14f);
            B.Circle("FlameOuter", bottom, new Vector2(0, 470), new Vector2(130, 170), FlameOuter);
            B.Circle("FlameInner", bottom, new Vector2(0, 455), new Vector2(70, 100), FlameInner);

            // --- 제목과 메모 ---
            var title = B.Text("Title", B.Box("TitleBand", top, new Vector2(0, -60), new Vector2(360, 80), new Color(0f, 0f, 0f, 0.35f)).rectTransform,
                40, B.LightText, TextAlignmentOptions.Center);
            title.text = "캠프";
            title.fontStyle = FontStyles.Bold;

            var gold = B.Text("GoldText", B.Box("GoldNote", topLeft, new Vector2(210, -60), new Vector2(330, 80), B.PaperColor).rectTransform,
                34, B.InkColor, TextAlignmentOptions.Center);
            gold.fontStyle = FontStyles.Bold;
            var summary = B.Text("SummaryText", B.Box("SummaryNote", topLeft, new Vector2(210, -180), new Vector2(330, 120), B.PaperColor).rectTransform,
                30, B.InkColor, TextAlignmentOptions.Center, 12f);

            // --- View 연결 ---
            var view = canvasGo.AddComponent<CampView>();
            B.SetRefs(view, ("goldText", gold), ("summaryText", summary), ("recruitButton", recruit.button));

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException($"Failed to save scene {ScenePath}");

            B.SetBuildScenes();
            return $"Built {ScenePath}. Build scenes: {string.Join(", ", Array.ConvertAll(EditorBuildSettings.scenes, s => s.path))}";
        }
    }
}
