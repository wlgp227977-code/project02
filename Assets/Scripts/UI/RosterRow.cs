using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 보유 용병 목록의 한 줄: 무장한 얼굴, 이름, 직업·분류, 상태 아이콘, 파티 테두리.
    /// 캠프와 모집 천막이 같은 모양을 쓴다. 누르기·끌기는 쓰는 쪽에서 붙인다.
    /// </summary>
    public static class RosterRow
    {
        private const float Height = 116f;
        private const float ConditionIconSize = 34f;

        public static readonly Color RowColor = new Color(0.20f, 0.15f, 0.13f);
        private static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);
        private static readonly Color DimText = new Color(0.75f, 0.69f, 0.60f);
        private static readonly Color HealthyCrossColor = new Color(0.96f, 0.94f, 0.90f);
        private static readonly Color BloodColor = new Color(0.62f, 0.07f, 0.06f);
        private static readonly Color PartyFrameColor = new Color(0.86f, 0.62f, 0.22f);

        /// <summary>content(세로 레이아웃) 아래에 줄을 만들고 배경 이미지를 돌려준다.</summary>
        public static Image Create(RectTransform content, AdventurerData adventurer)
        {
            var row = NewUi("Row_" + adventurer.displayIdentity.name, content);
            var layout = row.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = Height;
            layout.minHeight = Height;

            var background = row.gameObject.AddComponent<Image>();
            background.sprite = PlaceholderSprites.Rounded;
            background.type = Image.Type.Sliced;
            background.color = RowColor;

            // 실제 정체는 표시하지 않는다 (기획서 4.1). 보이는 정보는 제출 서류 기준이다.
            var face = FaceThumbnail.CreateArmored(row, 96f, adventurer.displayIdentity.job);
            face.anchorMin = face.anchorMax = new Vector2(0f, 0.5f);
            face.pivot = new Vector2(0f, 0.5f);
            face.anchoredPosition = new Vector2(10f, 0f);

            Label("Name", row, adventurer.displayIdentity.name, 30, LightText, FontStyles.Bold, 14f, -64f, 52f);
            var role = JobCatalog.GetRole(adventurer.displayIdentity.job);
            Label("Job", row, $"{adventurer.displayIdentity.job} · {JobCatalog.Label(role)}", 24, DimText, FontStyles.Normal, 62f, -16f, 40f);

            // 목록에서는 상태를 글자 대신 아이콘으로 보여 준다 (상세 창은 글자).
            var icon = NewUi("ConditionIcon", row);
            icon.anchorMin = icon.anchorMax = new Vector2(1f, 1f);
            icon.pivot = new Vector2(1f, 1f);
            icon.sizeDelta = new Vector2(ConditionIconSize, ConditionIconSize);
            icon.anchoredPosition = new Vector2(-16f, -16f);
            if (adventurer.condition == AdventurerCondition.Injured) DrawBloodScratches(icon);
            else DrawHealthyCross(icon);

            // 파티에 속한 용병은 줄 둘레에 짙은 테두리를 두른다.
            if (adventurer.IsInParty)
            {
                var frame = NewUi("PartyFrame", row);
                frame.anchorMin = Vector2.zero;
                frame.anchorMax = Vector2.one;
                frame.offsetMin = frame.offsetMax = Vector2.zero;
                var frameImage = frame.gameObject.AddComponent<Image>();
                frameImage.sprite = PlaceholderSprites.RoundedFrame;
                frameImage.type = Image.Type.Sliced;
                frameImage.color = PartyFrameColor;
                frameImage.raycastTarget = false;
            }

            return background;
        }

        /// <summary>건강: 하얀 십자 (초록은 치료가 필요해 보여서 쓰지 않는다).</summary>
        private static void DrawHealthyCross(RectTransform icon)
        {
            const float thickness = ConditionIconSize * 0.32f;
            Bar(icon, "Vertical", new Vector2(thickness, ConditionIconSize), 0f, HealthyCrossColor);
            Bar(icon, "Horizontal", new Vector2(ConditionIconSize, thickness), 0f, HealthyCrossColor);
        }

        /// <summary>부상: 사선으로 긁힌 핏자국 세 줄.</summary>
        private static void DrawBloodScratches(RectTransform icon)
        {
            for (var i = 0; i < 3; i++)
            {
                var bar = Bar(icon, "Scratch" + i, new Vector2(5f, ConditionIconSize * 1.05f), -35f, BloodColor);
                bar.anchoredPosition = new Vector2((i - 1) * 10f, (i - 1) * 1.5f);
            }
        }

        private static RectTransform Bar(RectTransform parent, string name, Vector2 size, float angle, Color color)
        {
            var bar = NewUi(name, parent);
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0.5f);
            bar.sizeDelta = size;
            bar.localRotation = Quaternion.Euler(0f, 0f, angle);
            var image = bar.gameObject.AddComponent<Image>();
            image.sprite = PlaceholderSprites.Rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 6f;
            image.color = color;
            image.raycastTarget = false;
            return bar;
        }

        private static RectTransform NewUi(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>얼굴 오른쪽에 놓는 한 줄 글자. top은 줄의 위쪽 가장자리, right는 오른쪽 끝 기준.</summary>
        private static void Label(string name, Transform parent, string text, float size, Color color, FontStyles style,
            float top, float right, float height)
        {
            var rt = NewUi(name, parent);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(118f, -top - height);
            rt.offsetMax = new Vector2(right, -top);
            var label = rt.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.fontStyle = style;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
        }
    }
}
