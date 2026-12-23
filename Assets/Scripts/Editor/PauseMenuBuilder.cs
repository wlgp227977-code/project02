using System;
using NotMyCompanion.UI;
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

                var optionsUi = TitleSceneBuilder.OptionsUi(dim.rectTransform);
                var quitUi = TitleSceneBuilder.QuitUi(dim.rectTransform);

                // 자동 이동은 뒤에 가려진 화면의 버튼까지 고르므로, 방향키가 갈 곳을 직접 정한다.
                Navigate(resume, null, options);
                Navigate(options, resume, quit);
                Navigate(quit, options, null);
                Navigate(optionsUi.volume, null, optionsUi.fullscreen);
                Navigate(optionsUi.fullscreen, optionsUi.volume, optionsUi.previous);
                Navigate(optionsUi.previous, optionsUi.fullscreen, optionsUi.close, right: optionsUi.next);
                Navigate(optionsUi.next, optionsUi.fullscreen, optionsUi.close, left: optionsUi.previous);
                Navigate(optionsUi.close, optionsUi.previous, null);
                Navigate(quitUi.confirm, null, null, right: quitUi.cancel);
                Navigate(quitUi.cancel, null, null, left: quitUi.confirm);

                var view = canvas.gameObject.AddComponent<PauseMenu>();
                B.SetRefs(view, ("dim", dim.gameObject), ("menu", menu.gameObject),
                    ("resumeButton", resume), ("optionsButton", options), ("quitButton", quit),
                    ("optionsPanel", optionsUi.panel), ("optionsFirst", optionsUi.volume), ("optionsCloseButton", optionsUi.close),
                    ("quitPanel", quitUi.panel), ("quitConfirmButton", quitUi.confirm), ("quitCancelButton", quitUi.cancel));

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

        private static void Navigate(Selectable target, Selectable up, Selectable down, Selectable left = null, Selectable right = null)
            => target.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right,
            };
    }
}
