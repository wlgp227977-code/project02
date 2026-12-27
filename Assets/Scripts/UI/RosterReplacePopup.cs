using System;
using System.Collections.Generic;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 보유 용병이 가득 찼을 때 고용하면 뜨는 창. 내보낼 용병을 골라 확인하면 그 용병과 교체해 고용한다.
    /// </summary>
    public class RosterReplacePopup : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private RectTransform listContent;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;

        private const float RowHeight = 104f;

        private static readonly Color RowColor = new Color(0.20f, 0.15f, 0.13f);
        private static readonly Color RowSelectedColor = new Color(0.50f, 0.22f, 0.17f);
        private static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);
        private static readonly Color DimText = new Color(0.75f, 0.69f, 0.60f);

        private readonly List<(AdventurerData adventurer, Image background)> _rows = new List<(AdventurerData, Image)>();
        private IdentityInfo _applicant;
        private IReadOnlyList<AdventurerData> _roster;
        private AdventurerData _selected;
        private Action<AdventurerData> _onConfirm;

        public bool IsOpen => gameObject.activeSelf;

        private void Awake()
        {
            confirmButton.onClick.AddListener(Confirm);
            cancelButton.onClick.AddListener(Close);
        }

        private void OnEnable() => GameSettings.LanguageChanged += Redraw;

        private void OnDisable() => GameSettings.LanguageChanged -= Redraw;

        public void Open(IdentityInfo applicant, IReadOnlyList<AdventurerData> roster, Action<AdventurerData> onConfirm)
        {
            _onConfirm = onConfirm;
            _applicant = applicant;
            _roster = roster;
            _selected = null;
            Redraw();
            gameObject.SetActive(true);
            // 키보드(Enter)로 뒤에 가려진 버튼이 눌리지 않도록 선택을 비운다.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void Redraw()
        {
            titleText.text = GameText.Get("recruit.replace.title", ("count", _roster.Count))
                + $"\n<size=80%>{GameText.Get("recruit.replace.hint", ("name", _applicant.NameText))}</size>";

            foreach (var row in _rows) Destroy(row.background.gameObject);
            _rows.Clear();
            foreach (var adventurer in _roster)
                _rows.Add((adventurer, CreateRow(adventurer)));
            Select(_selected);
        }

        public void Close()
        {
            gameObject.SetActive(false);
            _onConfirm = null;
        }

        private void Confirm()
        {
            if (_selected == null) return;
            var onConfirm = _onConfirm;
            var selected = _selected;
            Close();
            onConfirm?.Invoke(selected);
        }

        private void Select(AdventurerData adventurer)
        {
            _selected = adventurer;
            foreach (var (a, background) in _rows)
                background.color = a == adventurer ? RowSelectedColor : RowColor;
            confirmButton.interactable = adventurer != null;
        }

        private Image CreateRow(AdventurerData adventurer)
        {
            var row = new GameObject("Row_" + adventurer.displayIdentity.name, typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(listContent, false);
            var layout = row.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = RowHeight;
            layout.minHeight = RowHeight;

            var background = row.gameObject.AddComponent<Image>();
            background.sprite = PlaceholderSprites.Rounded;
            background.type = Image.Type.Sliced;
            background.color = RowColor;
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(() => Select(adventurer));

            var face = FaceThumbnail.CreateArmored(row, 86f, adventurer.displayIdentity.job);
            face.anchorMin = face.anchorMax = new Vector2(0f, 0.5f);
            face.pivot = new Vector2(0f, 0.5f);
            face.anchoredPosition = new Vector2(10f, 0f);

            var role = JobCatalog.GetRole(adventurer.displayIdentity.job);
            var place = RosterRow.PlaceText(adventurer);
            Label(row, adventurer.displayIdentity.NameText, 30, LightText, FontStyles.Bold, 12f, 46f);
            Label(row, $"{adventurer.displayIdentity.JobText} · {JobCatalog.Label(role)} · {place} · {RosterRow.HealthText(adventurer)}", 24, DimText, FontStyles.Normal, 58f, 36f);

            return background;
        }

        private static void Label(RectTransform row, string text, float size, Color color, FontStyles style, float top, float height)
        {
            var rt = new GameObject("Label", typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(row, false);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(112f, -top - height);
            rt.offsetMax = new Vector2(-16f, -top);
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
