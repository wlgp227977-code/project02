using System;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 파티 한 칸(1~4열). 용병의 얼굴·이름·분류를 보여 주고, 분류의 범위 밖 열이면 경고를 띄운다.
    /// 칸을 누르면 세부창과 빼기 버튼이 칸 위에 나온다.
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
        private static readonly Color HoverColor = new Color(0.45f, 0.33f, 0.18f);

        private RectTransform _face;
        private GameObject _detailsButton;
        private GameObject _removeButton;
        private string _shownId;
        private bool _hovered;

        public int Rank => rank;
        public Button Button => button;
        public string AdventurerId => _shownId;

        /// <summary>칸 위의 세부창 버튼을 눌렀다.</summary>
        public event Action DetailsClicked;

        /// <summary>칸 위의 빼기 버튼을 눌렀다.</summary>
        public event Action RemoveClicked;

        private void Awake()
        {
            // 임시 도형 스프라이트는 실행 중에만 만들어지므로 여기서 붙인다.
            background.sprite = PlaceholderSprites.Rounded;
            background.type = Image.Type.Sliced;
        }

        /// <param name="showButtons">칸 위에 세부창과 빼기 버튼을 보여 줄지.</param>
        public void Show(AdventurerData adventurer, bool showButtons)
        {
            rankText.text = GameText.Get("common.rank", ("rank", rank));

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
            // 이름과 분류는 버튼에 가려지므로 숨긴다.
            nameText.gameObject.SetActive(adventurer != null && !showButtons);
            roleText.gameObject.SetActive(adventurer != null && !showButtons);
            warningText.gameObject.SetActive(false);

            if (adventurer != null)
            {
                var role = JobCatalog.GetRole(adventurer.displayIdentity.job);
                var (first, last) = JobCatalog.GetPreferredRanks(role);
                nameText.text = adventurer.displayIdentity.NameText;
                roleText.text = JobCatalog.Label(role);
                warningText.gameObject.SetActive(rank < first || rank > last);
            }

            ShowButtons(adventurer != null && showButtons);
            ApplyColor();
        }

        private void ShowButtons(bool visible)
        {
            if (visible && _detailsButton == null)
            {
                var size = new Vector2(190f, 56f);
                _detailsButton = SlotButton.Create("DetailsButton", transform, GameText.Get("camp.party.details"), SlotButton.NormalColor,
                    new Vector2(0f, 20f), size, 30f, () => DetailsClicked?.Invoke());
                _removeButton = SlotButton.Create("RemoveButton", transform, GameText.Get("camp.infirmary.remove"), SlotButton.RemoveColor,
                    new Vector2(0f, -46f), size, 30f, () => RemoveClicked?.Invoke());
            }

            if (_detailsButton == null) return;
            SlotButton.SetLabel(_detailsButton, GameText.Get("camp.party.details")); // 만든 뒤에 언어가 바뀌었을 수 있다.
            SlotButton.SetLabel(_removeButton, GameText.Get("camp.infirmary.remove"));
            _detailsButton.SetActive(visible);
            _removeButton.SetActive(visible);
        }

        public void SetHovered(bool hovered)
        {
            _hovered = hovered;
            ApplyColor();
        }

        private void ApplyColor()
        {
            background.color = _hovered ? HoverColor
                : _shownId != null ? FilledColor
                : EmptyColor;
        }
    }
}
