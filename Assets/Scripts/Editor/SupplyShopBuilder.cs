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
        // 창 안의 자리는 모두 줄이기 전의 크기로 적는다. 4:3 화면에서도 창이 다 들어가는 배율이다.
        private const float WindowScale = 0.82f;
        private static readonly Vector2 WindowSize = new Vector2(1860f, 1080f);

        // 진열대와 인벤토리가 놓이는 창 오른쪽 (가운데 기준)
        private const float RightX = 470f;
        private const float RightWidth = 800f;
        private const float GoodsSpacing = 190f;
        private const float BarHeight = 136f;
        private static readonly Vector2 GoodsSize = new Vector2(164f, 200f);

        private static readonly Color BarColor = new Color(0.08f, 0.06f, 0.06f);
        private static readonly Color SlotColor = new Color(0.13f, 0.10f, 0.09f);
        private static readonly Color SlotBackColor = new Color(0.03f, 0.024f, 0.03f);
        private static readonly Color ShelfColor = new Color(0.26f, 0.17f, 0.11f);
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
            var shop = ReplaceShop(root);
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

        /// <summary>지금 던전 씬의 보급품 상점만 새로 만든다.</summary>
        [MenuItem("Tools/Not my Companion/14. Rebuild Supply Shop In Dungeon Scene")]
        public static string RebuildShop()
        {
            var scene = EditorSceneManager.OpenScene(DungeonSceneBuilder.ScenePath, OpenSceneMode.Single);
            var view = Object.FindAnyObjectByType<DungeonView>(FindObjectsInactive.Include)
                       ?? throw new InvalidOperationException("던전 씬에 DungeonView가 없습니다.");
            B.SetRefs(view, ("supplyShop", ReplaceShop((RectTransform)view.transform)));
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("던전 씬을 저장하지 못했습니다.");
            return "Rebuilt the supply shop.";
        }

        private static SupplyShopView ReplaceShop(RectTransform root)
        {
            var old = root.Find("SupplyShop");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var shop = Build(root);
            shop.transform.SetSiblingIndex(root.Find("ExpeditionResult").GetSiblingIndex());
            return shop;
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

            var (map, inventory, enemy) = DungeonMapUiBuilder.Build(panel, battle);
            map.transform.SetSiblingIndex(mapIndex);
            battle.Find("TopLeftAnchor").SetSiblingIndex(leaveIndex);
            B.SetRefs(view, ("supplyShop", shop), ("mapView", map));
            B.SetRefs(battle.GetComponent<BattleView>(), ("inventory", inventory), ("enemyPanel", enemy));
        }

        /// <summary>
        /// 스테이지 선택 화면을 어둡게 덮고 그 위에 띄우는 상점 창. 왼쪽은 상인, 오른쪽은 위에서부터 진열대, 설명, 인벤토리, 파티이고 맨 아래에 골드와 입장 버튼이 있다.
        /// 꺼진 채로 돌려준다.
        /// </summary>
        public static SupplyShopView Build(RectTransform root)
        {
            var panel = B.Stretch("SupplyShop", root, B.DimColor);
            panel.raycastTarget = true; // 뒤의 스테이지와 파티 칸이 눌리지 않게 한다.
            var window = B.Box("Window", panel.rectTransform, Vector2.zero, WindowSize, B.PanelColor);
            window.rectTransform.localScale = new Vector3(WindowScale, WindowScale, 1f);
            var screen = Framed(window);

            // 아래쪽 바 위에 서 있게 창 아래를 기준으로 놓는다.
            var merchant = CampFacilityBuilder.Picture("Merchant", screen, CampFacilityBuilder.DungeonMerchantArt,
                new Vector2(-470, BarHeight), new Vector2(840, 780)).rectTransform;
            merchant.anchorMin = merchant.anchorMax = new Vector2(0.5f, 0f);

            var titleFrame = Framed(B.Box("TitleIcon", screen, new Vector2(-850, 462), new Vector2(100, 100), SlotColor));
            var titleIcon = Icon(titleFrame, Vector2.zero, 1.3f);
            var title = BattleUiBuilder.Label("Title", screen, new Vector2(-480, 462), new Vector2(600, 72), 52, PriceColor);
            title.alignment = TextAlignmentOptions.Left;
            title.fontStyle = FontStyles.Bold;
            SceneText.Set(title, "shop.title");

            // 진열대
            var count = SupplyCatalog.All.Count;
            var goods = new Object[count];
            var contents = new Object[count];
            var icons = new Object[count];
            var names = new Object[count];
            var stocks = new Object[count];
            var prices = new Object[count];
            var priceIcons = new Object[count];
            B.Box("Shelf", screen, new Vector2(RightX, 262), new Vector2(RightWidth, 14), ShelfColor);
            for (var i = 0; i < count; i++)
            {
                var x = RightX + (i - (count - 1) * 0.5f) * GoodsSpacing;
                var card = B.Box($"Goods{SupplyCatalog.All[i]}", screen, new Vector2(x, 372), GoodsSize, Color.white);
                card.raycastTarget = true;
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = card;
                // 살 수 없는 것은 칸이 아니라 내용을 흐리게 한다.
                var colors = button.colors;
                colors.disabledColor = Color.white;
                button.colors = colors;

                var content = B.StretchRect("Content", card.rectTransform);
                contents[i] = content.gameObject.AddComponent<CanvasGroup>();
                icons[i] = Icon(content, new Vector2(0, 4), 1.7f);
                var stock = BattleUiBuilder.Label("Stock", content, new Vector2(-44, 76), new Vector2(50, 36), 28, B.LightText);
                stock.alignment = TextAlignmentOptions.Left;
                stock.fontStyle = FontStyles.Bold;
                stocks[i] = stock;
                names[i] = BattleUiBuilder.Label("Name", content, new Vector2(0, -78), new Vector2(GoodsSize.x - 12f, 32), 24, B.LightText);

                priceIcons[i] = Icon(screen, new Vector2(x - 28, 228), 0.5f);
                var price = BattleUiBuilder.Label("Price", screen, new Vector2(x + 34, 228), new Vector2(80, 36), 28, PriceColor);
                price.alignment = TextAlignmentOptions.Left;
                prices[i] = price;
                goods[i] = button;
            }

            var detail = BattleUiBuilder.Label("Detail", screen, new Vector2(RightX, 156), new Vector2(RightWidth, 76), 26, DetailColor);

            // 인벤토리: 탐험 화면의 탭과 같은 칸을 쓴다.
            Framed(B.Box("InventoryFrame", screen, new Vector2(RightX, -44), new Vector2(RightWidth, 312), SlotBackColor));
            var page = B.NewRect("Inventory", screen);
            page.anchoredPosition = new Vector2(RightX, -44);
            var inventory = DungeonMapUiBuilder.BuildInventory(page);
            page.gameObject.SetActive(true);
            var notice = BattleUiBuilder.Label("Notice", screen, new Vector2(RightX, -222), new Vector2(RightWidth, 32), 22, DetailColor);
            SceneText.Set(notice, "shop.notice");

            // 파티
            var faces = new Object[GameRules.PartySize];
            for (var i = 0; i < faces.Length; i++)
            {
                var x = RightX + (i - (faces.Length - 1) * 0.5f) * 124f;
                var frame = Framed(B.Box($"Face{i + 1}", screen, new Vector2(x, -304), new Vector2(112, 112), SlotColor));
                var area = B.NewRect("Area", frame);
                area.sizeDelta = new Vector2(104, 104);
                faces[i] = area;
            }

            // 아래
            var bar = B.Stretch("Bar", screen, BarColor).rectTransform;
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.sizeDelta = new Vector2(0f, BarHeight);
            var edge = B.Stretch("Edge", bar, CampSceneBuilder.BarEdge).rectTransform;
            edge.anchorMin = new Vector2(0f, 1f);
            edge.sizeDelta = new Vector2(0f, 4f);
            var goldIcon = Icon(bar, new Vector2(-850, 0), 1f);
            var gold = BattleUiBuilder.Label("Gold", bar, new Vector2(-690, 0), new Vector2(240, 60), 44, PriceColor);
            gold.alignment = TextAlignmentOptions.Left;
            gold.fontStyle = FontStyles.Bold;
            var enter = B.Button("EnterButton", bar, Vector2.zero, new Vector2(380, 92), B.RejectColor, "shop.enter", B.LightText, 40);
            enter.label.fontStyle = FontStyles.Bold;
            var total = BattleUiBuilder.Label("Total", bar, new Vector2(400, 0), new Vector2(330, 48), 30, PriceColor);
            var cancel = B.Button("CancelButton", bar, new Vector2(760, 0), new Vector2(260, 76), B.ButtonColor, "common.cancel", B.LightText, 32);

            var view = panel.gameObject.AddComponent<SupplyShopView>();
            B.SetRefs(view, ("titleIcon", titleIcon), ("goldIcon", goldIcon), ("detailText", detail), ("inventory", inventory),
                ("goldText", gold), ("totalText", total), ("enterButton", enter.button), ("cancelButton", cancel.button));
            B.SetRefArray(view, "goodsButtons", goods);
            B.SetRefArray(view, "goodsContents", contents);
            B.SetRefArray(view, "goodsIcons", icons);
            B.SetRefArray(view, "nameTexts", names);
            B.SetRefArray(view, "stockTexts", stocks);
            B.SetRefArray(view, "priceTexts", prices);
            B.SetRefArray(view, "priceIcons", priceIcons);
            B.SetRefArray(view, "faceAreas", faces);
            panel.gameObject.SetActive(false);
            return view;
        }

        /// <summary>테두리를 두르고 그 안을 돌려준다.</summary>
        private static RectTransform Framed(Image image)
        {
            var outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = CampSceneBuilder.BarEdge;
            outline.effectDistance = new Vector2(3f, -3f);
            return image.rectTransform;
        }

        /// <summary>실행할 때 SupplyArt로 그릴 자리.</summary>
        private static RectTransform Icon(RectTransform parent, Vector2 position, float scale)
        {
            var icon = B.NewRect("Icon", parent);
            icon.anchoredPosition = position;
            icon.localScale = Vector3.one * scale;
            return icon;
        }
    }
}
