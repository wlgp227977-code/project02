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
    /// <summary>던전 씬(암흑 배경과 스테이지 원, 파티 구성)을 에디터 API로 생성한다. 스테이지 수와 배치는 임시다.</summary>
    public static class DungeonSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Dungeon.unity";

        private const float StageSize = 150f;
        private const float SlotWidth = 230f;
        private const float SlotHeight = 176f;

        private static readonly Color DarkColor = new Color(0.012f, 0.010f, 0.016f);
        private static readonly Color LitColor = new Color(1f, 0.72f, 0.34f);
        private static readonly Color LitText = new Color(0.22f, 0.10f, 0.04f);
        private static readonly Color WideLight = new Color(1f, 0.48f, 0.16f, 0.30f);
        private static readonly Color NearLight = new Color(1f, 0.60f, 0.24f, 0.65f);
        private static readonly Color UnlitColor = new Color(0.055f, 0.050f, 0.065f);
        private static readonly Color UnlitText = new Color(0.13f, 0.12f, 0.15f);

        /// <summary>1번부터 순서대로, 화면 가운데 기준 좌표. 오른쪽 용병 목록(폭 430)과 아래쪽 바를 피해 놓는다.</summary>
        private static readonly Vector2[] StagePositions =
        {
            new Vector2(-780, -110), new Vector2(-500, 150), new Vector2(-220, -30), new Vector2(60, 210), new Vector2(340, 50),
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

            var tooltip = BuildStageTooltip(stages);

            var topLeft = B.AnchorPoint("TopLeftAnchor", select, new Vector2(0f, 1f));
            var camp = B.Button("CampButton", topLeft, new Vector2(190, -60), new Vector2(300, 68), B.ButtonColor, "common.back_to_camp", B.LightText, 30);

            var bottom = B.AnchorPoint("BottomAnchor", select, new Vector2(0.5f, 0f));
            var noticeRect = B.NewRect("Notice", bottom);
            noticeRect.anchoredPosition = new Vector2(-215f, CampSceneBuilder.BarHeight + 50f); // 용병 목록을 뺀 자리의 가운데
            noticeRect.sizeDelta = new Vector2(1200f, 60f);
            var notice = B.Text("Label", noticeRect, 34, B.LightText, TextAlignmentOptions.Center);

            PartySetupUi(select);

            // 1번 스테이지만 들어갈 수 있다. 마우스를 올렸을 때의 빛은 StageHoverGlow가 맡는다.
            var firstStage = circles[0].gameObject.AddComponent<Button>();
            firstStage.transition = Selectable.Transition.None;

            var (battle, map) = BattleUiBuilder.Build(root, BattleUiBuilder.BuildStage(camera, root));

            var shop = SupplyShopBuilder.Build(root);
            var expeditionResult = CampSceneBuilder.ExpeditionResultUi(root);

            var blackout = B.Stretch("Blackout", root, Color.black);
            blackout.raycastTarget = true;
            var blackoutGroup = blackout.gameObject.AddComponent<CanvasGroup>();

            var view = canvas.gameObject.AddComponent<DungeonView>();
            B.SetRefs(view, ("stageSelect", select.gameObject), ("stageTooltip", tooltip), ("firstStageButton", firstStage), ("campButton", camp.button), ("noticeText", notice),
                ("mapView", map), ("battleView", battle), ("supplyShop", shop), ("expeditionResult", expeditionResult), ("blackout", blackoutGroup));
            B.SetRefArray(view, "stageCircles", circles);
            B.SetRefArray(view, "stageLights", wide, near);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException($"Failed to save scene {ScenePath}");

            B.SetBuildScenes();
            AssetDatabase.SaveAssets();
            return $"Built {ScenePath}.";
        }

        /// <summary>스테이지의 원 옆에 뜨는 정보. 자리는 DungeonView가 정한다.</summary>
        private static SkillTooltip BuildStageTooltip(RectTransform stages)
        {
            var tooltip = BattleUiBuilder.BuildSkillTooltip(stages);
            tooltip.name = "StageTooltip";
            var rect = (RectTransform)tooltip.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(560f, 0f);
            rect.GetComponent<Image>().color = new Color(0.05f, 0.04f, 0.035f, 0.94f); // 다른 스테이지의 원을 가린다.
            var layout = rect.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 14, 16);
            layout.spacing = 6f;
            rect.Find("Name").GetComponent<TMP_Text>().fontSize = 30f;
            var detail = rect.Find("Detail").GetComponent<TMP_Text>();
            detail.fontSize = 23f;
            detail.lineSpacing = 12f;
            return tooltip;
        }

        /// <summary>씬을 새로 만들지 않고, 지금 던전 씬의 스테이지 정보 창만 새로 만든다.</summary>
        [MenuItem("Tools/Not my Companion/18. Rebuild Stage Tooltip In Dungeon Scene")]
        public static string RebuildStageTooltip()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var view = UnityEngine.Object.FindAnyObjectByType<DungeonView>(FindObjectsInactive.Include)
                       ?? throw new InvalidOperationException("던전 씬에 DungeonView가 없습니다.");
            var stages = (RectTransform)view.transform.Find("StageSelect/Stages");
            var old = stages.Find("StageTooltip");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            B.SetRefs(view, ("stageTooltip", BuildStageTooltip(stages)));
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("던전 씬을 저장하지 못했습니다.");
            return "Rebuilt the stage tooltip.";
        }

        /// <summary>오른쪽 보유 용병 목록과 아래쪽 바의 파티 4칸.</summary>
        private static void PartySetupUi(RectTransform select)
        {
            var (roster, rosterHeader, content, empty) = B.RosterPanel(select, CampSceneBuilder.BarHeight, CampSceneBuilder.RosterBackColor, "camp.roster_empty");
            var dropHighlight = CampSceneBuilder.RosterDropArea(roster);
            dropHighlight.SetActive(false); // 파티 용병을 끌 때 PartySetupView가 켠다

            var bar = CampSceneBuilder.BottomBar(select, CampSceneBuilder.BarHeight);
            var center = B.AnchorPoint("CenterAnchor", bar, new Vector2(0.5f, 0.5f));
            var partyHeader = B.Text("PartyHeader", B.Box("PartyHeaderArea", center, new Vector2(-600, 0), new Vector2(200, 50), Color.clear).rectTransform,
                30, new Color(0.75f, 0.69f, 0.60f), TextAlignmentOptions.Right);

            // 오른쪽이 1열(최전방)
            var slots = new PartySlotView[4];
            for (var rank = 1; rank <= 4; rank++)
                slots[rank - 1] = PartySlot(center, rank, new Vector2((2.5f - rank) * (SlotWidth + 10f), 0f));

            var view = select.gameObject.AddComponent<PartySetupView>();
            B.SetRefs(view, ("rosterHeader", rosterHeader), ("rosterContent", content), ("rosterEmptyText", empty),
                ("rosterDropHighlight", dropHighlight), ("partyHeader", partyHeader),
                ("detail", CampSceneBuilder.DetailUi(select, false)));
            B.SetRefArray(view, "partySlots", slots);
        }

        /// <summary>파티 한 칸. 끌어 놓기 대상이자 끌기 시작점이고, 누르면 칸 위에 세부창과 빼기 버튼이 나온다.</summary>
        private static PartySlotView PartySlot(RectTransform parent, int rank, Vector2 position)
        {
            var background = B.Box($"PartySlot{rank}", parent, position, new Vector2(SlotWidth, SlotHeight), Color.white);
            background.raycastTarget = true;
            var rt = background.rectTransform;
            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var outline = background.gameObject.AddComponent<Outline>();
            outline.effectColor = CampSceneBuilder.BarEdge;
            outline.effectDistance = new Vector2(2f, -2f);

            background.gameObject.AddComponent<CampDropTarget>().Set(CampDropZone.Party, rank);
            background.gameObject.AddComponent<CampDragItem>();

            var rankText = CampSceneBuilder.TopText("Rank", rt, 4, 28, 24, B.LightText, TextAlignmentOptions.TopLeft);
            rankText.fontStyle = FontStyles.Bold;
            var warning = CampSceneBuilder.TopText("Warning", rt, 6, 26, 20, new Color(0.93f, 0.45f, 0.38f), TextAlignmentOptions.TopRight);
            SceneText.Set(warning, "camp.party.out_of_range");

            var face = B.NewRect("FaceArea", rt);
            face.anchorMin = face.anchorMax = new Vector2(0.5f, 1f);
            face.pivot = new Vector2(0.5f, 1f);
            face.anchoredPosition = new Vector2(0f, -34f);
            face.sizeDelta = new Vector2(84f, 84f);

            var name = CampSceneBuilder.TopText("Name", rt, 120, 28, 24, B.LightText, TextAlignmentOptions.Top);
            name.fontStyle = FontStyles.Bold;
            var role = CampSceneBuilder.TopText("Role", rt, 148, 24, 20, new Color(0.75f, 0.69f, 0.60f), TextAlignmentOptions.Top);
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
    }
}
