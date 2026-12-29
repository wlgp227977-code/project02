using System;
using NotMyCompanion.Core;
using NotMyCompanion.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using B = NotMyCompanion.EditorTools.M1SceneBuilder;
using Object = UnityEngine.Object;

namespace NotMyCompanion.EditorTools
{
    /// <summary>던전에 들어가기 직전에 뜨는 보급품 상점 창을 만든다. 위쪽의 횃불은 월드에 있고 실행할 때 BattleStage가 만든다.</summary>
    internal static class SupplyShopBuilder
    {
        private const float RowHeight = 108f;
        private const float RowSpacing = 116f;

        private static readonly Color RowColor = new Color(0.13f, 0.10f, 0.09f);
        private static readonly Color DetailColor = new Color(0.75f, 0.69f, 0.60f);
        private static readonly Color PriceColor = new Color(0.98f, 0.84f, 0.56f);

        /// <summary>씬을 새로 만들지 않고, 지금 던전 씬에 상점과 인벤토리 탭을 넣고 횃불 자리를 비운다. 다시 실행하면 상점과 지도 패널만 새로 만든다.</summary>
        [MenuItem("Tools/Not my Companion/12. Add Supplies To Dungeon Scene")]
        public static string AddToScene()
        {
            var scene = EditorSceneManager.OpenScene(DungeonSceneBuilder.ScenePath, OpenSceneMode.Single);
            var view = Object.FindAnyObjectByType<DungeonView>(FindObjectsInactive.Include)
                       ?? throw new InvalidOperationException("던전 씬에 DungeonView가 없습니다.");
            var root = (RectTransform)view.transform;
            var old = root.Find("SupplyShop");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var shop = Build(root);
            shop.transform.SetSiblingIndex(root.Find("ExpeditionResult").GetSiblingIndex());
            RebuildMapPanel(root, view, shop);

            var top = root.Find("Battle/TopAnchor");
            Move("Round", BattleUiBuilder.RoundPosition);
            Move("TurnOrder", BattleUiBuilder.TurnOrderPosition);
            Move("Message", BattleUiBuilder.MessagePosition);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("던전 씬을 저장하지 못했습니다.");
            return "Added the supply shop and the inventory tab to the dungeon scene.";

            void Move(string name, Vector2 position) => ((RectTransform)top.Find(name)).anchoredPosition = position;
        }

        /// <summary>지도 패널과 나가기 버튼을 같은 자리에 새로 만든다.</summary>
        private static void RebuildMapPanel(RectTransform root, DungeonView view, SupplyShopView shop)
        {
            var battle = (RectTransform)root.Find("Battle");
            var panel = (RectTransform)battle.Find("CommandPanel");
            var oldMap = panel.Find("Map");
            var oldLeave = battle.Find("TopLeftAnchor");
            var mapIndex = oldMap.GetSiblingIndex();
            var leaveIndex = oldLeave.GetSiblingIndex();
            Object.DestroyImmediate(oldMap.gameObject);
            Object.DestroyImmediate(oldLeave.gameObject);

            var (map, inventory) = DungeonMapUiBuilder.Build(panel, battle);
            map.transform.SetSiblingIndex(mapIndex);
            battle.Find("TopLeftAnchor").SetSiblingIndex(leaveIndex);
            B.SetRefs(view, ("supplyShop", shop), ("mapView", map));
            B.SetRefs(battle.GetComponent<BattleView>(), ("inventory", inventory));
        }

        /// <summary>꺼진 채로 돌려준다.</summary>
        public static SupplyShopView Build(RectTransform root)
        {
            var panel = B.Stretch("SupplyShop", root, B.DimColor);
            panel.raycastTarget = true; // 뒤의 스테이지와 파티 칸이 눌리지 않게 한다.
            var box = B.Box("Box", panel.rectTransform, Vector2.zero, new Vector2(1100, 800), B.PanelColor).rectTransform;
            var outline = box.gameObject.AddComponent<Outline>();
            outline.effectColor = CampSceneBuilder.BarEdge;
            outline.effectDistance = new Vector2(3f, -3f);

            var title = BattleUiBuilder.Label("Title", box, new Vector2(-230, 345), new Vector2(560, 60), 44, B.LightText);
            title.alignment = TextAlignmentOptions.Left;
            title.fontStyle = FontStyles.Bold;
            SceneText.Set(title, "shop.title");
            var gold = BattleUiBuilder.Label("Gold", box, new Vector2(330, 345), new Vector2(360, 48), 32, PriceColor);
            gold.alignment = TextAlignmentOptions.Right;

            var count = SupplyCatalog.All.Count;
            var names = new Object[count];
            var descriptions = new Object[count];
            var prices = new Object[count];
            var amounts = new Object[count];
            var minus = new Object[count];
            var plus = new Object[count];
            for (var i = 0; i < count; i++)
            {
                var row = B.Box($"Row{SupplyCatalog.All[i]}", box, new Vector2(0, 238 - RowSpacing * i), new Vector2(1020, RowHeight), RowColor).rectTransform;
                var name = BattleUiBuilder.Label("Name", row, new Vector2(-350, 24), new Vector2(280, 44), 32, B.LightText);
                name.alignment = TextAlignmentOptions.Left;
                name.fontStyle = FontStyles.Bold;
                var description = BattleUiBuilder.Label("Description", row, new Vector2(-190, -22), new Vector2(600, 40), 24, DetailColor);
                description.alignment = TextAlignmentOptions.Left;
                prices[i] = BattleUiBuilder.Label("Price", row, new Vector2(200, 0), new Vector2(170, 40), 28, PriceColor);
                minus[i] = B.Button("Minus", row, new Vector2(330, 0), new Vector2(64, 64), B.ButtonColor, "-", B.LightText, 40).button;
                var amount = BattleUiBuilder.Label("Amount", row, new Vector2(395, 0), new Vector2(60, 48), 36, B.LightText);
                amount.fontStyle = FontStyles.Bold;
                plus[i] = B.Button("Plus", row, new Vector2(460, 0), new Vector2(64, 64), B.ButtonColor, "+", B.LightText, 40).button;
                names[i] = name;
                descriptions[i] = description;
                amounts[i] = amount;
            }

            var notice = BattleUiBuilder.Label("Notice", box, new Vector2(-170, -232), new Vector2(680, 40), 24, DetailColor);
            notice.alignment = TextAlignmentOptions.Left;
            SceneText.Set(notice, "shop.notice");
            var total = BattleUiBuilder.Label("Total", box, new Vector2(345, -232), new Vector2(330, 48), 32, PriceColor);
            total.alignment = TextAlignmentOptions.Right;
            var cancel = B.Button("CancelButton", box, new Vector2(-170, -325), new Vector2(300, 84), B.ButtonColor, "common.cancel", B.LightText, 34);
            var enter = B.Button("EnterButton", box, new Vector2(170, -325), new Vector2(300, 84), B.RejectColor, "shop.enter", B.LightText, 34);
            enter.label.fontStyle = FontStyles.Bold;

            var view = panel.gameObject.AddComponent<SupplyShopView>();
            B.SetRefs(view, ("goldText", gold), ("totalText", total), ("enterButton", enter.button), ("cancelButton", cancel.button));
            B.SetRefArray(view, "nameTexts", names);
            B.SetRefArray(view, "descriptionTexts", descriptions);
            B.SetRefArray(view, "priceTexts", prices);
            B.SetRefArray(view, "amountTexts", amounts);
            B.SetRefArray(view, "minusButtons", minus);
            B.SetRefArray(view, "plusButtons", plus);
            panel.gameObject.SetActive(false);
            return view;
        }
    }
}
