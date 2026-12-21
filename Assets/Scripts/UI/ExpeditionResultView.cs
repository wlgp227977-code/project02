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
            titleText.text = report == null ? "처리하지 않은 범인" : report.HadRaid ? "탐험 결과 — 캠프 습격!" : "탐험 결과";
            bodyText.text = report == null ? "캠프를 습격한 범인이 아직 남아 있다." : Describe(report);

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
                ? $"범인 {Names(disposed)}을(를) 처리했다."
                : "처리할 범인이 없다.";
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

            culpritText.text = $"범인은 <color=#EE7361>{Names(culprits)}</color>였다. 정체는 도플갱어!";
            for (var i = 0; i < culprits.Count; i++)
            {
                var face = FaceThumbnail.Create(culpritArea, FaceSize, culprits[i].appearance);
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
        /// 일어난 순서대로 적는다: 탐험하는 동안 습격 → 파티 귀환 보상 → 새 지원자.
        /// 골드가 바뀌는 줄 바로 아래에는 보유 골드가 얼마에서 얼마가 됐는지 적는다.
        /// </summary>
        private static string Describe(ExpeditionReport report)
        {
            var sb = new StringBuilder();
            var gold = report.goldBefore;

            if (report.HadRaid)
            {
                sb.AppendLine($"탐험하는 동안 캠프에 남은 도플갱어 {report.raiders.Count}명이 캠프를 습격했다.");
                if (report.victim == null)
                    sb.AppendLine("· 캠프에 다른 용병이 없어 다친 사람은 없다.");
                else if (report.victimOutcome == AdventurerCondition.Dead)
                    sb.AppendLine($"· <color=#EE7361>{report.victim.displayIdentity.name}이(가) 죽었다.</color>");
                else
                    sb.AppendLine($"· <color=#EE7361>{report.victim.displayIdentity.name}이(가) 다쳤다.</color>");
                var beforeRaid = gold;
                gold -= report.goldLost;
                sb.AppendLine($"· 골드 <color=#EE7361>-{report.goldLost:N0}</color>");
                sb.AppendLine(GoldTotal(beforeRaid, gold));
                sb.AppendLine();
            }

            var beforeReward = gold;
            gold += report.goldEarned;
            sb.AppendLine($"파티가 탐험을 마치고 돌아왔다. 골드 <color=#E8C060>+{report.goldEarned:N0}</color>");
            sb.AppendLine(GoldTotal(beforeReward, gold));
            sb.AppendLine();

            sb.Append(report.applicantsAdded > 0
                ? $"새 지원자 {report.applicantsAdded}명이 모집 천막에 왔다."
                : "대기 지원자가 가득 차 새 지원자는 오지 않았다.");
            return sb.ToString();
        }

        private static string GoldTotal(int before, int after)
            => $"<size=85%><color=#B8AC98>   보유 골드 {before:N0} →</color> <b>{after:N0}</b></size>";

        private static string Names(IEnumerable<AdventurerData> adventurers)
            => string.Join(", ", adventurers.Select(a => a.displayIdentity.name));
    }
}
