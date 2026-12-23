using System;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>치료소 한 칸. 들어온 용병의 얼굴·이름·체력을 보여 준다. 업그레이드 전의 칸은 닫혀 있다.</summary>
    public class InfirmarySlotView : MonoBehaviour
    {
        [Tooltip("칸 번호 (1부터)")]
        [SerializeField] private int slot;
        [SerializeField] private Image background;
        [SerializeField] private Button button;
        [SerializeField] private RectTransform faceArea;
        [SerializeField] private TMP_Text nameText;
        [FormerlySerializedAs("conditionText")]
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private TMP_Text emptyText;

        private static readonly Color EmptyColor = new Color(0.14f, 0.11f, 0.10f);
        private static readonly Color LockedColor = new Color(0.07f, 0.06f, 0.06f);
        private static readonly Color FilledColor = new Color(0.22f, 0.16f, 0.13f);
        private static readonly Color SelectedColor = new Color(0.36f, 0.25f, 0.17f);
        private static readonly Color HoverColor = new Color(0.45f, 0.33f, 0.18f);

        private static readonly Color RemoveColor = new Color(0.62f, 0.18f, 0.16f);
        private static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);

        private RectTransform _face;
        private GameObject _removeButton;
        private string _shownId;
        private bool _selected;
        private bool _hovered;
        private bool _unlocked;

        public int Slot => slot;
        public Button Button => button;
        public string AdventurerId => _shownId;

        /// <summary>칸 가운데의 빼기 버튼을 눌렀다.</summary>
        public event Action RemoveClicked;

        private void Awake()
        {
            // 임시 도형 스프라이트는 실행 중에만 만들어지므로 여기서 붙인다.
            background.sprite = PlaceholderSprites.Rounded;
            background.type = Image.Type.Sliced;
        }

        /// <param name="showRemove">칸 가운데에 치료소에서 빼는 버튼을 보여 줄지.</param>
        public void Show(AdventurerData adventurer, bool selected, bool unlocked, bool showRemove)
        {
            _unlocked = unlocked;
            _selected = selected;

            var id = adventurer?.id;
            if (id != _shownId)
            {
                if (_face != null) Destroy(_face.gameObject);
                _face = null;
                if (adventurer != null)
                {
                    _face = FaceThumbnail.CreateArmored(faceArea, faceArea.rect.height, adventurer.displayIdentity.job);
                    _face.anchorMin = _face.anchorMax = new Vector2(0.5f, 0.5f);
                }
                _shownId = id;
            }

            GetComponent<CampDragItem>().AdventurerId = id;

            emptyText.gameObject.SetActive(adventurer == null);
            emptyText.text = GameText.Get(unlocked ? "camp.infirmary.empty" : "camp.infirmary.locked");
            nameText.gameObject.SetActive(adventurer != null && !showRemove); // 버튼에 반쯤 가려지므로 숨긴다.
            healthText.gameObject.SetActive(adventurer != null);
            if (adventurer != null)
            {
                nameText.text = adventurer.displayIdentity.name;
                healthText.text = RosterRow.HealthText(adventurer);
                // 탐험을 한 번 다녀오면 회복할 양을 미리 보여 준다.
                if (adventurer.InfirmaryHealAmount > 0)
                    healthText.text += $"  <color=#9ED18C>{GameText.Get("camp.infirmary.heal_after_trip", ("amount", adventurer.InfirmaryHealAmount))}</color>";
            }

            ShowRemoveButton(adventurer != null && showRemove);
            ApplyColor();
        }

        private void ShowRemoveButton(bool visible)
        {
            if (visible && _removeButton == null) _removeButton = CreateRemoveButton();
            if (_removeButton == null) return;
            _removeButton.SetActive(visible);
            _removeButton.transform.SetAsLastSibling();
        }

        private GameObject CreateRemoveButton()
        {
            var go = new GameObject("RemoveButton", typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false); // 칸 한가운데
            rect.sizeDelta = new Vector2(180f, 72f);
            var image = go.GetComponent<Image>();
            image.sprite = PlaceholderSprites.Rounded;
            image.type = Image.Type.Sliced;
            image.color = RemoveColor;
            var removeButton = go.GetComponent<Button>();
            removeButton.targetGraphic = image;
            removeButton.onClick.AddListener(() => RemoveClicked?.Invoke());

            var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(rect, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.text = GameText.Get("camp.infirmary.remove");
            label.fontSize = 36f;
            label.fontStyle = FontStyles.Bold;
            label.color = LightText;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return go;
        }

        public void SetHovered(bool hovered)
        {
            _hovered = hovered;
            ApplyColor();
        }

        private void ApplyColor()
        {
            background.color = !_unlocked ? LockedColor
                : _hovered ? HoverColor
                : _selected ? SelectedColor
                : _shownId != null ? FilledColor
                : EmptyColor;
        }
    }
}
