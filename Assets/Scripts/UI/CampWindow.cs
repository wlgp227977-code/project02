using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>캠프 아래쪽 바의 아이콘 버튼이나 건물을 눌러 여닫는 창. 인벤토리, 훈련소, 대장간, 상점은 아직 기능이 없어 빈칸만 있는 이 창을 그대로 쓴다.</summary>
    public class CampWindow : MonoBehaviour
    {
        [SerializeField] private Button closeButton;

        public Button CloseButton => closeButton;
        public bool IsOpen => gameObject.activeSelf;

        public void SetOpen(bool open) => gameObject.SetActive(open);

        private void OnEnable() => CampPanelFit.Fit((RectTransform)transform);
    }
}
