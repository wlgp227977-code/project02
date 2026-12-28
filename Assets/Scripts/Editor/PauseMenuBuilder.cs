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
            var size = new Vector2(340f, 770f);
            var box = B.Box("CheatPanel", canvas, Vector2.zero, size, CheatPanelColor);
            var rect = box.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero; // CheatPanel이 왼쪽 아래에서 잰 위치로 옮긴다.
            rect.anchoredPosition = new Vector2(24f, BattleUiBuilder.PanelHeight + 24f);
            box.raycastTarget = true; // 버튼 사이를 눌러도 뒤의 화면이 눌리지 않게 막는다.

            var titleArea = B.Box("TitleArea", box.transform, new Vector2(-25f, 355f), new Vector2(250f, 50f), Color.clear);
            var title = B.Text("Title", titleArea.rectTransform, 30, B.LightText, TextAlignmentOptions.Left);
            title.fontStyle = FontStyles.Bold;
            SceneText.Set(title, "cheat.title");

            var close = CheatButton("CloseButton", box.rectTransform, new Vector2(140f, 355f), new Vector2(44f, 44f), "X");
            var buttonSize = new Vector2(300f, 49f);
            var gold = CheatButton("GoldButton", box.rectTransform, new Vector2(0f, 287f), buttonSize, "cheat.gold");
            var expedition = CheatButton("ExpeditionButton", box.rectTransform, new Vector2(0f, 231f), buttonSize, "cheat.expedition");
            var applicants = CheatButton("ApplicantsButton", box.rectTransform, new Vector2(0f, 175f), buttonSize, "cheat.applicants");
            var doppelganger = CheatButton("DoppelgangerButton", box.rectTransform, new Vector2(0f, 119f), buttonSize, "cheat.doppelganger");
            var jumbledFace = CheatButton("JumbledFaceButton", box.rectTransform, new Vector2(0f, 63f), buttonSize, "cheat.jumbled_face");
            var boss = CheatButton("BossButton", box.rectTransform, new Vector2(0f, 7f), buttonSize, "cheat.boss");
            var halveBoss = CheatButton("HalveBossButton", box.rectTransform, new Vector2(0f, -49f), buttonSize, "cheat.halve_boss");
            var win = CheatButton("WinButton", box.rectTransform, new Vector2(0f, -105f), buttonSize, "cheat.win");
            // 글자는 고르는 단계에 따라 CheatPanel이 바꾼다.
            var stress = CheatButton("StressButton", box.rectTransform, new Vector2(0f, -161f), buttonSize, "");
            var halfSize = new Vector2(146f, buttonSize.y);
            var awaken = CheatButton("AwakenButton", box.rectTransform, new Vector2(-77f, -217f), halfSize, "");
            var collapse = CheatButton("CollapseButton", box.rectTransform, new Vector2(77f, -217f), halfSize, "");
            var killAlly = CheatButton("KillAllyButton", box.rectTransform, new Vector2(0f, -273f), buttonSize, "");
            var killEnemy = CheatButton("KillEnemyButton", box.rectTransform, new Vector2(0f, -329f), buttonSize, "");

            var panel = box.gameObject.AddComponent<CheatPanel>();
            B.SetRefs(panel, ("pauseMenu", pauseMenu), ("closeButton", close), ("goldButton", gold),
                ("expeditionButton", expedition), ("applicantsButton", applicants),
                ("doppelgangerButton", doppelganger), ("jumbledFaceButton", jumbledFace), ("bossButton", boss), ("halveBossButton", halveBoss), ("winButton", win),
                ("stressButton", stress), ("stressLabel", stress.GetComponentInChildren<TMP_Text>()),
                ("awakenButton", awaken), ("awakenLabel", awaken.GetComponentInChildren<TMP_Text>()),
                ("collapseButton", collapse), ("collapseLabel", collapse.GetComponentInChildren<TMP_Text>()),
                ("killAllyButton", killAlly), ("killAllyLabel", killAlly.GetComponentInChildren<TMP_Text>()),
                ("killEnemyButton", killEnemy), ("killEnemyLabel", killEnemy.GetComponentInChildren<TMP_Text>()));
            box.gameObject.SetActive(false);
            return panel;
        }

        private static Button CheatButton(string name, RectTransform parent, Vector2 position, Vector2 size, string label)
        {
            var (button, _) = B.Button(name, parent, position, size, B.ButtonColor, label, B.LightText, 26);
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
