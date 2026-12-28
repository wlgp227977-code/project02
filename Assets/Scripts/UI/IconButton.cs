using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 글 없이 아이콘만 있는 버튼. 마우스로 가리키거나 키보드로 고르면 외곽선이 빛나고 위에 이름이 나타난다.
    /// 외곽선은 아이콘의 윤곽대로 미리 만들어 뒤에 깔아 둔 것이다 (BuildingOutlineBaker).
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class IconButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        private const float FadeDuration = 0.12f;

        [Tooltip("외곽선과 이름")]
        [SerializeField] private CanvasGroup highlight;

        private bool _isHovered;
        private bool _isSelected;

        private void OnEnable() => highlight.alpha = 0f;

        private void OnDisable()
        {
            _isHovered = _isSelected = false;
            highlight.alpha = 0f;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            // 용병을 끌고 지나가는 중에는 놓을 수 있는 곳처럼 보이지 않게 한다.
            if (eventData.dragging) return;
            _isHovered = true;
            Redraw();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            Redraw();
        }

        /// <summary>마우스로 눌러 선택된 것은 마우스가 떠나면 꺼지도록 치지 않는다.</summary>
        public void OnSelect(BaseEventData eventData)
        {
            _isSelected = !(eventData is PointerEventData);
            Redraw();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _isSelected = false;
            Redraw();
        }

        private void Redraw()
        {
            if (!isActiveAndEnabled) return;
            StopAllCoroutines();
            StartCoroutine(Fade(_isHovered || _isSelected ? 1f : 0f));
        }

        private IEnumerator Fade(float to) => UiTween.Fade(highlight, to, FadeDuration);
    }
}
