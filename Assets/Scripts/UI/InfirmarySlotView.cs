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

        private RectTransform _face;
        private string _shownId;
        private bool _selected;
        private bool _hovered;
        private bool _unlocked;

        public int Slot => slot;
        public Button Button => button;
        public string AdventurerId => _shownId;

        private void Awake()
        {
            // 임시 도형 스프라이트는 실행 중에만 만들어지므로 여기서 붙인다.
            background.sprite = PlaceholderSprites.Rounded;
            background.type = Image.Type.Sliced;
        }

        public void Show(AdventurerData adventurer, bool selected, bool unlocked)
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
            emptyText.text = unlocked ? "Empty" : "Locked";
            nameText.gameObject.SetActive(adventurer != null);
            healthText.gameObject.SetActive(adventurer != null);
            if (adventurer != null)
            {
                nameText.text = adventurer.displayIdentity.name;
                healthText.text = RosterRow.HealthText(adventurer);
                // 탐험을 한 번 다녀오면 회복할 양을 미리 보여 준다.
                if (adventurer.InfirmaryHealAmount > 0)
                    healthText.text += $"  <color=#9ED18C>+{adventurer.InfirmaryHealAmount} after trip</color>";
            }

            ApplyColor();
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
