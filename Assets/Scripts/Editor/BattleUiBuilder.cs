using NotMyCompanion.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using B = NotMyCompanion.EditorTools.M1SceneBuilder;

namespace NotMyCompanion.EditorTools
{
    /// <summary>던전 씬의 전투 화면을 만든다. 용병과 적은 실행할 때 BattleView가 세운다.</summary>
    internal static class BattleUiBuilder
    {
        private const float PanelHeight = 320f;

        private static readonly Color BackColor = new Color(0.05f, 0.035f, 0.075f);
        private static readonly Color GroundColor = new Color(0.085f, 0.06f, 0.11f);
        private static readonly Color PanelColor = new Color(0.09f, 0.07f, 0.06f);
        private static readonly Color PanelEdge = new Color(0.35f, 0.24f, 0.15f);
        private static readonly Color FleeColor = new Color(0.45f, 0.13f, 0.11f);
        private static readonly Color MessageColor = new Color(0.98f, 0.84f, 0.56f);

        /// <summary>화면 전체를 덮는 전투 패널. 꺼진 채로 돌려준다.</summary>
        public static BattleView Build(RectTransform root)
        {
            var screen = B.Stretch("Battle", root, BackColor);
            screen.raycastTarget = true; // 뒤의 스테이지가 눌리지 않게 막는다.
            var area = screen.rectTransform;

            var ground = B.Stretch("Ground", area, GroundColor).rectTransform;
            ground.anchorMax = new Vector2(1f, 0.42f);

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

            var units = B.AnchorPoint("Units", area, new Vector2(0.5f, 0.5f));
            units.anchoredPosition = new Vector2(0f, 60f);

            // 아래: 조작
            var panel = B.Stretch("CommandPanel", area, PanelColor).rectTransform;
            panel.anchorMax = new Vector2(1f, 0f);
            panel.pivot = new Vector2(0.5f, 0f);
            panel.sizeDelta = new Vector2(0f, PanelHeight);
            var edge = B.Stretch("Edge", panel, PanelEdge).rectTransform;
            edge.anchorMin = new Vector2(0f, 1f);
            edge.sizeDelta = new Vector2(0f, 6f);

            var center = B.AnchorPoint("Center", panel, new Vector2(0.5f, 0.5f));
            var actor = Label("Actor", center, new Vector2(-620, 88), new Vector2(400, 60), 40, B.LightText);
            actor.alignment = TextAlignmentOptions.Left;
            actor.fontStyle = FontStyles.Bold;

            var commandsRect = B.NewRect("Commands", center);
            var commands = commandsRect.gameObject.AddComponent<CanvasGroup>();
            var hint = Label("Hint", commandsRect, new Vector2(210, 88), new Vector2(1220, 96), 28, B.LightText);
            hint.alignment = TextAlignmentOptions.Left;
            hint.textWrappingMode = TextWrappingModes.Normal;

            var skillButtons = new Object[4];
            var skillLabels = new Object[4];
            for (var i = 0; i < 4; i++)
            {
                var skill = B.Button($"Skill{i + 1}", commandsRect, new Vector2(-700 + 250 * i, -55), new Vector2(236, 130),
                    B.ButtonColor, "-", B.LightText, 28);
                skillButtons[i] = skill.button;
                skillLabels[i] = skill.label;
            }

            var forward = B.Button("MoveForward", commandsRect, new Vector2(370, -21), new Vector2(240, 60), B.ButtonColor, "Move Forward", B.LightText, 28);
            var back = B.Button("MoveBack", commandsRect, new Vector2(370, -89), new Vector2(240, 60), B.ButtonColor, "Move Back", B.LightText, 28);
            var pass = B.Button("Pass", commandsRect, new Vector2(625, -21), new Vector2(240, 60), B.ButtonColor, "Pass", B.LightText, 28);
            var flee = B.Button("Flee", commandsRect, new Vector2(625, -89), new Vector2(240, 60), FleeColor, "Flee", B.LightText, 28);

            // 결과
            var result = B.Stretch("Result", area, B.DimColor);
            result.raycastTarget = true;
            var box = B.Box("Box", result.rectTransform, new Vector2(0, 40), new Vector2(940, 600), B.PanelColor);
            var resultText = Label("Title", box.rectTransform, new Vector2(0, 230), new Vector2(860, 80), 60, MessageColor);
            resultText.fontStyle = FontStyles.Bold;
            var summary = Label("Summary", box.rectTransform, new Vector2(0, 165), new Vector2(860, 44), 30, B.LightText);
            var members = B.NewRect("Members", box.rectTransform);
            members.anchoredPosition = new Vector2(0, 10);
            var resultButton = B.Button("Continue", box.rectTransform, new Vector2(0, -230), new Vector2(300, 76), B.ButtonColor, "Continue", B.LightText, 34);
            var resultPanel = result.gameObject.AddComponent<BattleResultPanel>();
            B.SetRefs(resultPanel, ("titleText", resultText), ("summaryText", summary), ("memberArea", members), ("continueButton", resultButton.button));
            result.gameObject.SetActive(false);

            var view = screen.gameObject.AddComponent<BattleView>();
            B.SetRefs(view,
                ("unitArea", units), ("turnOrderArea", order), ("roundText", round), ("messageText", message),
                ("commands", commands), ("actorText", actor), ("hintText", hint),
                ("forwardButton", forward.button), ("backButton", back.button), ("passButton", pass.button),
                ("fleeButton", flee.button), ("fleeLabel", flee.label),
                ("resultPanel", resultPanel));
            B.SetRefArray(view, "skillButtons", skillButtons);
            B.SetRefArray(view, "skillLabels", skillLabels);
            screen.gameObject.SetActive(false);
            return view;
        }

        /// <summary>한 줄 글자. 칸보다 길면 조금 작아진다.</summary>
        private static TextMeshProUGUI Label(string name, RectTransform parent, Vector2 position, Vector2 size, float fontSize, Color color)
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
