using System;
using System.IO;
using NotMyCompanion.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using B = NotMyCompanion.EditorTools.M1SceneBuilder;

namespace NotMyCompanion.EditorTools
{
    /// <summary>게임 도중 Esc로 여는 창의 프리팹을 에디터 API로 생성한다. 버튼과 옵션 창은 시작화면과 같은 것을 쓴다.</summary>
    public static class PauseMenuBuilder
    {
        public const string PrefabPath = "Assets/Resources/" + PauseMenu.PrefabName + ".prefab";

        private const int SortingOrder = 100; // 씬 전환용 캔버스(10)를 포함한 모든 화면보다 위
        private const string ArtFolder = "Assets/UI";
        private const string GearPath = ArtFolder + "/CheatGear.png";
        private static readonly Color CheatPanelColor = new Color(0.10f, 0.08f, 0.07f, 0.6f); // 뒤의 게임이 비쳐 보이는 반투명

        [MenuItem("Tools/Not my Companion/8. Build Pause Menu")]
        public static string Build()
        {
            // 열려 있는 씬을 건드리지 않게 임시 씬에서 만든다.
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var canvas = CampSceneBuilder.NewCanvas(PauseMenu.PrefabName);
                SceneManager.MoveGameObjectToScene(canvas.gameObject, scene);
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = SortingOrder;

                var dim = B.Stretch("Dim", canvas.transform, B.DimColor);
                dim.raycastTarget = true; // 뒤의 화면이 눌리지 않게 막는다.

                var menu = B.AnchorPoint("Menu", dim.transform, new Vector2(0.5f, 0.5f));
                var resume = TitleSceneBuilder.WoodButton("ResumeButton", menu, new Vector2(0f, 138f), "pause.resume");
                var options = TitleSceneBuilder.WoodButton("OptionsButton", menu, Vector2.zero, "title.options");
                var quit = TitleSceneBuilder.WoodButton("QuitButton", menu, new Vector2(0f, -138f), "title.quit");

                // 옵션 창이나 종료 확인 창이 뜨면 가려지도록 그보다 먼저 만든다.
                var cheat = GearButton(B.AnchorPoint("CheatAnchor", dim.transform, new Vector2(1f, 0f)), new Vector2(-64f, 64f));

                var optionsUi = TitleSceneBuilder.OptionsUi(dim.rectTransform);
                var quitUi = TitleSceneBuilder.QuitUi(dim.rectTransform);

                // 자동 이동은 뒤에 가려진 화면의 버튼까지 고르므로, 방향키가 갈 곳을 직접 정한다.
                Navigate(resume, null, options);
                Navigate(options, resume, quit);
                Navigate(quit, options, cheat);
                Navigate(cheat, quit, null);
                Navigate(optionsUi.volume, null, optionsUi.fullscreen);
                Navigate(optionsUi.fullscreen, optionsUi.volume, optionsUi.previous);
                Navigate(optionsUi.previous, optionsUi.fullscreen, optionsUi.previousLanguage, right: optionsUi.next);
                Navigate(optionsUi.next, optionsUi.fullscreen, optionsUi.nextLanguage, left: optionsUi.previous);
                Navigate(optionsUi.previousLanguage, optionsUi.previous, optionsUi.close, right: optionsUi.nextLanguage);
                Navigate(optionsUi.nextLanguage, optionsUi.next, optionsUi.close, left: optionsUi.previousLanguage);
                Navigate(optionsUi.close, optionsUi.previousLanguage, null);
                Navigate(quitUi.confirm, null, null, right: quitUi.cancel);
                Navigate(quitUi.cancel, null, null, left: quitUi.confirm);

                var view = canvas.gameObject.AddComponent<PauseMenu>();
                var cheatPanel = CheatUi(canvas.transform, view);
                B.SetRefs(view, ("dim", dim.gameObject), ("menu", menu.gameObject),
                    ("resumeButton", resume), ("optionsButton", options), ("quitButton", quit),
                    ("optionsPanel", optionsUi.panel), ("optionsFirst", optionsUi.volume), ("optionsCloseButton", optionsUi.close),
                    ("quitPanel", quitUi.panel), ("quitConfirmButton", quitUi.confirm), ("quitCancelButton", quitUi.cancel),
                    ("cheatButton", cheat), ("cheatPanel", cheatPanel));

                dim.gameObject.SetActive(false);

                PrefabUtility.SaveAsPrefabAsset(canvas.gameObject, PrefabPath, out var saved);
                if (!saved) throw new InvalidOperationException($"Failed to save prefab {PrefabPath}");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }

            return $"Built {PrefabPath}.";
        }

        /// <summary>
        /// 반투명한 치트 창. Esc 창을 닫아도 남도록 dim 밖에 둔다. 처음에는 왼쪽 아래, 전투 조작 버튼을 가리지 않는 높이에 뜬다.
        /// 게임 중에 키보드로 눌리지 않도록 버튼은 마우스로만 쓴다.
        /// </summary>
        private static CheatPanel CheatUi(Transform canvas, PauseMenu pauseMenu)
        {
            const float width = 136f, height = 34f, gap = 5f, margin = 10f, titleHeight = 38f;
            const int rows = 8;
            var size = new Vector2(margin * 2f + width * 2f + gap, margin + titleHeight + rows * (height + gap));
            var box = B.Box("CheatPanel", canvas, Vector2.zero, size, CheatPanelColor);
            var rect = box.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero; // CheatPanel이 왼쪽 아래에서 잰 위치로 옮긴다.
            rect.anchoredPosition = new Vector2(24f, BattleUiBuilder.PanelHeight + 24f);
            box.raycastTarget = true; // 버튼 사이를 눌러도 뒤의 화면이 눌리지 않게 막는다.

            var titleY = (size.y - titleHeight) * 0.5f - 3f;
            var titleArea = B.Box("TitleArea", box.transform, new Vector2(-16f, titleY), new Vector2(size.x - margin * 2f - 32f, 32f), Color.clear);
            var title = B.Text("Title", titleArea.rectTransform, 22, B.LightText, TextAlignmentOptions.Left);
            title.fontStyle = FontStyles.Bold;
            SceneText.Set(title, "cheat.title");
            var close = CheatButton("CloseButton", box.rectTransform, new Vector2((size.x - 30f) * 0.5f - margin, titleY), new Vector2(30f, 28f), "X");

            var gold = Cell("GoldButton", 0, 0, "cheat.gold");
            var item = Cell("ItemButton", 1, 0, "cheat.item");
            var expedition = Cell("ExpeditionButton", 0, 1, "cheat.expedition");
            var applicants = Cell("ApplicantsButton", 1, 1, "cheat.applicants");
            var doppelganger = Cell("DoppelgangerButton", 0, 2, "cheat.doppelganger");
            var jumbledFace = Cell("JumbledFaceButton", 1, 2, "cheat.jumbled_face");
            var boss = Cell("BossButton", 0, 3, "cheat.boss");
            var halveBoss = Cell("HalveBossButton", 1, 3, "cheat.halve_boss");
            var win = Cell("WinButton", 0, 4, "cheat.win");
            var wipe = Cell("WipeButton", 1, 4, "cheat.wipe");
            // 글자는 고르는 단계에 따라 CheatPanel이 바꾼다.
            var killAlly = Cell("KillAllyButton", 0, 5, "");
            var killEnemy = Cell("KillEnemyButton", 1, 5, "");
            var awaken = Cell("AwakenButton", 0, 6, "");
            var collapse = Cell("CollapseButton", 1, 6, "");
            var stress = CheatButton("StressButton", box.rectTransform, new Vector2(0f, RowY(7)), new Vector2(width * 2f + gap, height), "");

            var panel = box.gameObject.AddComponent<CheatPanel>();
            B.SetRefs(panel, ("pauseMenu", pauseMenu), ("closeButton", close), ("goldButton", gold), ("itemButton", item),
                ("expeditionButton", expedition), ("applicantsButton", applicants),
                ("doppelgangerButton", doppelganger), ("jumbledFaceButton", jumbledFace), ("bossButton", boss), ("halveBossButton", halveBoss), ("winButton", win), ("wipeButton", wipe),
                ("stressButton", stress), ("stressLabel", stress.GetComponentInChildren<TMP_Text>()),
                ("awakenButton", awaken), ("awakenLabel", awaken.GetComponentInChildren<TMP_Text>()),
                ("collapseButton", collapse), ("collapseLabel", collapse.GetComponentInChildren<TMP_Text>()),
                ("killAllyButton", killAlly), ("killAllyLabel", killAlly.GetComponentInChildren<TMP_Text>()),
                ("killEnemyButton", killEnemy), ("killEnemyLabel", killEnemy.GetComponentInChildren<TMP_Text>()));
            box.gameObject.SetActive(false);
            return panel;

            float RowY(int row) => size.y * 0.5f - titleHeight - height * 0.5f - row * (height + gap);
            Button Cell(string name, int column, int row, string label)
                => CheatButton(name, box.rectTransform, new Vector2((column - 0.5f) * (width + gap), RowY(row)), new Vector2(width, height), label);
        }

        private static Button CheatButton(string name, RectTransform parent, Vector2 position, Vector2 size, string label)
        {
            var (button, text) = B.Button(name, parent, position, size, B.ButtonColor, label, B.LightText, 17);
            text.textWrappingMode = TextWrappingModes.NoWrap; // 긴 글은 줄을 바꾸지 않고 조금 작아진다.
            text.enableAutoSizing = true;
            text.fontSizeMax = 17f;
            text.fontSizeMin = 12f;
            text.margin = new Vector4(5f, 0f, 5f, 0f);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;
            colors.highlightedColor = new Color(1.6f, 1.35f, 1.1f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.4f);
            button.colors = colors;
            return button;
        }

        private static Button GearButton(RectTransform parent, Vector2 position)
        {
            var image = B.Box("CheatButton", parent, position, new Vector2(72f, 72f), Color.white);
            image.sprite = GearSprite();
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color(0.62f, 0.56f, 0.48f);
            colors.highlightedColor = colors.selectedColor = new Color(1f, 0.80f, 0.52f);
            colors.pressedColor = new Color(0.45f, 0.40f, 0.34f);
            button.colors = colors;
            button.gameObject.AddComponent<SelectOnHover>();
            return button;
        }

        /// <summary>흰색 톱니바퀴 그림. 파일이 없을 때만 그려서 만들므로 다른 그림으로 바꿔 넣어도 된다.</summary>
        private static Sprite GearSprite()
        {
            if (!File.Exists(GearPath))
            {
                B.EnsureAssetFolder(ArtFolder);
                const int size = 256;
                const int teeth = 8;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var point = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f);
                    var radius = point.magnitude;
                    // 톱니 하나의 가운데 방향을 기준으로 잰 옆 거리. 톱니는 바깥으로 갈수록 조금 좁아진다.
                    var step = 2f * Mathf.PI / teeth;
                    var angle = Mathf.Repeat(Mathf.Atan2(point.y, point.x) + step * 0.5f, step) - step * 0.5f;
                    var side = Mathf.Abs(Mathf.Sin(angle)) * radius;
                    var along = Mathf.Cos(angle) * radius;
                    var tooth = Mathf.Min(120f - along, 24f - (along - 84f) * 0.2f - side);
                    var solid = Mathf.Min(Mathf.Max(88f - radius, tooth), radius - 38f); // 가운데는 구멍
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(solid + 0.5f)));
                }

                File.WriteAllBytes(GearPath, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            }

            return BuildingOutlineBaker.ImportSprite(GearPath, false);
        }

        private static void Navigate(Selectable target, Selectable up, Selectable down, Selectable left = null, Selectable right = null)
            => target.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right,
            };
    }
}
