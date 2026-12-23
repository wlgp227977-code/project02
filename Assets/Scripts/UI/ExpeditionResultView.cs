using System;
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
    /// '탐험 다녀오기' 결과 화면 (기획서 4.2 A).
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
        private Func<List<AdventurerData>> _onDispose;

        public bool IsOpen => gameObject.activeSelf;

        private void Awake()
        {
            disposeButton.onClick.AddListener(Dispose);
            confirmButton.onClick.AddListener(Close);
        }

        /// <param name="report">방금 다녀온 탐험의 결과. 이어하기로 처리하지 않은 범인만 남았을 때는 null.</param>
        /// <param name="culprits">아직 처리하지 않은 범인.</param>
        /// <param name="onDispose">범인을 처리하고, 처리한 범인을 돌려준다.</param>
        public void Show(ExpeditionReport report, List<AdventurerData> culprits, Func<List<AdventurerData>> onDispose)
        {
            _onDispose = onDispose;
            titleText.text = report == null ? "Culprits Not Dealt With" : report.HadRaid ? "Expedition Report — Camp Raided!" : "Expedition Report";
            bodyText.text = report == null ? "The culprits who raided the camp are still here." : Describe(report);

            ShowCulprits(culprits);
            var hasCulprits = culprits.Count > 0;
            disposeButton.gameObject.SetActive(hasCulprits);
            confirmButton.gameObject.SetActive(!hasCulprits);
            gameObject.SetActive(true);
            // 키보드(Enter)로 뒤에 가려진 버튼이 눌리지 않도록 선택을 비운다.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void Dispose()
        {
            var disposed = _onDispose?.Invoke() ?? new List<AdventurerData>();
            culpritText.text = disposed.Count > 0
                ? $"You dealt with {Names(disposed)}."
                : "There are no culprits to deal with.";
            foreach (var face in _faces) face.SetActive(false);
            disposeButton.gameObject.SetActive(false);
            confirmButton.gameObject.SetActive(true);
        }

        private void Close()
        {
            _onDispose = null;
            gameObject.SetActive(false);
        }

        private void ShowCulprits(List<AdventurerData> culprits)
        {
            foreach (var face in _faces) Destroy(face);
            _faces.Clear();

            culpritArea.gameObject.SetActive(culprits.Count > 0);
            culpritText.gameObject.SetActive(culprits.Count > 0);
            if (culprits.Count == 0) return;

            culpritText.text = $"The {(culprits.Count == 1 ? "culprit was" : "culprits were")} <color=#EE7361>{Names(culprits)}</color>. {(culprits.Count == 1 ? "A doppelganger" : "Doppelgangers")}!";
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
        /// 탐험하는 동안의 습격 → 파티 귀환 보상 → 치료소 회복 → 새 지원자 순서로 적는다.
        /// 골드가 바뀌는 줄 바로 아래에는 보유 골드가 얼마에서 얼마가 됐는지 적는다.
        /// </summary>
        private static string Describe(ExpeditionReport report)
        {
            var sb = new StringBuilder();
            var gold = report.goldBefore;

            if (report.HadRaid)
            {
                sb.AppendLine(report.raiders.Count == 1 ? "While the party was away, a doppelganger left in camp raided it." : $"While the party was away, {report.raiders.Count} doppelgangers left in camp raided it.");
                if (report.victim == null)
                    sb.AppendLine("· No one else was in camp, so no one was hurt.");
                else if (report.victimDied)
                    sb.AppendLine($"· <color=#EE7361>{report.victim.displayIdentity.name} was killed.</color>");
                else
                    sb.AppendLine($"· <color=#EE7361>{report.victim.displayIdentity.name} lost {report.healthLost} health.</color>");
                var beforeRaid = gold;
                gold -= report.goldLost;
                sb.AppendLine($"· Gold <color=#EE7361>-{report.goldLost:N0}</color>");
                sb.AppendLine(GoldTotal(beforeRaid, gold));
                sb.AppendLine();
            }

            var beforeReward = gold;
            gold += report.goldEarned;
            sb.AppendLine($"The party returned from the expedition. Gold <color=#E8C060>+{report.goldEarned:N0}</color>");
            sb.AppendLine(GoldTotal(beforeReward, gold));
            sb.AppendLine();

            if (report.healed.Count == 1)
                sb.AppendLine($"{report.healed[0].Adventurer.displayIdentity.name} recovered <color=#9ED18C>{report.healed[0].Amount}</color> health in the infirmary.");
            else if (report.healed.Count > 1)
                sb.AppendLine($"{report.healed.Count} mercenaries recovered up to <color=#9ED18C>{GameRules.InfirmaryHealPerExpedition}</color> health in the infirmary.");

            sb.Append(report.applicantsAdded > 0
                ? (report.applicantsAdded == 1 ? "A new applicant arrived at the recruitment tent." : $"{report.applicantsAdded} new applicants arrived at the recruitment tent.")
                : "The waiting line is full, so no new applicants came.");
            return sb.ToString();
        }

        private static string GoldTotal(int before, int after)
            => $"<size=85%><color=#B8AC98>   Gold {before:N0} →</color> <b>{after:N0}</b></size>";

        private static string Names(IEnumerable<AdventurerData> adventurers)
            => string.Join(", ", adventurers.Select(a => a.displayIdentity.name));
    }
}
