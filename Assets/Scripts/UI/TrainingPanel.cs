using System;
using System.Collections.Generic;
using NotMyCompanion.Combat;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 훈련소 창. 용병 목록에서 끌어다 놓은 용병의 스킬마다 강화 노드가 한 줄로 이어지고, 다음 노드를 누르면 골드를 내고 강화한다.
    /// 가리키거나 누른 스킬의 설명과, 다음 단계에서 바뀌는 수치를 왼쪽에 보여 준다. 용병 고르기와 강화는 CampView가 처리한다.
    /// </summary>
    public class TrainingPanel : CampWindow
    {
        [Tooltip("용병을 끌어다 놓는 칸. 고른 용병의 얼굴이 들어간다.")]
        [SerializeField] private RectTransform faceArea;
        [Tooltip("칸이 비었을 때의 무늬")]
        [SerializeField] private GameObject emptyMark;
        [Tooltip("용병을 끄는 동안 칸을 밝히는 덮개")]
        [SerializeField] private Image dropHint;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text jobText;

        [Header("스킬: 위에서부터 순서대로")]
        [SerializeField] private Button[] skillButtons = new Button[0];
        [SerializeField] private TMP_Text[] skillLabels = new TMP_Text[0];
        [Tooltip("다음 노드 아래에 놓이는 비용")]
        [SerializeField] private TMP_Text[] costTexts = new TMP_Text[0];

        [Header("노드: 첫 스킬의 1단계부터 차례로")]
        [SerializeField] private Button[] nodes = new Button[0];
        [Tooltip("노드 가운데의 무늬")]
        [SerializeField] private Image[] nodeMarks = new Image[0];
        [Tooltip("노드의 왼쪽에 이어지는 선")]
        [SerializeField] private Image[] nodeLinks = new Image[0];

        [Header("설명")]
        [SerializeField] private TMP_Text skillNameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text detailText;

        private static readonly Color DropColor = new Color(0.85f, 0.66f, 0.25f, 0.15f);
        private static readonly Color HoveredDropColor = new Color(0.85f, 0.66f, 0.25f, 0.45f);
        private static readonly Color SkillColor = new Color(0.30f, 0.22f, 0.17f);
        private static readonly Color SelectedSkillColor = new Color(0.55f, 0.36f, 0.16f);
        private static readonly Color OwnedColor = new Color(0.48f, 0.32f, 0.12f);
        private static readonly Color OwnedMarkColor = new Color(1f, 0.82f, 0.40f);
        private static readonly Color NextColor = new Color(0.30f, 0.24f, 0.20f);
        private static readonly Color NextMarkColor = new Color(0.86f, 0.82f, 0.74f);
        private static readonly Color LockedColor = new Color(0.12f, 0.09f, 0.08f);
        private static readonly Color LockedMarkColor = new Color(0.25f, 0.20f, 0.17f);
        private static readonly Color LockedLinkColor = new Color(0.25f, 0.20f, 0.17f);
        private static readonly Color CostColor = new Color(0.98f, 0.84f, 0.56f);
        private static readonly Color TooExpensiveColor = new Color(0.93f, 0.45f, 0.38f);

        private GameState _state;
        private AdventurerData _trainee;
        private RectTransform _face;
        private int _shown;

        /// <summary>다음 노드를 눌렀다. 강화할 스킬의 ID를 알린다.</summary>
        public event Action<string> UpgradeClicked;

        private void Awake()
        {
            for (var i = 0; i < skillButtons.Length; i++)
            {
                var skill = i;
                skillButtons[i].onClick.AddListener(() => ShowSkill(skill));
                skillButtons[i].gameObject.AddComponent<PointerHover>().Changed += entered => OnHover(skill, entered);
            }

            for (var i = 0; i < nodes.Length; i++)
            {
                var skill = i / GameRules.MaxSkillUpgrades;
                nodes[i].onClick.AddListener(() => UpgradeClicked?.Invoke(_trainee.Skills[skill].Info.Id));
                nodes[i].gameObject.AddComponent<PointerHover>().Changed += entered => OnHover(skill, entered);
            }
        }

        /// <param name="trainee">고른 용병. 없으면 null.</param>
        public void Show(GameState state, AdventurerData trainee)
        {
            if (trainee?.id != _trainee?.id || _face == null) ShowFace(trainee);
            _state = state;
            _trainee = trainee;
            emptyMark.SetActive(trainee == null);
            nameText.text = trainee == null ? "" : trainee.displayIdentity.NameText;
            jobText.text = trainee == null ? "" : $"{trainee.displayIdentity.JobText} · {JobCatalog.Label(trainee.Role)}";
            if (trainee == null) DrawEmpty();
            else Redraw();
        }

        /// <param name="visible">용병을 끌고 있는지.</param>
        /// <param name="hovered">끌던 용병이 창 위에 있는지.</param>
        public void SetDropHint(bool visible, bool hovered)
        {
            dropHint.gameObject.SetActive(visible);
            dropHint.color = hovered ? HoveredDropColor : DropColor;
        }

        private void ShowFace(AdventurerData trainee)
        {
            if (_face != null) Destroy(_face.gameObject);
            _face = null;
            _shown = 0;
            if (trainee == null) return;
            _face = FaceThumbnail.CreateArmored(faceArea, faceArea.rect.height, trainee.displayIdentity.job);
            _face.anchorMin = _face.anchorMax = new Vector2(0.5f, 0.5f);
        }

        private void OnHover(int skill, bool entered)
        {
            // 벗어나도 마지막에 본 설명을 남겨, 노드 사이를 옮겨 다닐 때 깜빡이지 않게 한다.
            if (entered) ShowSkill(skill);
        }

        private void ShowSkill(int skill)
        {
            _shown = skill;
            Redraw();
        }

        private void Redraw()
        {
            if (_trainee == null) return;
            var skills = _trainee.Skills;
            for (var i = 0; i < skillButtons.Length; i++)
            {
                var hasSkill = i < skills.Count;
                skillButtons[i].gameObject.SetActive(hasSkill);
                costTexts[i].gameObject.SetActive(false);
                for (var step = 0; step < GameRules.MaxSkillUpgrades; step++)
                    nodes[i * GameRules.MaxSkillUpgrades + step].gameObject.SetActive(hasSkill);
                for (var step = 0; step < GameRules.MaxSkillUpgrades; step++)
                    nodeLinks[i * GameRules.MaxSkillUpgrades + step].gameObject.SetActive(hasSkill);
                if (hasSkill) DrawRow(i, skills[i]);
            }

            if (_shown < skills.Count) DrawDetail(skills[_shown]);
        }

        /// <summary>고른 용병이 없다. 이름 없는 스킬과 잠긴 노드만 보여 준다.</summary>
        private void DrawEmpty()
        {
            skillNameText.text = levelText.text = detailText.text = "";
            for (var i = 0; i < skillButtons.Length; i++)
            {
                skillButtons[i].gameObject.SetActive(true);
                skillButtons[i].image.color = LockedColor;
                skillLabels[i].text = "";
                costTexts[i].gameObject.SetActive(false);
            }

            for (var i = 0; i < nodes.Length; i++)
            {
                nodes[i].gameObject.SetActive(true);
                nodeLinks[i].gameObject.SetActive(true);
                nodes[i].interactable = false;
                nodes[i].image.color = LockedColor;
                nodeMarks[i].color = LockedMarkColor;
                nodeLinks[i].color = LockedLinkColor;
            }
        }

        private void DrawRow(int row, CombatSkill skill)
        {
            skillLabels[row].text = skill.Info.Name;
            skillButtons[row].image.color = row == _shown ? SelectedSkillColor : SkillColor;
            for (var step = 0; step < GameRules.MaxSkillUpgrades; step++)
            {
                var index = row * GameRules.MaxSkillUpgrades + step;
                var owned = step < skill.Upgrades;
                var isNext = step == skill.Upgrades;
                nodes[index].image.color = owned ? OwnedColor : isNext ? NextColor : LockedColor;
                nodeMarks[index].color = owned ? OwnedMarkColor : isNext ? NextMarkColor : LockedMarkColor;
                nodeLinks[index].color = owned ? OwnedMarkColor : LockedLinkColor;
                nodes[index].interactable = isNext && _state.CanUpgradeSkill(_trainee, skill.Info.Id);
                if (!isNext) continue;

                var cost = GameRules.SkillUpgradeCost(skill.Upgrades);
                costTexts[row].gameObject.SetActive(true);
                costTexts[row].text = GameText.Get("camp.infirmary.upgrade_cost", ("cost", cost));
                costTexts[row].color = _state.gold >= cost ? CostColor : TooExpensiveColor;
                var place = costTexts[row].rectTransform;
                place.anchoredPosition = new Vector2(((RectTransform)nodes[index].transform).anchoredPosition.x, place.anchoredPosition.y);
            }
        }

        private void DrawDetail(CombatSkill skill)
        {
            var isMax = skill.Upgrades >= GameRules.MaxSkillUpgrades;
            skillNameText.text = skill.Info.Name;
            levelText.text = isMax ? GameText.Get("camp.training.max")
                : GameText.Get("camp.training.level", ("level", skill.Upgrades), ("max", GameRules.MaxSkillUpgrades));
            detailText.text = SkillDetailText.BuildUpgrade(skill, isMax ? null : skill.WithUpgrades(skill.Upgrades + 1),
                JobCombatCatalog.GetStats(_trainee.displayIdentity.job));
        }
    }
}
