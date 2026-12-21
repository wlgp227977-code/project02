using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 파티 한 칸(1~4열). 용병의 얼굴·이름·분류를 보여 주고, 분류의 범위 밖 열이면 경고를 띄운다.
    /// 범위 밖에 서는 것은 허용되며 스킬 사용만 제한된다 (기획서 2.3).
    /// </summary>
    public class PartySlotView : MonoBehaviour
    {
        [SerializeField] private int rank;
        [SerializeField] private Image background;
        [SerializeField] private Button button;
        [SerializeField] private RectTransform faceArea;
        [SerializeField] private TMP_Text rankText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text roleText;
        [SerializeField] private TMP_Text warningText;
        [SerializeField] private TMP_Text emptyText;

        private static readonly Color EmptyColor = new Color(0.14f, 0.11f, 0.10f);
        private static readonly Color FilledColor = new Color(0.22f, 0.16f, 0.13f);
        private static readonly Color SelectedColor = new Color(0.36f, 0.25f, 0.17f);
        private static readonly Color HoverColor = new Color(0.45f, 0.33f, 0.18f);

        private RectTransform _face;
        private string _shownId;
        private bool _selected;
        private bool _hovered;

        public int Rank => rank;
        public Button Button => button;
        public string AdventurerId => _shownId;

        private void Awake()
        {
            // 임시 도형 스프라이트는 실행 중에만 만들어지므로 여기서 붙인다.
            background.sprite = PlaceholderSprites.Rounded;
            background.type = Image.Type.Sliced;
        }

        public void Show(AdventurerData adventurer, bool selected)
        {
            _selected = selected;
            rankText.text = $"Rank {rank}";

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

            var drag = GetComponent<CampDragItem>();
            if (drag != null) drag.AdventurerId = id;

            emptyText.gameObject.SetActive(adventurer == null);
            nameText.gameObject.SetActive(adventurer != null);
            roleText.gameObject.SetActive(adventurer != null);
            warningText.gameObject.SetActive(false);

            if (adventurer != null)
            {
                var role = JobCatalog.GetRole(adventurer.displayIdentity.job);
                var (first, last) = JobCatalog.GetPreferredRanks(role);
                nameText.text = adventurer.displayIdentity.name;
                roleText.text = adventurer.condition == AdventurerCondition.Injured
                    ? $"{JobCatalog.Label(role)} · <color=#EE7361>Injured</color>"
                    : JobCatalog.Label(role);
                warningText.gameObject.SetActive(rank < first || rank > last);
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
            background.color = _hovered ? HoverColor
                : _selected ? SelectedColor
                : _shownId != null ? FilledColor
                : EmptyColor;
        }
    }
}
