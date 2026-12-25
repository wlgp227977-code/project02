using System;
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
    /// <summary>시작화면 씬(게임을 켜면 처음 나오는 화면)을 에디터 API로 생성한다.</summary>
    public static class TitleSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Title.unity";

        private const string BackgroundPath = "Assets/Imported/Title/title_background.png";
        private const string LogoPath = "Assets/Imported/UI Image/게임타이틀.png";
        private const string ButtonPath = "Assets/Imported/UI Image/나무버튼.png";

        private const float MenuX = 480f; // 화면 왼쪽 끝에서 로고와 버튼의 가운데까지

        private static readonly Color DarkTint = new Color(0.80f, 0.78f, 0.80f);
        private static readonly Color WarmTint = new Color(1f, 0.90f, 0.74f);
        private static readonly Color PressedTint = new Color(0.66f, 0.58f, 0.50f);
        private static readonly Color Orange = new Color(0.90f, 0.56f, 0.24f);
        private static readonly Color SlotColor = new Color(0.09f, 0.07f, 0.07f);

        [MenuItem("Tools/Not my Companion/7. Build Title Scene")]
        public static string Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            cameraGo.AddComponent<AudioListener>();

            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            var input = eventSystemGo.AddComponent<InputSystemUIInputModule>();
            B.AssignProjectUiActions(input);
            input.deselectOnBackgroundClick = false; // 빈 곳을 눌러도 키보드 선택이 풀리지 않게 한다.

            var canvas = CampSceneBuilder.NewCanvas("Canvas");
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var root = (RectTransform)canvas.transform;

            // 배경은 비율을 지키며 화면을 가득 채운다. 남는 부분은 화면 밖으로 잘린다.
            var background = B.Stretch("Background", root, Color.white);
            background.sprite = BuildingOutlineBaker.ImportSprite(BackgroundPath, false);
            var fitter = background.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 1920f / 1080f;

            // --- 로고와 메뉴: 화면 비율이 달라져도 왼쪽에 붙는다 ---
            var left = B.AnchorPoint("Menu", root, new Vector2(0f, 0.5f));
            var menu = left.gameObject.AddComponent<CanvasGroup>();
            var logo = B.Box("Logo", left, new Vector2(MenuX, 262f), new Vector2(880f, 440f), Color.white);
            logo.sprite = BuildingOutlineBaker.ImportSprite(LogoPath, false);
            logo.preserveAspect = true;
            var start = WoodButton("StartButton", left, new Vector2(MenuX, -46f), "title.start");
            var options = WoodButton("OptionsButton", left, new Vector2(MenuX, -184f), "title.options");
            var quit = WoodButton("QuitButton", left, new Vector2(MenuX, -322f), "title.quit");

            var optionsUi = OptionsUi(root, true);
            var quitUi = QuitUi(root);

            var view = canvas.gameObject.AddComponent<TitleView>();
            B.SetRefs(view, ("inputModule", input), ("menu", menu),
                ("startButton", start), ("optionsButton", options), ("quitButton", quit),
                ("optionsPanel", optionsUi.panel), ("optionsFirst", optionsUi.volume), ("optionsCloseButton", optionsUi.close),
                ("quitPanel", quitUi.panel), ("quitConfirmButton", quitUi.confirm), ("quitCancelButton", quitUi.cancel));

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException($"Failed to save scene {ScenePath}");

            B.SetBuildScenes();
            AssetDatabase.SaveAssets();
            return $"Built {ScenePath}. Build scenes: {string.Join(", ", Array.ConvertAll(EditorBuildSettings.scenes, s => s.path))}";
        }

        /// <summary>옵션 창. Esc 창(PauseMenuBuilder)도 함께 쓰지만 언어는 시작화면에만 둔다. 처음에는 닫혀 있다.</summary>
        internal static (GameObject panel, Slider volume, Toggle fullscreen, Button previous, Button next, Button close) OptionsUi(RectTransform root, bool withLanguage = false)
        {
            var extra = withLanguage ? 50f : 0f; // 언어 한 줄(100)만큼 창을 위아래로 늘린다.
            var (optionsDim, optionsBox) = Window("OptionsPanel", root, new Vector2(860f, 580f + extra * 2f), "title.options");
            var volume = Row(optionsBox, 110f + extra, "title.options.volume");
            var slider = VolumeSlider(volume, new Vector2(130f, 0f), new Vector2(330f, 40f));
            var volumeText = Value("Value", volume, new Vector2(355f, 0f), 100f);
            var fullscreen = CheckBox(Row(optionsBox, 10f + extra, "title.options.fullscreen"), new Vector2(-13f, 0f));
            var resolution = Row(optionsBox, -90f + extra, "title.options.resolution");
            var previous = PanelButton("Previous", resolution, new Vector2(-5f, 0f), new Vector2(60f, 60f), B.ButtonColor, "<");
            var resolutionText = Value("Value", resolution, new Vector2(185f, 0f), 300f);
            var next = PanelButton("Next", resolution, new Vector2(375f, 0f), new Vector2(60f, 60f), B.ButtonColor, ">");
            var close = PanelButton("CloseButton", optionsBox, new Vector2(0f, -215f - extra), new Vector2(240f, 70f), B.ButtonColor, "title.options.close");
            var optionsPanel = optionsDim.AddComponent<OptionsPanel>();
            B.SetRefs(optionsPanel, ("volumeSlider", slider), ("volumeText", volumeText), ("fullscreenToggle", fullscreen),
                ("previousResolutionButton", previous), ("nextResolutionButton", next), ("resolutionText", resolutionText));
            if (withLanguage)
            {
                var language = Row(optionsBox, -190f + extra, "title.options.language");
                var previousLanguage = PanelButton("Previous", language, new Vector2(-5f, 0f), new Vector2(60f, 60f), B.ButtonColor, "<");
                var languageText = Value("Value", language, new Vector2(185f, 0f), 300f);
                var nextLanguage = PanelButton("Next", language, new Vector2(375f, 0f), new Vector2(60f, 60f), B.ButtonColor, ">");
                B.SetRefs(optionsPanel, ("previousLanguageButton", previousLanguage), ("nextLanguageButton", nextLanguage), ("languageText", languageText));
            }

            optionsDim.SetActive(false);
            return (optionsDim, slider, fullscreen, previous, next, close);
        }

        /// <summary>종료 확인 창. Esc 창도 함께 쓴다. 처음에는 닫혀 있다.</summary>
        internal static (GameObject panel, Button confirm, Button cancel) QuitUi(RectTransform root)
        {
            var (quitDim, quitBox) = Window("QuitPanel", root, new Vector2(640f, 300f), "title.quit.confirm");
            var quitConfirm = PanelButton("ConfirmButton", quitBox, new Vector2(-140f, -70f), new Vector2(240f, 70f), B.RejectColor, "title.quit");
            var quitCancel = PanelButton("CancelButton", quitBox, new Vector2(140f, -70f), new Vector2(240f, 70f), B.ButtonColor, "common.cancel");
            quitDim.SetActive(false);
            return (quitDim, quitConfirm, quitCancel);
        }

        /// <summary>나무판 그림(2172x724) 버튼. 그림 둘레의 투명한 여백은 눌리지 않는다.</summary>
        internal static Button WoodButton(string name, RectTransform parent, Vector2 position, string label)
        {
            const float scale = 0.225f;
            var image = B.Box(name, parent, position, new Vector2(2172f, 724f) * scale, Color.white);
            image.sprite = BuildingOutlineBaker.ImportSprite(ButtonPath, false);
            image.raycastTarget = true;
            image.raycastPadding = new Vector4(45f, 84f, 52f, 122f) * scale; // 왼쪽, 아래, 오른쪽, 위

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Tint(button, DarkTint, WarmTint, PressedTint);

            var text = B.Text("Label", image.rectTransform, 44, B.LightText, TextAlignmentOptions.Center);
            text.rectTransform.anchoredPosition = new Vector2(0f, -19f * scale); // 나무판은 그림 가운데보다 조금 아래에 있다.
            text.fontStyle = FontStyles.Bold;
            SceneText.Set(text, label);
            return button;
        }

        /// <summary>뒤를 어둡게 가리는 막과 가운데 창. 제목은 창 위쪽에 놓는다.</summary>
        private static (GameObject dim, RectTransform box) Window(string name, RectTransform root, Vector2 size, string title)
        {
            var dim = B.Stretch(name, root, B.DimColor);
            dim.raycastTarget = true;
            var box = B.Box("Window", dim.transform, Vector2.zero, size, B.PanelColor);
            var outline = box.gameObject.AddComponent<Outline>();
            outline.effectColor = CampSceneBuilder.BarEdge;
            outline.effectDistance = new Vector2(3f, -3f);

            var area = B.Box("TitleArea", box.transform, new Vector2(0f, size.y * 0.5f - 65f), new Vector2(size.x - 60f, 70f), Color.clear);
            var text = B.Text("Title", area.rectTransform, 42, B.LightText, TextAlignmentOptions.Center);
            text.fontStyle = FontStyles.Bold;
            SceneText.Set(text, title);
            return (dim.gameObject, box.rectTransform);
        }

        /// <summary>옵션 한 줄. 이름은 왼쪽에 쓰고, 조작하는 것은 돌려준 영역에 놓는다.</summary>
        private static RectTransform Row(RectTransform box, float y, string label)
        {
            var row = B.Box("Row_" + label, box, new Vector2(0f, y), new Vector2(820f, 80f), Color.clear).rectTransform;
            var area = B.Box("LabelArea", row, new Vector2(-225f, 0f), new Vector2(330f, 60f), Color.clear);
            SceneText.Set(B.Text("Label", area.rectTransform, 32, B.LightText, TextAlignmentOptions.Left), label);
            return row;
        }

        private static TextMeshProUGUI Value(string name, RectTransform row, Vector2 position, float width)
            => B.Text(name, B.Box(name + "Area", row, position, new Vector2(width, 60f), Color.clear).rectTransform,
                30, B.LightText, TextAlignmentOptions.Center);

        private static Button PanelButton(string name, RectTransform parent, Vector2 position, Vector2 size, Color color, string label)
        {
            var (button, text) = B.Button(name, parent, position, size, color, label, B.LightText, 32);
            text.fontStyle = FontStyles.Bold;
            Tint(button, DarkTint, new Color(1.6f, 1.35f, 1.1f), PressedTint);
            return button;
        }

        private static Slider VolumeSlider(RectTransform row, Vector2 position, Vector2 size)
        {
            var area = B.Box("Slider", row, position, size, Color.clear); // 가는 막대보다 넓게 눌리는 영역
            area.raycastTarget = true;
            var rail = B.Box("Rail", area.transform, Vector2.zero, new Vector2(size.x, 12f), SlotColor).rectTransform;
            var fill = B.Stretch("Fill", rail, Orange);
            var handleArea = B.StretchRect("HandleArea", area.transform);
            var handle = B.Box("Handle", handleArea, Vector2.zero, new Vector2(22f, 0f), B.LightText);
            handle.raycastTarget = true;

            var slider = area.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.value = 1f;
            Tint(slider, DarkTint, new Color(1f, 0.72f, 0.40f), PressedTint);
            return slider;
        }

        private static Toggle CheckBox(RectTransform row, Vector2 position)
        {
            var box = B.Box("Toggle", row, position, new Vector2(44f, 44f), B.ButtonColor);
            box.raycastTarget = true;
            B.Box("Slot", box.transform, Vector2.zero, new Vector2(34f, 34f), SlotColor);
            var toggle = box.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            toggle.graphic = B.Box("Check", box.transform, Vector2.zero, new Vector2(24f, 24f), Orange);
            Tint(toggle, Color.white, new Color(2.2f, 1.9f, 1.5f), PressedTint);
            return toggle;
        }

        /// <summary>평소보다 가리키거나 선택했을 때 따뜻한 색으로 밝아진다.</summary>
        private static void Tint(Selectable target, Color normal, Color highlighted, Color pressed)
        {
            var colors = target.colors;
            colors.normalColor = colors.disabledColor = normal; // 창이 떠서 메뉴가 꺼져도 흐려지지 않게 한다.
            colors.highlightedColor = colors.selectedColor = highlighted;
            colors.pressedColor = pressed;
            target.colors = colors;
            target.gameObject.AddComponent<SelectOnHover>();
        }
    }
}
