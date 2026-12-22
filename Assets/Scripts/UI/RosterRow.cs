using NotMyCompanion.Core;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 보유 용병 목록의 한 줄: 무장한 얼굴, 이름, 직업·분류, 체력 막대, 부상 표시, 파티 테두리.
    /// 캠프와 모집 천막이 같은 모양을 쓴다. 누르기·끌기는 쓰는 쪽에서 붙인다.
    /// </summary>
    public static class RosterRow
    {
        private const float Height = 116f;
        private const float ConditionIconSize = 34f;
        private const float TextLeft = 118f;

        // 막대 전체 길이는 모두 같고, 칸 수가 적을수록 한 칸이 넓다.
        private const float HealthBarWidth = 267f;
        private const float HealthCellHeight = 16f;
        private const float HealthCellGap = 3f;

        public static readonly Color RowColor = new Color(0.20f, 0.15f, 0.13f, 0.5f);
        private static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);
        private static readonly Color DimText = new Color(0.75f, 0.69f, 0.60f);
        private static readonly Color HealthColor = new Color(0.80f, 0.13f, 0.11f);
        private static readonly Color EmptyHealthColor = new Color(0.07f, 0.04f, 0.04f, 0.85f);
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

            var injured = adventurer.condition == AdventurerCondition.Injured;
            Label("Name", row, adventurer.displayIdentity.name, 30, LightText, FontStyles.Bold, 6f, injured ? -64f : -16f, 42f);
            var role = JobCatalog.GetRole(adventurer.displayIdentity.job);
            Label("Job", row, $"{adventurer.displayIdentity.job} · {JobCatalog.Label(role)}", 24, DimText, FontStyles.Normal, 47f, -16f, 34f);
            DrawHealthBar(row, adventurer);

            if (injured)
            {
                var icon = NewUi("ConditionIcon", row);
                icon.anchorMin = icon.anchorMax = new Vector2(1f, 1f);
                icon.pivot = new Vector2(1f, 1f);
                icon.sizeDelta = new Vector2(ConditionIconSize, ConditionIconSize);
                icon.anchoredPosition = new Vector2(-16f, -10f);
                DrawBloodScratches(icon);
            }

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

        /// <summary>칸으로 나뉜 빨간 체력 막대. 잃은 체력은 어두운 칸으로 남고, 한 칸이 덜 찼으면 그만큼만 칠한다.</summary>
        private static void DrawHealthBar(RectTransform row, AdventurerData adventurer)
        {
            var bar = NewUi("HealthBar", row);
            bar.anchorMin = bar.anchorMax = bar.pivot = Vector2.zero;
            bar.anchoredPosition = new Vector2(TextLeft, 13f);

            var cells = adventurer.MaxHealth / GameRules.HealthPerCell;
            var cellWidth = (HealthBarWidth - HealthCellGap * (cells - 1)) / cells;
            for (var i = 0; i < cells; i++)
            {
                var cell = NewUi("Cell" + (i + 1), bar);
                cell.anchorMin = cell.anchorMax = cell.pivot = Vector2.zero;
                cell.anchoredPosition = new Vector2(i * (cellWidth + HealthCellGap), 0f);
                cell.sizeDelta = new Vector2(cellWidth, HealthCellHeight);
                AddFlatImage(cell, EmptyHealthColor);

                var filled = Mathf.Clamp01((adventurer.health - i * GameRules.HealthPerCell) / (float)GameRules.HealthPerCell);
                if (filled <= 0f) continue;
                var fill = NewUi("Fill", cell);
                fill.anchorMin = Vector2.zero;
                fill.anchorMax = new Vector2(filled, 1f);
                fill.offsetMin = fill.offsetMax = Vector2.zero;
                AddFlatImage(fill, HealthColor);
            }
        }

        private static void AddFlatImage(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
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
            rt.offsetMin = new Vector2(TextLeft, -top - height);
            rt.offsetMax = new Vector2(right, -top);
            var label = rt.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.enableAutoSizing = true; // 긴 글자는 잘리기 전에 먼저 조금 작아진다.
            label.fontSizeMax = size;
            label.fontSizeMin = size * 0.75f;
            label.color = color;
            label.fontStyle = style;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
        }
    }
}
