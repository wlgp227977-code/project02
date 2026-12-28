using TMPro;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>전투에서 스킬 버튼을 가리키는 동안 조작 칸 위에 나오는 자세한 설명. 뒤의 대상을 누를 수 있게 클릭은 받지 않는다.</summary>
    public class SkillTooltip : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text detailText;

        public void Show(string title, string detail)
        {
            nameText.text = title;
            detailText.text = detail;
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
