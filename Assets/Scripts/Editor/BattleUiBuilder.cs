using NotMyCompanion.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using B = NotMyCompanion.EditorTools.M1SceneBuilder;

namespace NotMyCompanion.EditorTools
{
    /// <summary>던전 씬의 탐험·전투 화면을 만든다. 위는 지금 있는 방, 왼쪽 아래는 조작, 오른쪽 아래는 지도다. 용병과 적은 실행할 때 BattleView가 세운다.</summary>
    internal static class BattleUiBuilder
    {
        internal const float PanelHeight = 320f;

        private static readonly Color BackColor = new Color(0.05f, 0.035f, 0.075f);
        private static readonly Color GroundColor = new Color(0.085f, 0.06f, 0.11f);
        private static readonly Color PanelColor = new Color(0.09f, 0.07f, 0.06f);
        private static readonly Color TooltipColor = new Color(0.09f, 0.07f, 0.06f, 0.96f);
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
            var round = Label("Round", top, new Vector2(0, -36), new Vector2(400, 44), 32, B.LightText);
            round.fontStyle = FontStyles.Bold;
            var order = B.NewRect("TurnOrder", top);
            order.anchoredPosition = new Vector2(0, -90);
            order.sizeDelta = new Vector2(1240, 46);
            var layout = order.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var message = Label("Message", top, new Vector2(0, -156), new Vector2(1200, 56), 40, MessageColor);
            message.fontStyle = FontStyles.Bold;

            // 아래: 조작
            var panel = B.Stretch("CommandPanel", area, PanelColor).rectTransform;
            panel.anchorMax = new Vector2(1f, 0f);
            panel.pivot = new Vector2(0.5f, 0f);
            panel.sizeDelta = new Vector2(0f, PanelHeight);
            var edge = B.Stretch("Edge", panel, PanelEdge).rectTransform;
            edge.anchorMin = new Vector2(0f, 1f);
            edge.sizeDelta = new Vector2(0f, 6f);

            // 왼쪽 아래: 조작. 오른쪽 끝에는 지도가 들어간다.
            var left = B.AnchorPoint("LeftAnchor", panel, new Vector2(0f, 0.5f));
            left.anchoredPosition = new Vector2(-36f, 0f); // 4:3 화면에서도 지도와 겹치지 않게 왼쪽 여백을 줄인다.
            var actor = Label("Actor", left, new Vector2(620, 118), new Vector2(1120, 48), 38, B.LightText);
            actor.alignment = TextAlignmentOptions.Left;
            actor.fontStyle = FontStyles.Bold;
            var hint = Label("Hint", left, new Vector2(620, 52), new Vector2(1120, 76), 27, B.LightText);
            hint.alignment = TextAlignmentOptions.Left;
            hint.textWrappingMode = TextWrappingModes.Normal;

            var commandsRect = B.NewRect("Commands", left);
            var commands = commandsRect.gameObject.AddComponent<CanvasGroup>();
            var skillButtons = new Object[4];
            var skillLabels = new Object[4];
            for (var i = 0; i < 4; i++)
            {
                var skill = B.Button($"Skill{i + 1}", commandsRect, new Vector2(155 + 198 * i, -72), new Vector2(190, 128),
                    B.ButtonColor, "-", B.LightText, 26);
                skillButtons[i] = skill.button;
                skillLabels[i] = skill.label;
            }

            var forward = B.Button("MoveForward", commandsRect, new Vector2(940, -38), new Vector2(170, 60), B.ButtonColor, "battle.move_forward", B.LightText, 23);
            var back = B.Button("MoveBack", commandsRect, new Vector2(940, -106), new Vector2(170, 60), B.ButtonColor, "battle.move_back", B.LightText, 23);
            var pass = B.Button("Pass", commandsRect, new Vector2(1118, -38), new Vector2(170, 60), B.ButtonColor, "battle.pass", B.LightText, 23);
            var flee = B.Button("Flee", commandsRect, new Vector2(1118, -106), new Vector2(170, 60), FleeColor, "Flee", B.LightText, 23);

            // 방에서 물건을 만났을 때만 켜진다. 전투 버튼과 같은 자리를 쓴다.
            var curioChoice = B.NewRect("CurioChoice", left);
            var inspect = B.Button("Inspect", curioChoice, new Vector2(195, -72), new Vector2(270, 84), B.ButtonColor, "curio.inspect", B.LightText, 30);
            var passBy = B.Button("PassBy", curioChoice, new Vector2(485, -72), new Vector2(270, 84), B.ButtonColor, "curio.pass_by", B.LightText, 30);
            curioChoice.gameObject.SetActive(false);

            var map = DungeonMapUiBuilder.Build(panel, area);
            var tooltip = BuildSkillTooltip(panel);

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
            B.SetRefs(resultPanel, ("titleText", resultText), ("summaryText", summary), ("memberArea", members), ("continueButton", resultButton.button));
            result.gameObject.SetActive(false);

            var view = area.gameObject.AddComponent<BattleView>();
            B.SetRefs(view,
                ("stage", stage), ("turnOrderArea", order), ("roundText", round), ("messageText", message),
                ("commands", commands), ("actorText", actor), ("hintText", hint),
                ("forwardButton", forward.button), ("backButton", back.button), ("passButton", pass.button),
                ("fleeButton", flee.button), ("fleeLabel", flee.label),
                ("curioChoice", curioChoice.gameObject), ("inspectButton", inspect.button), ("passByButton", passBy.button),
                ("resultPanel", resultPanel), ("skillTooltip", tooltip));
            B.SetRefArray(view, "skillButtons", skillButtons);
            B.SetRefArray(view, "skillLabels", skillLabels);
            area.gameObject.SetActive(false);
            return (view, map);
        }

        /// <summary>조작 칸 바로 위 왼쪽에 뜨는 스킬 설명. 높이는 글에 맞춰 늘어난다. 꺼진 채로 돌려준다.</summary>
        internal static SkillTooltip BuildSkillTooltip(RectTransform panel)
        {
            var box = B.Box("SkillTooltip", panel, new Vector2(24f, 12f), new Vector2(760f, 0f), TooltipColor);
            var rect = box.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = Vector2.zero;
            var outline = box.gameObject.AddComponent<Outline>();
            outline.effectColor = PanelEdge;
            outline.effectDistance = new Vector2(2f, -2f);
            var layout = box.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 16, 18);
            layout.spacing = 4f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            box.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var title = B.Text("Name", rect, 30, B.LightText, TextAlignmentOptions.TopLeft);
            title.fontStyle = FontStyles.Bold;
            var detail = B.Text("Detail", rect, 24, B.LightText, TextAlignmentOptions.TopLeft);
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
