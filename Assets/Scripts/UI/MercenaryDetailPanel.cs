using System;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 용병 세부창: 초상화, 세부 정보, 스킬. 캠프와 던전의 파티 구성이 함께 쓴다.
    /// 해고와 치료소 열기 버튼은 캠프에만 있어 비어 있을 수 있다.
    /// </summary>
    public class MercenaryDetailPanel : MonoBehaviour
    {
        [SerializeField] private PortraitView portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button bareFaceButton;
        [SerializeField] private TMP_Text bareFaceLabel;
        [SerializeField] private SkillPanel skills;
        [Tooltip("캠프에만 있다")]
        [SerializeField] private Button dismissButton;
        [SerializeField] private TMP_Text dismissLabel;
        [Tooltip("캠프에만 있고, 치료소에 있는 용병일 때만 보인다")]
        [SerializeField] private Button infirmaryButton;

        private AdventurerData _shown;

        /// <summary>맨얼굴을 보고 있는지. 기본은 무장한 모습이다.</summary>
        private bool _bareFace;

        // 해고는 되돌릴 수 없으므로 두 번 눌러야 한다.
        private bool _dismissArmed;

        public Button CloseButton => closeButton;
        public Button InfirmaryButton => infirmaryButton;

        /// <summary>[해고]를 두 번 눌러 확인했다.</summary>
        public event Action<AdventurerData> DismissConfirmed;

        private void Awake()
        {
            bareFaceButton.onClick.AddListener(() =>
            {
                _bareFace = !_bareFace;
                Redraw();
            });
            if (dismissButton != null) dismissButton.onClick.AddListener(OnDismissClicked);
        }

        /// <summary>용병을 보여 준다. 다른 용병을 열면 무장한 모습부터 보여 주고, 같은 용병이면 보던 상태를 유지한다.</summary>
        public void Show(AdventurerData adventurer)
        {
            if (_shown == null || _shown.id != adventurer.id)
            {
                _bareFace = false;
                _dismissArmed = false;
            }

            _shown = adventurer;
            gameObject.SetActive(true);
            CampPanelFit.Fit((RectTransform)transform);
            Redraw();
        }

        public void Close()
        {
            _shown = null;
            gameObject.SetActive(false);
        }

        /// <summary>한 번 누르면 확인 문구로 바뀌고, 다시 누르면 해고한다.</summary>
        private void OnDismissClicked()
        {
            if (!_dismissArmed)
            {
                _dismissArmed = true;
                Redraw();
                return;
            }

            _dismissArmed = false;
            DismissConfirmed?.Invoke(_shown);
        }

        private void Redraw()
        {
            skills.Show(_shown);
            if (_bareFace)
                portrait.Show(_shown.appearance);
            else
                portrait.ShowArmored(_shown.displayIdentity.job);
            bareFaceLabel.text = GameText.Get(_bareFace ? "camp.detail.show_armor" : "camp.detail.show_bare_face");
            if (dismissLabel != null)
                dismissLabel.text = GameText.Get(_dismissArmed ? "camp.detail.dismiss_confirm" : "camp.detail.dismiss");
            if (infirmaryButton != null) infirmaryButton.gameObject.SetActive(_shown.IsInInfirmary);

            var identity = _shown.displayIdentity;
            var role = JobCatalog.GetRole(identity.job);

            // 실제 정체는 보여 주지 않는다 (기획서 4.1). 보이는 정보는 제출 서류 기준이다.
            nameText.text = identity.NameText;
            // <pos>는 첫 줄만 옮긴다. 긴 값이 줄바꿈돼도 오른쪽 칸에 맞도록 <indent>를 쓴다.
            infoText.text =
                InfoLine("identity.job", identity.JobText) +
                InfoLine("camp.detail.role", JobCatalog.Label(role)) +
                // 오른쪽 칸이 1열, ●가 적합한 열
                InfoLine("camp.detail.ranks", $"<mspace=0.9em>{JobCatalog.RankPattern(role)}</mspace>") +
                InfoLine("identity.affiliation", identity.AffiliationText) +
                InfoLine("identity.origin", identity.OriginText) +
                InfoLine("camp.detail.health", RosterRow.HealthText(_shown)) +
                InfoLine("camp.detail.stress", RosterRow.StressText(_shown)) +
                InfoLine("camp.detail.location", RosterRow.PlaceText(_shown)).TrimEnd();
        }

        private static string InfoLine(string labelKey, string value) => $"{GameText.Get(labelKey)}<indent=4.6em>{value}</indent>\n";
    }
}
