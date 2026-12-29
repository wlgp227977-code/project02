using System.Collections.Generic;
using System.Linq;
using System.Text;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 탐험을 마치고 돌아왔거나 캠프에서 하룻밤을 보낸 결과 화면 (기획서 4.2 A).
    /// 습격이 있었으면 범인 도플갱어를 바로 공개하고, [처리한다]를 눌러야만 닫을 수 있다 (처리를 미루는 선택지 없음).
    /// </summary>
    public class ExpeditionResultView : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private RectTransform culpritArea;
        [SerializeField] private TMP_Text culpritText;
        [SerializeField] private Button disposeButton;
        [SerializeField] private Button confirmButton;

        private const float FaceSize = 110f;
        private const float FaceSpacing = 140f;

        private static readonly Color CulpritNameColor = new Color(0.93f, 0.45f, 0.38f);

        private readonly List<GameObject> _faces = new List<GameObject>();

        private ExpeditionReport _report;
        private List<AdventurerData> _culprits = new List<AdventurerData>();
        private bool _isDisposed; // 범인을 처리한 뒤인지

        public bool IsOpen => gameObject.activeSelf;

        private void Awake()
        {
            disposeButton.onClick.AddListener(Dispose);
            confirmButton.onClick.AddListener(Close);
        }

        private void OnEnable() => GameSettings.LanguageChanged += ShowTexts;

        private void OnDisable() => GameSettings.LanguageChanged -= ShowTexts;

        /// <param name="report">방금 다녀온 탐험이나 하룻밤의 결과. 이어하기로 처리하지 않은 범인만 남았을 때는 null.</param>
        public void Show(ExpeditionReport report)
        {
            _report = report;
            _culprits = Expedition.PendingCulprits(GameSession.State);
            _isDisposed = false;
            ShowTexts();
            ShowCulprits(_culprits);
            var hasCulprits = _culprits.Count > 0;
            disposeButton.gameObject.SetActive(hasCulprits);
            confirmButton.gameObject.SetActive(!hasCulprits);
            gameObject.SetActive(true);
            // 키보드(Enter)로 뒤에 가려진 버튼이 눌리지 않도록 선택을 비운다.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void ShowTexts()
        {
            titleText.text = GameText.Get(TitleKey(_report));
            bodyText.text = _report == null ? GameText.Get("expedition.culprits_left") : Describe(_report);
            if (!_isDisposed)
                culpritText.text = GameText.Get("expedition.culprits", ("count", _culprits.Count), ("names", Names(_culprits)));
            else
                culpritText.text = _culprits.Count > 0
                    ? GameText.Get("expedition.disposed", ("names", Names(_culprits)))
                    : GameText.Get("expedition.no_culprits");
        }

        private static string TitleKey(ExpeditionReport report)
        {
            if (report == null) return "expedition.title_culprits_left";
            if (report.isNight) return report.HadRaid ? "night.title_raided" : "night.title";
            return report.HadRaid ? "expedition.title_raided" : "expedition.title";
        }

        private void Dispose()
        {
            _culprits = Expedition.DisposeCulprits(GameSession.State);
            _isDisposed = true;
            GameSession.Commit();
            ShowTexts();
            foreach (var face in _faces) face.SetActive(false);
            disposeButton.gameObject.SetActive(false);
            confirmButton.gameObject.SetActive(true);
        }

        private void Close() => gameObject.SetActive(false);

        private void ShowCulprits(List<AdventurerData> culprits)
        {
            foreach (var face in _faces) Destroy(face);
            _faces.Clear();

            culpritArea.gameObject.SetActive(culprits.Count > 0);
            culpritText.gameObject.SetActive(culprits.Count > 0);
            if (culprits.Count == 0) return;

            for (var i = 0; i < culprits.Count; i++)
            {
                var face = FaceThumbnail.CreateMonster(culpritArea, FaceSize);
                face.anchorMin = face.anchorMax = new Vector2(0.5f, 1f);
                face.pivot = new Vector2(0.5f, 1f);
                face.anchoredPosition = new Vector2((i - (culprits.Count - 1) * 0.5f) * FaceSpacing, 0f);
                var outline = face.gameObject.AddComponent<Outline>();
                outline.effectColor = CulpritNameColor;
                outline.effectDistance = new Vector2(4f, -4f);
                _faces.Add(face.gameObject);
            }
        }

        /// <summary>
        /// 그동안의 습격 → 파티 귀환 보상과 죽은 용병, 잃은 아이템 (하룻밤을 보냈으면 없다) → 치료소 회복 → 캠프 휴식 → 새 지원자 순서로 적는다.
        /// 골드가 바뀌는 줄 바로 아래에는 보유 골드가 얼마에서 얼마가 됐는지 적는다.
        /// </summary>
        private static string Describe(ExpeditionReport report)
        {
            var sb = new StringBuilder();
            var gold = report.goldBefore;

            if (report.HadRaid)
            {
                sb.AppendLine(GameText.Get(report.isNight ? "night.raid" : "expedition.raid", ("count", report.raiders.Count)));
                if (report.victim == null)
                    sb.AppendLine($"· {GameText.Get("expedition.raid_no_victim")}");
                else if (report.victimDied)
                    sb.AppendLine($"· <color=#EE7361>{GameText.Get("expedition.raid_killed", ("name", report.victim.displayIdentity.NameText))}</color>");
                else
                    sb.AppendLine($"· <color=#EE7361>{GameText.Get("expedition.raid_hurt", ("name", report.victim.displayIdentity.NameText), ("amount", report.healthLost))}</color>");
                var beforeRaid = gold;
                gold -= report.goldLost;
                sb.AppendLine($"· {GameText.Get("expedition.raid_gold", ("amount", report.goldLost))}");
                sb.AppendLine(GoldTotal(beforeRaid, gold));
                sb.AppendLine();
            }

            if (!report.isNight)
            {
                var beforeReward = gold;
                gold += report.goldEarned;
                sb.AppendLine(GameText.Get(report.partyReturned ? "expedition.returned" : "expedition.no_return", ("amount", report.goldEarned)));
                if (report.goldEarned > 0) sb.AppendLine(GoldTotal(beforeReward, gold));
                DescribeLosses(sb, report);
                sb.AppendLine();
            }

            if (report.healed.Count == 1)
                sb.AppendLine(GameText.Get("expedition.healed_one",
                    ("name", report.healed[0].Adventurer.displayIdentity.NameText), ("amount", report.healed[0].Amount)));
            else if (report.healed.Count > 1)
                sb.AppendLine(GameText.Get("expedition.healed_many",
                    ("count", report.healed.Count), ("amount", GameRules.InfirmaryHealPerExpedition)));

            if (report.rested.Count == 1)
                sb.AppendLine(GameText.Get("expedition.rested_one",
                    ("name", report.rested[0].Adventurer.displayIdentity.NameText), ("amount", report.rested[0].Amount)));
            else if (report.rested.Count > 1)
                sb.AppendLine(GameText.Get("expedition.rested_many",
                    ("count", report.rested.Count), ("amount", report.rested.Max(rest => rest.Amount))));
            var calmed = report.rested.Where(rest => rest.HasCalmed).Select(rest => rest.Adventurer).ToList();
            if (calmed.Count > 0) sb.AppendLine(GameText.Get("expedition.calmed", ("names", Names(calmed))));

            sb.Append(report.applicantsAdded > 0
                ? GameText.Get("expedition.applicants", ("count", report.applicantsAdded))
                : GameText.Get("expedition.applicants_none"));
            return sb.ToString();
        }

        /// <summary>죽은 용병과 떠난 도플갱어, 전멸했으면 잃은 장착 아이템. 같은 아이템은 묶어서 센다.</summary>
        private static void DescribeLosses(StringBuilder sb, ExpeditionReport report)
        {
            var losses = report.losses;
            if (losses.dead.Count > 0) sb.AppendLine(GameText.Get("expedition.dead", ("names", Names(losses.dead))));
            if (losses.vanished.Count > 0) sb.AppendLine(GameText.Get("expedition.vanished", ("names", Names(losses.vanished))));
            if (report.partyReturned || losses.equipment.Count == 0) return;
            var items = losses.equipment.OrderByDescending(item => item.rarity).GroupBy(item => (item.id, item.rarity))
                .Select(same => EquipmentArt.ColoredNameOf(same.First()) + (same.Count() > 1 ? $" x{same.Count()}" : ""));
            sb.AppendLine(GameText.Get("expedition.equipment_lost", ("items", string.Join(", ", items))));
        }

        private static string GoldTotal(int before, int after)
            => $"<size=85%>{GameText.Get("expedition.gold_total", ("before", before), ("after", after))}</size>";

        private static string Names(IEnumerable<AdventurerData> adventurers)
            => string.Join(", ", adventurers.Select(a => a.displayIdentity.NameText));
    }
}
