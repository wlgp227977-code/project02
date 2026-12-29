using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>한 자리를 번갈아 쓰는 화면들의 탭.</summary>
    public class PanelTabs : MonoBehaviour
    {
        [SerializeField] private Button[] tabs = new Button[0];
        [Tooltip("탭과 같은 순서")]
        [SerializeField] private GameObject[] pages = new GameObject[0];

        private static readonly Color OpenColor = new Color(0.40f, 0.30f, 0.21f);
        private static readonly Color ClosedColor = new Color(0.15f, 0.11f, 0.10f);

        private void Awake()
        {
            for (var i = 0; i < tabs.Length; i++)
            {
                var index = i;
                tabs[i].onClick.AddListener(() => Open(index));
            }
        }

        public void Open(int index)
        {
            for (var i = 0; i < pages.Length; i++)
            {
                pages[i].SetActive(i == index);
                tabs[i].image.color = i == index ? OpenColor : ClosedColor;
            }
        }
    }
}
