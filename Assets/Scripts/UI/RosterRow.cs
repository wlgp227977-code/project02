using NotMyCompanion.Core;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 보유 용병 목록의 한 줄: 무장한 얼굴, 이름, 직업·분류(붕괴했으면 붕괴 표시), 체력 막대, 스트레스 막대, 파티 테두리.
    /// 캠프와 모집 천막이 같은 모양을 쓴다. 누르기·끌기는 쓰는 쪽에서 붙인다.
    /// </summary>
    public static class RosterRow
    {
        private const float Height = 116f;
        private const float TextLeft = 118f;

        // 막대 전체 길이는 모두 같고, 칸 수가 적을수록 한 칸이 넓다.
        private const float HealthBarWidth = 267f;
        private const float HealthCellHeight = 14f;
        private const float HealthCellGap = 3f;
        private const float HealthBarBottom = 18f;

        private const float StressBarHeight = 7f;
        private const float StressBarBottom = 7f;

        private const string CollapsedTag = "#CC8CFF";

        public static readonly Color RowColor = new Color(0.20f, 0.15f, 0.13f, 0.5f);

        /// <summary>세부창이 열려 있는 용병의 줄.</summary>
        public static readonly Color SelectedColor = new Color(0.36f, 0.25f, 0.17f);

        private static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);
        private static readonly Color DimText = new Color(0.75f, 0.69f, 0.60f);
        private static readonly Color HealthColor = new Color(0.80f, 0.13f, 0.11f);
        private static readonly Color EmptyHealthColor = new Color(0.07f, 0.04f, 0.04f, 0.85f);
        private static readonly Color StressColor = new Color(0.46f, 0.32f, 0.72f);
        // 치료소에 있는 용병: 불이 꺼진 것처럼 색을 빼고 어둡게 한다.
        private static readonly Color OffNameText = new Color(0.42f, 0.41f, 0.41f);
        private static readonly Color OffJobText = new Color(0.33f, 0.32f, 0.32f);
        private static readonly Color OffHealthColor = new Color(0.27f, 0.25f, 0.25f);
        private static readonly Color OffStressColor = new Color(0.24f, 0.22f, 0.28f);
        private static readonly Color OffFaceTint = new Color(0.32f, 0.32f, 0.34f);

        private static readonly Color PartyFrameColor = new Color(0.86f, 0.62f, 0.22f);

        /// <summary>content(세로 레이아웃) 아래에 줄을 만들고 배경 이미지를 돌려준다. 치료소에 있는 용병은 어둡게 그린다.</summary>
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

            var off = adventurer.IsInInfirmary;

            // 실제 정체는 표시하지 않는다 (기획서 4.1). 보이는 정보는 제출 서류 기준이다.
            var face = FaceThumbnail.CreateArmored(row, 96f, adventurer.displayIdentity.job);
            face.anchorMin = face.anchorMax = new Vector2(0f, 0.5f);
            face.pivot = new Vector2(0f, 0.5f);
            face.anchoredPosition = new Vector2(10f, 0f);
            if (off)
            {
                foreach (var graphic in face.GetComponentsInChildren<Graphic>()) graphic.color *= OffFaceTint;
            }

            Label("Name", row, adventurer.displayIdentity.NameText, 30, off ? OffNameText : LightText, FontStyles.Bold, 6f, -16f, 42f);
            var role = JobCatalog.GetRole(adventurer.displayIdentity.job);
            var job = $"{adventurer.displayIdentity.JobText} · {JobCatalog.Label(role)}";
            if (adventurer.isCollapsed) job = $"{CollapsedText()} · {job}"; // 줄이 길면 뒤가 잘리므로 앞에 둔다.
            Label("Job", row, job, 24, off ? OffJobText : DimText, FontStyles.Normal, 47f, -16f, 34f);
            DrawHealthBar(row, adventurer, off ? OffHealthColor : HealthColor);
            DrawStressBar(row, adventurer, off ? OffStressColor : StressColor);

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

        /// <summary>용병이 지금 있는 곳: 파티의 몇 열, 치료소, 캠프.</summary>
        public static string PlaceText(AdventurerData adventurer)
            => adventurer.IsInParty ? GameText.Get("common.place.party", ("rank", adventurer.partyRank))
                : GameText.Get(adventurer.IsInInfirmary ? "common.place.infirmary" : "common.place.camp");

        /// <summary>"40/80" 꼴의 체력 글자. 가득 차 있으면 초록, 잃었으면 빨강.</summary>
        public static string HealthText(AdventurerData adventurer)
        {
            var color = adventurer.health < adventurer.MaxHealth ? "#EE7361" : "#9ED18C";
            return $"<color={color}>{adventurer.health}/{adventurer.MaxHealth}</color>";
        }

        /// <summary>"120/200" 꼴의 스트레스 글자. 붕괴했으면 뒤에 붕괴라고 적는다.</summary>
        public static string StressText(AdventurerData adventurer)
            => $"{adventurer.stress}/{GameRules.MaxStress}" + (adventurer.isCollapsed ? "  " + CollapsedText() : "");

        private static string CollapsedText() => $"<color={CollapsedTag}>{GameText.Get("battle.unit.collapsed")}</color>";

        /// <summary>체력 막대 아래의 가는 스트레스 막대. 전투 화면과 같은 보라색이다.</summary>
        private static void DrawStressBar(RectTransform row, AdventurerData adventurer, Color stressColor)
        {
            var bar = NewUi("StressBar", row);
            bar.anchorMin = bar.anchorMax = bar.pivot = Vector2.zero;
            bar.anchoredPosition = new Vector2(TextLeft, StressBarBottom);
            bar.sizeDelta = new Vector2(HealthBarWidth, StressBarHeight);
            AddFlatImage(bar, EmptyHealthColor);
            AddFill(bar, adventurer.stress / (float)GameRules.MaxStress, stressColor);
        }

        /// <summary>칸으로 나뉜 체력 막대. 잃은 체력은 어두운 칸으로 남고, 한 칸이 덜 찼으면 그만큼만 칠한다.</summary>
        private static void DrawHealthBar(RectTransform row, AdventurerData adventurer, Color healthColor)
        {
            var bar = NewUi("HealthBar", row);
            bar.anchorMin = bar.anchorMax = bar.pivot = Vector2.zero;
            bar.anchoredPosition = new Vector2(TextLeft, HealthBarBottom);

            // 장착 아이템으로 최대 체력이 칸으로 나누어떨어지지 않으면 마지막 칸은 그만큼 좁다.
            var cells = Mathf.CeilToInt(adventurer.MaxHealth / (float)GameRules.HealthPerCell);
            var healthWidth = (HealthBarWidth - HealthCellGap * (cells - 1)) / adventurer.MaxHealth;
            var cellWidth = healthWidth * GameRules.HealthPerCell;
            for (var i = 0; i < cells; i++)
            {
                var health = Mathf.Min(GameRules.HealthPerCell, adventurer.MaxHealth - i * GameRules.HealthPerCell);
                var cell = NewUi("Cell" + (i + 1), bar);
                cell.anchorMin = cell.anchorMax = cell.pivot = Vector2.zero;
                cell.anchoredPosition = new Vector2(i * (cellWidth + HealthCellGap), 0f);
                cell.sizeDelta = new Vector2(healthWidth * health, HealthCellHeight);
                AddFlatImage(cell, EmptyHealthColor);

                var filled = Mathf.Clamp01((adventurer.health - i * GameRules.HealthPerCell) / (float)health);
                AddFill(cell, filled, healthColor);
            }
        }

        /// <summary>막대나 칸을 왼쪽부터 ratio(0~1)만큼 칠한다.</summary>
        private static void AddFill(RectTransform area, float ratio, Color color)
        {
            if (ratio <= 0f) return;
            var fill = NewUi("Fill", area);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(ratio, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            AddFlatImage(fill, color);
        }

        private static void AddFlatImage(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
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
