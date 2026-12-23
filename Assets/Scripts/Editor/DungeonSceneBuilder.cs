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
    /// <summary>던전 씬(암흑 배경과 스테이지 원)을 에디터 API로 생성한다. 스테이지 수와 배치는 임시다.</summary>
    public static class DungeonSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Dungeon.unity";

        private const float StageSize = 150f;

        private static readonly Color DarkColor = new Color(0.012f, 0.010f, 0.016f);
        private static readonly Color LitColor = new Color(1f, 0.72f, 0.34f);
        private static readonly Color LitText = new Color(0.22f, 0.10f, 0.04f);
        private static readonly Color WideLight = new Color(1f, 0.48f, 0.16f, 0.30f);
        private static readonly Color NearLight = new Color(1f, 0.60f, 0.24f, 0.65f);
        private static readonly Color UnlitColor = new Color(0.055f, 0.050f, 0.065f);
        private static readonly Color UnlitText = new Color(0.13f, 0.12f, 0.15f);

        /// <summary>1번부터 순서대로, 화면 가운데 기준 좌표.</summary>
        private static readonly Vector2[] StagePositions =
        {
            new Vector2(-640, -200), new Vector2(-320, 60), new Vector2(0, -120), new Vector2(320, 120), new Vector2(640, -40),
        };

        [MenuItem("Tools/Not my Companion/4. Build Dungeon Scene")]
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

            var canvas = CampSceneBuilder.NewCanvas("Canvas");
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var root = (RectTransform)canvas.transform;

            // 스테이지 선택 화면. 전투는 UI 뒤의 월드에 그려지므로 탐험하는 동안 통째로 끈다.
            var select = B.StretchRect("StageSelect", root);
            B.Stretch("Darkness", select, DarkColor);

            // 불빛은 다른 스테이지의 원보다 뒤에 깔리도록 먼저 만든다.
            var lights = B.AnchorPoint("Lights", select, new Vector2(0.5f, 0.5f));
            var wide = B.Box("WideLight", lights, StagePositions[0], Vector2.one * 900f, WideLight);
            var near = B.Box("NearLight", lights, StagePositions[0], Vector2.one * 380f, NearLight);

            var stages = B.AnchorPoint("Stages", select, new Vector2(0.5f, 0.5f));
            var circles = new Image[StagePositions.Length];
            for (var i = 0; i < circles.Length; i++)
            {
                var lit = i == 0;
                circles[i] = B.Box($"Stage{i + 1}", stages, StagePositions[i], Vector2.one * StageSize, lit ? LitColor : UnlitColor);
                circles[i].raycastTarget = true;
                circles[i].gameObject.AddComponent<StageHoverGlow>();
                var number = B.Text("Number", circles[i].rectTransform, 60, lit ? LitText : UnlitText, TextAlignmentOptions.Center);
                number.text = (i + 1).ToString();
                number.fontStyle = FontStyles.Bold;
            }

            var topLeft = B.AnchorPoint("TopLeftAnchor", select, new Vector2(0f, 1f));
            var camp = B.Button("CampButton", topLeft, new Vector2(190, -60), new Vector2(300, 68), B.ButtonColor, "common.back_to_camp", B.LightText, 30);

            var bottom = B.AnchorPoint("BottomAnchor", select, new Vector2(0.5f, 0f));
            var noticeRect = B.NewRect("Notice", bottom);
            noticeRect.anchoredPosition = new Vector2(0f, 90f);
            noticeRect.sizeDelta = new Vector2(1200f, 60f);
            var notice = B.Text("Label", noticeRect, 34, B.LightText, TextAlignmentOptions.Center);

            // 1번 스테이지만 들어갈 수 있다. 마우스를 올렸을 때의 빛은 StageHoverGlow가 맡는다.
            var firstStage = circles[0].gameObject.AddComponent<Button>();
            firstStage.transition = Selectable.Transition.None;

            var (battle, map) = BattleUiBuilder.Build(root, BattleUiBuilder.BuildStage(camera, root));

            var blackout = B.Stretch("Blackout", root, Color.black);
            blackout.raycastTarget = true;
            var blackoutGroup = blackout.gameObject.AddComponent<CanvasGroup>();

            var view = canvas.gameObject.AddComponent<DungeonView>();
            B.SetRefs(view, ("stageSelect", select.gameObject), ("firstStageButton", firstStage), ("campButton", camp.button), ("noticeText", notice),
                ("mapView", map), ("battleView", battle), ("blackout", blackoutGroup));
            B.SetRefArray(view, "stageCircles", circles);
            B.SetRefArray(view, "stageLights", wide, near);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException($"Failed to save scene {ScenePath}");

            B.SetBuildScenes();
            AssetDatabase.SaveAssets();
            return $"Built {ScenePath}.";
        }
    }
}
