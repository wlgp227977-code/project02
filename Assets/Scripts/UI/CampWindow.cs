using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>캠프 아래쪽 바의 아이콘 버튼이나 건물을 눌러 여닫는 창.</summary>
    public class CampWindow : MonoBehaviour
    {
        [SerializeField] private Button closeButton;

        public Button CloseButton => closeButton;
        public bool IsOpen => gameObject.activeSelf;

        public virtual void SetOpen(bool open) => gameObject.SetActive(open);

        private void OnEnable() => CampPanelFit.Fit((RectTransform)transform);
    }
}
