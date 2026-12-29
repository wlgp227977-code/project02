using System;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using NotMyCompanion.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using B = NotMyCompanion.EditorTools.M1SceneBuilder;
using Object = UnityEngine.Object;

namespace NotMyCompanion.EditorTools
{
    /// <summary>던전 씬의 탐험·전투 화면을 만든다. 위는 지금 있는 방, 왼쪽 아래는 용병 창, 오른쪽 아래는 지도와 인벤토리다. 용병과 적은 실행할 때 BattleView가 세운다.</summary>
    internal static class BattleUiBuilder
    {
        internal const float PanelHeight = 320f;
        private const float SkillRowY = 92f;

        internal static readonly Vector2 RoundPosition = new Vector2(-265f, -64f);
        internal static readonly Vector2 TurnOrderPosition = new Vector2(0f, -126f);
        internal static readonly Vector2 MessagePosition = new Vector2(0f, -184f);

        private static readonly Color BackColor = new Color(0.05f, 0.035f, 0.075f);
        private static readonly Color GroundColor = new Color(0.085f, 0.06f, 0.11f);
        private static readonly Color PanelColor = new Color(0.09f, 0.07f, 0.06f);
        private static readonly Color TooltipColor = new Color(0.05f, 0.04f, 0.035f, 0.35f);
        private static readonly Color SlotColor = new Color(0.05f, 0.04f, 0.035f);
        private static readonly Color EmptySlotColor = new Color(0.17f, 0.14f, 0.12f);
        private static readonly Color FaintText = new Color(0.70f, 0.64f, 0.55f);
        private static readonly Color HealthColor = new Color(0.93f, 0.42f, 0.34f);
        private static readonly Color StressColor = new Color(0.80f, 0.66f, 1f);
        private static readonly Color PanelEdge = new Color(0.35f, 0.24f, 0.15f);
        private static readonly Color FleeColor = new Color(0.45f, 0.13f, 0.11f);
        private static readonly Color MessageColor = new Color(0.98f, 0.84f, 0.56f);

        /// <summary>UI 뒤의 월드: 배경, 바닥, 유닛이 서는 곳. 크기는 실행할 때 BattleStage가 화면에 맞춘다. 꺼진 채로 돌려준다.</summary>
        public static BattleStage BuildStage(Camera camera, RectTransform canvas)
        {
            camera.gameObject.AddComponent<Physics2DRaycaster>(); // 유닛의 Collider2D를 누를 수 있게 한다.

            var root = new GameObject("BattleStage");
            var backdrop = NewSprite("Backdrop", root.transform, BackColor);
            var ground = NewSprite("Ground", root.transform, GroundColor);
            var units = new GameObject("Units").transform;
            units.SetParent(root.transform, false);
            units.localPosition = new Vector3(0f, 0.6f, 0f);

            var stage = root.AddComponent<BattleStage>();
            B.SetRefs(stage, ("view", camera), ("canvas", canvas), ("backdrop", backdrop), ("ground", ground), ("units", units));
            root.SetActive(false);
            return stage;
        }

        private static SpriteRenderer NewSprite(string name, Transform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.color = color;
            return renderer;
        }

        /// <summary>탐험 화면의 UI. 뒤의 월드(stage)가 보이고 눌리도록 바탕은 비워 둔다. 꺼진 채로 돌려준다.</summary>
        public static (BattleView battle, DungeonMapView map) Build(RectTransform root, BattleStage stage)
        {
            var area = B.StretchRect("Battle", root);

            // 위: 라운드, 행동 순서, 알림
            var top = B.AnchorPoint("TopAnchor", area, new Vector2(0.5f, 1f));
            // 가운데 위에는 월드의 횃불(StageLight)이 걸린다.
            var round = Label("Round", top, RoundPosition, new Vector2(400, 44), 32, B.LightText);
            round.fontStyle = FontStyles.Bold;
            var order = B.NewRect("TurnOrder", top);
            order.anchoredPosition = TurnOrderPosition;
            order.sizeDelta = new Vector2(1240, 46);
            var layout = order.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var message = Label("Message", top, MessagePosition, new Vector2(1200, 56), 40, MessageColor);
            message.fontStyle = FontStyles.Bold;

            // 아래: 조작
            var panel = B.Stretch("CommandPanel", area, PanelColor).rectTransform;
            panel.anchorMax = new Vector2(1f, 0f);
            panel.pivot = new Vector2(0.5f, 0f);
            panel.sizeDelta = new Vector2(0f, PanelHeight);
            var edge = B.Stretch("Edge", panel, PanelEdge).rectTransform;
            edge.anchorMin = new Vector2(0f, 1f);
            edge.sizeDelta = new Vector2(0f, 6f);

            var view = area.gameObject.AddComponent<BattleView>();
            BuildCommands(panel, view);
            var (map, inventory) = DungeonMapUiBuilder.Build(panel, area);

            // 결과
            var result = B.Stretch("Result", area, B.DimColor);
            result.raycastTarget = true;
            var box = B.Box("Box", result.rectTransform, new Vector2(0, 40), new Vector2(940, 600), B.PanelColor);
            var resultText = Label("Title", box.rectTransform, new Vector2(0, 230), new Vector2(860, 80), 60, MessageColor);
            resultText.fontStyle = FontStyles.Bold;
            var summary = Label("Summary", box.rectTransform, new Vector2(0, 165), new Vector2(860, 44), 30, B.LightText);
            var members = B.NewRect("Members", box.rectTransform);
            members.anchoredPosition = new Vector2(0, 10);
            var resultButton = B.Button("Continue", box.rectTransform, new Vector2(0, -230), new Vector2(300, 76), B.ButtonColor, "common.continue", B.LightText, 34);
            var resultPanel = result.gameObject.AddComponent<BattleResultPanel>();
            B.SetRefs(resultPanel, ("titleText", resultText), ("summaryText", summary), ("goldText", BuildResultGold(box.rectTransform)),
                ("memberArea", members), ("continueButton", resultButton.button));
            result.gameObject.SetActive(false);

            B.SetRefs(view,
                ("stage", stage), ("turnOrderArea", order), ("roundText", round), ("messageText", message),
                ("resultPanel", resultPanel), ("inventory", inventory));
            area.gameObject.SetActive(false);
            return (view, map);
        }

        /// <summary>결과 창에서 용병과 계속 버튼 사이의 얻은 골드.</summary>
        private static TextMeshProUGUI BuildResultGold(RectTransform box)
        {
            var text = Label("Gold", box, new Vector2(0, -156), new Vector2(860, 48), 34, MessageColor);
            text.fontStyle = FontStyles.Bold;
            return text;
        }

        /// <summary>씬을 새로 만들지 않고, 지금 던전 씬의 왼쪽 아래 창과 결과 창의 골드 글자만 새로 만든다.</summary>
        [MenuItem("Tools/Not my Companion/13. Rebuild Member Panel In Dungeon Scene")]
        public static string RebuildCommands()
        {
            var scene = EditorSceneManager.OpenScene(DungeonSceneBuilder.ScenePath, OpenSceneMode.Single);
            var view = Object.FindAnyObjectByType<BattleView>(FindObjectsInactive.Include)
                       ?? throw new InvalidOperationException("던전 씬에 BattleView가 없습니다.");
            var panel = (RectTransform)view.transform.Find("CommandPanel");
            foreach (var name in new[] { "LeftAnchor", "SkillTooltip" }) Object.DestroyImmediate(panel.Find(name).gameObject);
            BuildCommands(panel, view);
            panel.Find("LeftAnchor").SetSiblingIndex(panel.Find("Map").GetSiblingIndex());

            var result = view.GetComponentInChildren<BattleResultPanel>(true);
            var box = (RectTransform)result.transform.Find("Box");
            var oldGold = box.Find("Gold");
            if (oldGold != null) Object.DestroyImmediate(oldGold.gameObject);
            B.SetRefs(result, ("goldText", BuildResultGold(box)));

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("던전 씬을 저장하지 못했습니다.");
            return "Rebuilt the member panel.";
        }

        /// <summary>
        /// 왼쪽 절반: 윗줄은 용병의 얼굴과 스킬, 아랫줄은 능력치와 장착 아이템, 이동·넘기기·도망. 오른쪽 절반에는 지도가 들어간다.
        /// 4:3 화면에서는 절반이 830쯤이므로 가운데에서 좌우 410 안에 놓는다.
        /// </summary>
        private static void BuildCommands(RectTransform panel, BattleView view)
        {
            panel.GetComponent<Image>().raycastTarget = true; // 창을 눌러도 걷지 않게 한다.
            var left = B.AnchorPoint("LeftAnchor", panel, new Vector2(0.25f, 0.5f));
            var member = BuildMember(left);

            var commandsRect = B.NewRect("Commands", left);
            var commands = commandsRect.gameObject.AddComponent<CanvasGroup>();
            var skillArea = B.NewRect("Skills", commandsRect);
            var skillButtons = new Object[4];
            var skillLabels = new Object[4];
            for (var i = 0; i < 4; i++)
            {
                var skill = B.Button($"Skill{i + 1}", skillArea, new Vector2(-56 + 134 * i, SkillRowY), new Vector2(128, 104),
                    B.ButtonColor, "-", B.LightText, 22);
                skillButtons[i] = skill.button;
                skillLabels[i] = skill.label;
            }

            var forward = Action("MoveForward", 0, B.ButtonColor, "battle.move_forward");
            var back = Action("MoveBack", 1, B.ButtonColor, "battle.move_back");
            var pass = Action("Pass", 2, B.ButtonColor, "battle.pass");
            var flee = Action("Flee", 3, FleeColor, "Flee");

            // 방에서 물건을 만났을 때만 켜진다. 스킬과 같은 자리를 쓴다.
            var curioChoice = B.NewRect("CurioChoice", left);
            var inspect = B.Button("Inspect", curioChoice, new Vector2(11, SkillRowY), new Vector2(262, 84), B.ButtonColor, "curio.inspect", B.LightText, 30);
            var passBy = B.Button("PassBy", curioChoice, new Vector2(279, SkillRowY), new Vector2(262, 84), B.ButtonColor, "curio.pass_by", B.LightText, 30);
            curioChoice.gameObject.SetActive(false);

            B.SetRefs(view,
                ("commands", commands), ("memberPanel", member), ("skillArea", skillArea.gameObject),
                ("forwardButton", forward.button), ("backButton", back.button), ("passButton", pass.button),
                ("fleeButton", flee.button), ("fleeLabel", flee.label),
                ("curioChoice", curioChoice.gameObject), ("inspectButton", inspect.button), ("passByButton", passBy.button),
                ("skillTooltip", BuildSkillTooltip(panel)));
            B.SetRefArray(view, "skillButtons", skillButtons);
            B.SetRefArray(view, "skillLabels", skillLabels);

            (Button button, TextMeshProUGUI label) Action(string name, int row, Color color, string labelKey)
                => B.Button(name, commandsRect, new Vector2(339, StatRowY(row)), new Vector2(142, 40), color, labelKey, B.LightText, 20);
        }

        /// <summary>아랫줄에서 능력치와 이동·넘기기·도망 버튼의 높이.</summary>
        private static float StatRowY(int row) => 8f - 44f * row;

        /// <summary>용병의 얼굴과 이름(윗줄), 능력치와 장착 아이템 칸(아랫줄). 얼굴은 실행할 때 MemberPanel이 그린다.</summary>
        private static MemberPanel BuildMember(RectTransform left)
        {
            var root = B.NewRect("Member", left);
            var face = B.Box("Face", root, new Vector2(-358, SkillRowY), new Vector2(104, 104), SlotColor).rectTransform;
            var name = Line("Name", root, new Vector2(-212, SkillRowY + 18), new Vector2(168, 42), 32, B.LightText, TextAlignmentOptions.Left);
            name.fontStyle = FontStyles.Bold;
            var job = Line("Job", root, new Vector2(-212, SkillRowY - 20), new Vector2(168, 34), 24, FaintText, TextAlignmentOptions.Left);

            var health = Stat("Health", "camp.detail.health", 0, 0, HealthColor);
            var stress = Stat("Stress", "camp.detail.stress", 1, 0, StressColor);
            var stats = new Object[]
            {
                Stat("Speed", "stat.speed", 0, 1, B.LightText), Stat("Attack", "stat.attack", 1, 1, B.LightText),
                Stat("Dodge", "stat.dodge", 0, 2, B.LightText), Stat("Critical", "stat.critical", 1, 2, B.LightText),
                Stat("Protection", "stat.protection", 0, 3, B.LightText), Stat("StunResistance", "stat.stun_resistance", 1, 3, B.LightText),
            };

            // 장착한 아이템의 그림은 실행할 때 MemberPanel이 그린다.
            var icons = new Object[4];
            var empties = new Object[4];
            var edges = new Object[4];
            var title = Line("EquipmentTitle", root, new Vector2(80, 14), new Vector2(340, 30), 21, FaintText, TextAlignmentOptions.Left);
            SceneText.Set(title, "member.equipment");
            var weapon = Equipment(0, "Weapon", -50, "equipment.weapon");
            Shape(weapon, 0, 16, 9, 58);
            Shape(weapon, 0, -14, 34, 7);
            Shape(weapon, 0, -26, 7, 18);
            var armor = Equipment(1, "Armor", 35, "equipment.armor");
            Shape(armor, 0, 4, 38, 56);
            Shape(armor, -24, 22, 14, 22);
            Shape(armor, 24, 22, 14, 22);
            for (var i = 0; i < EquipmentCatalog.SlotsOf(EquipmentKind.Trinket); i++) // 장신구는 조금 떨어뜨려 무기, 방어구와 구분한다.
            {
                var trinket = Equipment(2 + i, $"Trinket{i + 1}", 129 + 85 * i, "equipment.trinket");
                Shape(trinket, 0, 30, 5, 28);
                Shape(trinket, 0, 2, 28, 28, 45f);
            }

            var view = root.gameObject.AddComponent<MemberPanel>();
            B.SetRefs(view, ("faceArea", face), ("nameText", name), ("jobText", job), ("healthText", health), ("stressText", stress));
            B.SetRefArray(view, "statTexts", stats);
            B.SetRefArray(view, "equipmentIcons", icons);
            B.SetRefArray(view, "emptyEquipment", empties);
            B.SetRefArray(view, "equipmentEdges", edges);
            return view;

            RectTransform Equipment(int index, string objectName, float x, string key)
            {
                var slot = B.Box(objectName + "Slot", root, new Vector2(x, -75), new Vector2(79, 136), SlotColor);
                var outline = slot.gameObject.AddComponent<Outline>();
                outline.effectColor = PanelEdge;
                outline.effectDistance = new Vector2(2f, -2f);
                var label = Line("Label", slot.rectTransform, new Vector2(0, -50), new Vector2(73, 28), 20, FaintText, TextAlignmentOptions.Center);
                SceneText.Set(label, key);
                var icon = B.NewRect("Icon", slot.rectTransform);
                icon.sizeDelta = Vector2.one * 60f;
                icon.anchoredPosition = new Vector2(0, 14);
                icon.localScale = Vector3.one * 1.1f;
                var empty = B.StretchRect("Empty", slot.transform);
                (icons[index], empties[index], edges[index]) = (icon, empty.gameObject, outline);
                return empty;
            }

            // 빈칸에 무엇이 들어가는지 알려 주는 흐린 그림
            void Shape(RectTransform slot, float x, float y, float width, float height, float degrees = 0f)
                => B.Box("Shape", slot, new Vector2(x, y), new Vector2(width, height), EmptySlotColor).rectTransform.localRotation = Quaternion.Euler(0f, 0f, degrees);

            TextMeshProUGUI Stat(string objectName, string key, int column, int row, Color color)
            {
                var center = new Vector2(-333 + 158 * column, StatRowY(row));
                B.Box(objectName + "Back", root, center, new Vector2(154, 40), SlotColor);
                var label = Line(objectName + "Label", root, center + new Vector2(-33, 0), new Vector2(76, 32), 20, FaintText, TextAlignmentOptions.Left);
                SceneText.Set(label, key);
                return Line(objectName, root, center + new Vector2(39, 0), new Vector2(66, 32), 22, color, TextAlignmentOptions.Right);
            }

            TextMeshProUGUI Line(string objectName, RectTransform parent, Vector2 position, Vector2 size, float fontSize, Color color, TextAlignmentOptions alignment)
            {
                var text = Label(objectName, parent, position, size, fontSize, color);
                text.alignment = alignment;
                return text;
            }
        }

        /// <summary>조작 칸 바로 위 왼쪽에 뜨는 스킬 설명. 높이는 글에 맞춰 늘어난다. 꺼진 채로 돌려준다.</summary>
        internal static SkillTooltip BuildSkillTooltip(RectTransform panel)
        {
            var box = B.Box("SkillTooltip", panel, new Vector2(12f, 4f), new Vector2(480f, 0f), TooltipColor);
            var rect = box.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = Vector2.zero;
            var outline = box.gameObject.AddComponent<Outline>();
            outline.effectColor = PanelEdge;
            outline.effectDistance = new Vector2(1f, -1f);
            var layout = box.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 6, 8);
            layout.spacing = 0f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            box.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var title = B.Text("Name", rect, 21, B.LightText, TextAlignmentOptions.TopLeft);
            title.fontStyle = FontStyles.Bold;
            var detail = B.Text("Detail", rect, 17, B.LightText, TextAlignmentOptions.TopLeft);
            var tooltip = box.gameObject.AddComponent<SkillTooltip>();
            B.SetRefs(tooltip, ("nameText", title), ("detailText", detail));
            box.gameObject.SetActive(false);
            return tooltip;
        }

        /// <summary>한 줄 글자. 칸보다 길면 조금 작아진다.</summary>
        internal static TextMeshProUGUI Label(string name, RectTransform parent, Vector2 position, Vector2 size, float fontSize, Color color)
        {
            var rect = B.NewRect(name, parent);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.enableAutoSizing = true;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = fontSize * 0.6f;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }
    }
}
