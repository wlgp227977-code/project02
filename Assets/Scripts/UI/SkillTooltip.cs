using TMPro;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>조작 칸 위에 반투명하게 나오는 설명. 가리킨 스킬의 수치나 고른 보급품, 조사할 물건을 알려 준다. 뒤의 대상을 누를 수 있게 클릭은 받지 않는다.</summary>
    public class SkillTooltip : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text detailText;

        /// <param name="title">비어 있으면 제목 줄 없이 보여 준다.</param>
        public void Show(string title, string detail)
        {
            nameText.gameObject.SetActive(title.Length > 0);
            nameText.text = title;
            detailText.text = detail;
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
