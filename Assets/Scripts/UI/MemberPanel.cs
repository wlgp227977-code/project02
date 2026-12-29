using NotMyCompanion.Combat;
using NotMyCompanion.Core;
using TMPro;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>탐험 화면 왼쪽 아래에서 용병 한 명의 얼굴, 이름, 능력치를 보여 준다. 장착 아이템 칸은 아이템이 생길 때까지 비어 있다.</summary>
    public class MemberPanel : MonoBehaviour
    {
        [SerializeField] private RectTransform faceArea;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text jobText;
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private TMP_Text stressText;
        [Tooltip("속도, 공격력, 회피, 치명타, 방어율, 기절 저항 순서")]
        [SerializeField] private TMP_Text[] statTexts = new TMP_Text[0];

        private RectTransform _face;
        private (string job, bool isRevealed) _faceOf;

        /// <param name="health">보여 줄 체력. 방에서는 전투용 값(CombatUnit)이 보유 용병보다 늦으므로 따로 받는다.</param>
        /// <param name="stress">보여 줄 스트레스.</param>
        public void Show(CombatUnit unit, int health, int stress)
        {
            var identity = unit.Adventurer.displayIdentity;
            ShowFace(identity.job, unit.IsRevealed);
            nameText.text = unit.Name;
            jobText.text = unit.IsRevealed ? GameText.Get("battle.unit.doppelganger") : identity.JobText;
            healthText.text = $"{health}/{unit.MaxHealth}";
            stressText.text = $"{stress}/{GameRules.MaxStress}";

            var stats = unit.Stats;
            statTexts[0].text = stats.Speed.ToString();
            statTexts[1].text = $"{stats.MinAttack}-{stats.MaxAttack}";
            statTexts[2].text = $"{stats.Dodge}%";
            statTexts[3].text = $"{stats.Critical}%";
            statTexts[4].text = $"{stats.Protection}%";
            statTexts[5].text = $"{stats.StunResistance}%";
        }

        private void ShowFace(string job, bool isRevealed)
        {
            if (_face != null && _faceOf == (job, isRevealed)) return;
            if (_face != null) Destroy(_face.gameObject);
            _faceOf = (job, isRevealed);
            var size = faceArea.rect.height;
            _face = isRevealed ? FaceThumbnail.CreateMonster(faceArea, size) : FaceThumbnail.CreateArmored(faceArea, size, job);
        }
    }
}
