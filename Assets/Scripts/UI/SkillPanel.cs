using System.Collections.Generic;
using NotMyCompanion.Combat;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>용병 상세 창의 스킬 4칸. 칸을 누르면 아래에 그 스킬의 설명과 수치를 보여 준다. 스킬 그림이 생기기 전까지는 칸에 이름을 쓴다.</summary>
    public class SkillPanel : MonoBehaviour
    {
        [Tooltip("왼쪽부터 순서대로")]
        [SerializeField] private Button[] slots = new Button[0];
        [SerializeField] private TMP_Text[] slotLabels = new TMP_Text[0];
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;

        private const int None = -1;

        private static readonly Color SlotColor = new Color(0.30f, 0.22f, 0.17f);
        private static readonly Color SelectedColor = new Color(0.55f, 0.36f, 0.16f);
        private static readonly Color EmptyColor = new Color(0.14f, 0.11f, 0.10f);

        private IReadOnlyList<CombatSkill> _skills = new CombatSkill[0];
        private CombatStats _stats;
        private string _shownId;
        private int _selected = None;

        private void Awake()
        {
            for (var i = 0; i < slots.Length; i++)
            {
                var index = i;
                slots[i].onClick.AddListener(() => Select(index));
            }
        }

        /// <summary>용병의 스킬을 보여 준다. 같은 용병을 다시 그릴 때는 골라 둔 스킬을 유지한다.</summary>
        public void Show(AdventurerData adventurer)
        {
            if (adventurer.id != _shownId) _selected = None;
            _shownId = adventurer.id;
            var job = adventurer.displayIdentity.job;
            _skills = JobCombatCatalog.GetSkills(job);
            _stats = JobCombatCatalog.GetStats(job);
            Redraw();
        }

        private void Select(int index)
        {
            _selected = index;
            Redraw();
        }

        private void Redraw()
        {
            for (var i = 0; i < slots.Length; i++)
            {
                var hasSkill = i < _skills.Count;
                slots[i].interactable = hasSkill;
                slots[i].image.color = !hasSkill ? EmptyColor : i == _selected ? SelectedColor : SlotColor;
                slotLabels[i].text = hasSkill ? _skills[i].Info.Name : "-";
            }

            var skill = _selected != None && _selected < _skills.Count ? _skills[_selected] : null;
            nameText.text = skill?.Info.Name ?? "";
            descriptionText.text = skill != null ? SkillDetailText.Build(skill, _stats)
                : GameText.Get(_skills.Count > 0 ? "camp.skills.select" : "camp.skills.none");
        }
    }
}
