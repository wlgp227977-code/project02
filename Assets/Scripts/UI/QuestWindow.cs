using NotMyCompanion.Core;
using TMPro;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>할 일 창. 지금 할 일을 한 줄에 하나씩 보여 준다 (QuestLog).</summary>
    public class QuestWindow : CampWindow
    {
        [Tooltip("위에서부터 QuestLog.MaxQuests개")]
        [SerializeField] private GameObject[] rows = new GameObject[0];
        [SerializeField] private TMP_Text[] labels = new TMP_Text[0];
        [Tooltip("진행도 (예: 2 / 4)")]
        [SerializeField] private TMP_Text[] progress = new TMP_Text[0];

        public void Show(GameState state)
        {
            var quests = QuestLog.Current(state);
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i].SetActive(i < quests.Count);
                if (i >= quests.Count) continue;
                var quest = quests[i];
                labels[i].text = GameText.Get(quest.key, ("count", quest.count));
                progress[i].text = quest.goal > 0 ? $"{quest.current} / {quest.goal}" : "";
            }
        }
    }
}
