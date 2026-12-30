using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Combat;
using NotMyCompanion.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>전투 중에 지도 자리에 나오는 적 한 명의 세부정보: 그림, 능력치, 상태 이상 저항, 걸린 효과. 누구를 보여 줄지는 BattleView가 정한다.</summary>
    public class EnemyPanel : MonoBehaviour
    {
        // PanelTabs에 연결된 순서
        private const int MapPage = 0;
        private const int EnemyPage = 2;

        [Tooltip("지도, 인벤토리, 적 정보 순서")]
        [SerializeField] private PanelTabs tabs;
        [Tooltip("전투 중에는 감춘다")]
        [SerializeField] private GameObject mapTab;
        [Tooltip("지도 탭과 같은 자리. 전투 중에만 보인다")]
        [SerializeField] private GameObject enemyTab;

        [Tooltip("적의 그림이 들어가는 곳. 비워 둔다")]
        [SerializeField] private RectTransform pictureArea;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text rankText;
        [Tooltip("체력, 공격력, 속도, 회피, 치명타, 방어율, 기절 저항, 출혈 저항, 독 저항 순서")]
        [SerializeField] private TMP_Text[] statTexts = new TMP_Text[0];
        [SerializeField] private TMP_Text effectsText;

        private CombatUnit _unit;
        private int _health;
        private int _firstRank;
        private IReadOnlyList<CombatStatus> _statuses;

        private GameObject _picture;
        private CombatUnit _pictureOf;

        private void OnEnable()
        {
            GameSettings.LanguageChanged += Redraw;
            Redraw();
        }

        private void OnDisable() => GameSettings.LanguageChanged -= Redraw;

        /// <summary>전투가 시작되면 지도 탭을 적 정보 탭으로 바꿔 펴고, 끝나면 되돌린다. 인벤토리를 보면서 끝났으면 인벤토리를 그대로 둔다.</summary>
        public void SetInBattle(bool inBattle)
        {
            mapTab.SetActive(!inBattle);
            enemyTab.SetActive(inBattle);
            if (inBattle) Open();
            else if (tabs.Current == EnemyPage) tabs.Open(MapPage);
        }

        /// <summary>인벤토리를 보고 있었어도 적 정보를 편다.</summary>
        public void Open() => tabs.Open(EnemyPage);

        /// <param name="health">보여 줄 체력. 연출 중에는 전투용 값(CombatUnit)이 화면보다 앞서 있으므로 따로 받는다.</param>
        /// <param name="firstRank">화면에서 서 있는 맨 앞 열.</param>
        /// <param name="statuses">화면에 보이는 효과.</param>
        public void Show(CombatUnit unit, int health, int firstRank, IReadOnlyList<CombatStatus> statuses)
        {
            _unit = unit;
            _health = health;
            _firstRank = firstRank;
            _statuses = statuses;
            Redraw();
        }

        private void Redraw()
        {
            if (_unit == null) return;
            ShowPicture();
            nameText.text = _unit.Name;
            var rank = _unit.Size == 1 ? GameText.Get("common.rank", ("rank", _firstRank))
                : GameText.Get("battle.enemy.ranks", ("first", _firstRank), ("last", _firstRank + _unit.Size - 1));
            rankText.text = _unit.IsBoss ? $"{GameText.Get("stage.boss")} · {rank}"
                : _unit.IsRevealed ? $"{GameText.Get("battle.unit.doppelganger")} · {rank}" : rank;

            var stats = _unit.Stats;
            statTexts[0].text = $"{_health}/{_unit.MaxHealth}";
            statTexts[1].text = $"{stats.AttackRange.min}-{stats.AttackRange.max}";
            statTexts[2].text = stats.Speed.ToString();
            statTexts[3].text = $"{stats.Dodge}%";
            statTexts[4].text = $"{stats.Critical}%";
            statTexts[5].text = $"{stats.Protection}%";
            // 무덤에는 어떤 효과도 걸리지 않는다. 출혈은 면역이거나 아니거나이고, 독을 막는 적은 없다.
            statTexts[6].text = Resistance(_unit.IsGrave ? 100 : stats.StunResistance);
            statTexts[7].text = Resistance(_unit.IsGrave || stats.IsBleedingImmune ? 100 : 0);
            statTexts[8].text = Resistance(_unit.IsGrave ? 100 : 0);

            effectsText.text = _statuses.Count == 0 ? GameText.Get("battle.enemy.no_effects")
                : string.Join("   ", _statuses.Select(status =>
                    $"<color=#{ColorUtility.ToHtmlStringRGB(BattleUnitView.ColorOf(status))}>{BattleUnitView.BadgeText(status)}</color>"));
        }

        private static string Resistance(int percent) => percent >= 100 ? GameText.Get("battle.float.immune") : $"{percent}%";

        /// <summary>전신 그림을 칸에 맞춰 넣는다. 정체를 드러낸 도플갱어는 전신 그림이 없어 괴물 얼굴을 넣는다.</summary>
        private void ShowPicture()
        {
            if (_pictureOf == _unit) return;
            if (_picture != null) Destroy(_picture);
            _pictureOf = _unit;
            if (!_unit.Enemy.HasValue)
            {
                _picture = FaceThumbnail.CreateMonster(pictureArea, pictureArea.rect.width).gameObject;
                return;
            }

            var artSet = Resources.Load<PortraitArtSet>(PortraitArtSet.ResourcePath);
            var body = artSet == null ? null : artSet.EnemyBody(_unit.Enemy.Value);
            _picture = null;
            if (body == null) return;
            var rect = new GameObject("Picture", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(pictureArea, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(6f, 6f);
            rect.offsetMax = new Vector2(-6f, -6f);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = body.sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            _picture = rect.gameObject;
        }
    }
}
