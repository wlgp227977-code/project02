using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 캠프 메인 화면: 마을 건물(왼쪽 아래 모집 천막 + 기능을 붙일 건물 5개),
    /// 오른쪽 보유 용병 목록, 누르면 열리는 용병 상세, 아래쪽 바(골드·탐험·모집).
    /// 파티 편성(4단계)과 탐험(5단계)은 다음 단계에서 붙인다.
    /// </summary>
    public class CampView : MonoBehaviour
    {
        [Header("Bottom Bar")]
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private Button expeditionButton;
        [SerializeField] private Button[] recruitButtons = new Button[0];

        [Header("Roster")]
        [SerializeField] private TMP_Text rosterHeader;
        [SerializeField] private RectTransform rosterContent;
        [SerializeField] private TMP_Text rosterEmptyText;

        [Header("Detail")]
        [SerializeField] private GameObject detailPanel;
        [SerializeField] private PortraitView detailPortrait;
        [SerializeField] private TMP_Text detailNameText;
        [SerializeField] private TMP_Text detailInfoText;
        [SerializeField] private Button detailCloseButton;

        private const float RowHeight = 116f;
        private const float FaceScale = 0.28f;

        private static readonly Color RowColor = new Color(0.20f, 0.15f, 0.13f);
        private static readonly Color RowSelectedColor = new Color(0.36f, 0.25f, 0.17f);
        private static readonly Color FaceBackColor = new Color(0.11f, 0.08f, 0.07f);
        private static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);
        private static readonly Color DimText = new Color(0.75f, 0.69f, 0.60f);
        private static readonly Color InjuredText = new Color(0.93f, 0.45f, 0.38f);
        private static readonly Color HealthyText = new Color(0.62f, 0.82f, 0.55f);

        private readonly List<GameObject> _rows = new List<GameObject>();
        private string _selectedId;

        private void Awake()
        {
            foreach (var button in recruitButtons)
                button.onClick.AddListener(SceneFlow.GoToRecruitment);

            // '탐험 다녀오기'는 5단계(#10)에서 연결한다.
            expeditionButton.interactable = false;
            detailCloseButton.onClick.AddListener(CloseDetail);
            detailPanel.SetActive(false);
        }

        private void OnEnable()
        {
            GameSession.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            GameSession.Changed -= Refresh;
        }

        private void Refresh()
        {
            var state = GameSession.State;
            goldText.text = $"골드  <b>{state.gold:N0}</b>";
            rosterHeader.text = $"보유 용병 {state.adventurers.Count}";
            RebuildRows(state.adventurers);

            var selected = state.adventurers.FirstOrDefault(a => a.id == _selectedId);
            if (selected == null) CloseDetail();
            else ShowDetail(selected);
        }

        // ------------------------------------------------------------------
        // 목록
        // ------------------------------------------------------------------

        private void RebuildRows(IReadOnlyList<AdventurerData> adventurers)
        {
            foreach (var row in _rows) Destroy(row);
            _rows.Clear();

            rosterEmptyText.gameObject.SetActive(adventurers.Count == 0);
            foreach (var adventurer in adventurers)
                _rows.Add(CreateRow(adventurer));
        }

        private GameObject CreateRow(AdventurerData adventurer)
        {
            var row = NewUi("Row_" + adventurer.displayIdentity.name, rosterContent);
            var layout = row.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = RowHeight;
            layout.minHeight = RowHeight;

            var background = row.gameObject.AddComponent<Image>();
            background.sprite = PlaceholderSprites.Rounded;
            background.type = Image.Type.Sliced;
            background.color = adventurer.id == _selectedId ? RowSelectedColor : RowColor;
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var id = adventurer.id;
            button.onClick.AddListener(() => ToggleDetail(id));

            // 얼굴: 초상화를 줄여 머리 부분만 보이게 자른다.
            var face = NewUi("Face", row);
            face.anchorMin = face.anchorMax = new Vector2(0f, 0.5f);
            face.pivot = new Vector2(0f, 0.5f);
            face.anchoredPosition = new Vector2(10f, 0f);
            face.sizeDelta = new Vector2(96f, 96f);
            var faceBack = face.gameObject.AddComponent<Image>();
            faceBack.color = FaceBackColor;
            faceBack.raycastTarget = false;
            face.gameObject.AddComponent<RectMask2D>();
            var portraitRect = NewUi("Portrait", face);
            portraitRect.anchorMin = portraitRect.anchorMax = new Vector2(0.5f, 0f);
            portraitRect.pivot = new Vector2(0.5f, 0f);
            portraitRect.sizeDelta = new Vector2(PortraitView.Width, PortraitView.Height);
            portraitRect.localScale = Vector3.one * FaceScale;
            portraitRect.anchoredPosition = new Vector2(0f, 48f - 450f * FaceScale);
            var portrait = portraitRect.gameObject.AddComponent<PortraitView>();
            portrait.Show(adventurer.appearance);
            foreach (var graphic in portraitRect.GetComponentsInChildren<Graphic>())
                graphic.raycastTarget = false;

            var name = Label("Name", row, adventurer.displayIdentity.name, 30, LightText, FontStyles.Bold);
            Place(name.rectTransform, 118f, 14f, -90f, 52f);

            var role = JobCatalog.GetRole(adventurer.displayIdentity.job);
            var sub = Label("Job", row, $"{adventurer.displayIdentity.job} · {JobCatalog.Label(role)}", 24, DimText, FontStyles.Normal);
            Place(sub.rectTransform, 118f, 62f, -130f, 40f);

            var condition = Label("Condition", row, JobCatalog.Label(adventurer.condition), 24,
                adventurer.condition == AdventurerCondition.Injured ? InjuredText : HealthyText, FontStyles.Bold);
            condition.alignment = TextAlignmentOptions.Right;
            Place(condition.rectTransform, -100f, 14f, -14f, 34f, fromRight: true);

            if (adventurer.IsInParty)
            {
                var rank = Label("Rank", row, $"파티 {adventurer.partyRank}열", 22, LightText, FontStyles.Normal);
                rank.alignment = TextAlignmentOptions.Right;
                Place(rank.rectTransform, -120f, 46f, -14f, 30f, fromRight: true);
            }

            return row.gameObject;
        }

        // ------------------------------------------------------------------
        // 상세
        // ------------------------------------------------------------------

        private void ToggleDetail(string id)
        {
            _selectedId = _selectedId == id ? null : id;
            Refresh();
        }

        private void ShowDetail(AdventurerData adventurer)
        {
            detailPanel.SetActive(true);
            detailPortrait.Show(adventurer.appearance);

            var identity = adventurer.displayIdentity;
            var role = JobCatalog.GetRole(identity.job);
            var place = adventurer.IsInParty ? $"파티 {adventurer.partyRank}열" : "캠프";
            var conditionColor = adventurer.condition == AdventurerCondition.Injured ? "#EE7361" : "#9ED18C";

            // 실제 정체는 보여 주지 않는다 (기획서 4.1). 보이는 정보는 제출 서류 기준이다.
            detailNameText.text = identity.name;
            detailInfoText.text =
                $"직업  {identity.job}\n" +
                $"분류  {JobCatalog.Label(role)}\n" +
                // 오른쪽 칸이 1열, ●가 적합한 열
                $"범위  <mspace=0.9em>{JobCatalog.RankPattern(role)}</mspace>\n" +
                $"소속  {identity.affiliation}\n" +
                $"출신  {identity.origin}\n" +
                $"상태  <color={conditionColor}>{JobCatalog.Label(adventurer.condition)}</color>\n" +
                $"위치  {place}";
        }

        private void CloseDetail()
        {
            if (_selectedId != null)
            {
                _selectedId = null;
                foreach (var row in _rows)
                    row.GetComponent<Image>().color = RowColor;
            }

            detailPanel.SetActive(false);
        }

        // ------------------------------------------------------------------
        // UI 생성 도우미
        // ------------------------------------------------------------------

        private static RectTransform NewUi(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static TextMeshProUGUI Label(string name, Transform parent, string text, float size, Color color, FontStyles style)
        {
            var label = NewUi(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.fontStyle = style;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
            return label;
        }

        /// <summary>줄의 위쪽 가장자리 기준으로 배치한다. left는 왼쪽(또는 fromRight면 오른쪽 끝에서 너비) 기준.</summary>
        private static void Place(RectTransform rt, float left, float top, float right, float height, bool fromRight = false)
        {
            rt.anchorMin = new Vector2(fromRight ? 1f : 0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(left, -top - height);
            rt.offsetMax = new Vector2(right, -top);
        }
    }
}
