using System;
using System.Collections;
using System.Text;
using NotMyCompanion.Adventurers;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using NotMyCompanion.Recruitment;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 천막 안 모집 화면. 지원자가 중앙으로 들어와 테이블에 서류를 내고,
    /// 플레이어는 생김새를 보고 서류를 펼쳐 대조한 뒤 고용·거절한다.
    /// </summary>
    public class RecruitmentView : MonoBehaviour
    {
        [Serializable]
        public class TableItem
        {
            public InspectionTarget target;
            public Button button;
            /// <summary>지원자가 내는 서류는 등장 후에 테이블에 놓인다. 명부는 늘 테이블에 있다.</summary>
            public bool submittedByApplicant;
        }

        [Header("Managers")]
        [SerializeField] private RecruitmentManager recruitmentManager;
        [SerializeField] private AdventurerManager adventurerManager;

        [Header("Applicant")]
        [SerializeField] private TMP_Text headerText;
        [SerializeField] private PortraitView portrait;
        [SerializeField] private CanvasGroup portraitGroup;
        [SerializeField] private Image flashOverlay;

        [Header("Table")]
        [SerializeField] private TableItem[] tableItems = Array.Empty<TableItem>();
        [SerializeField] private DocumentWindow[] documentWindows = Array.Empty<DocumentWindow>();
        [SerializeField] private Button hireButton;
        [SerializeField] private Button rejectButton;

        [Header("Result Popup")]
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private TMP_Text resultText;
        [SerializeField] private Button resultConfirmButton;
        [SerializeField] private TMP_Text resultConfirmLabel;

        [Header("Finished")]
        [SerializeField] private GameObject finishedPanel;
        [SerializeField] private TMP_Text finishedText;
        [SerializeField] private Button finishedCampButton;

        [Header("Navigation")]
        [SerializeField] private Button campButton;

        [Header("Roster Full")]
        [SerializeField] private RosterReplacePopup replacePopup;

        [Header("Roster")]
        [SerializeField] private TMP_Text adventurerListText;

        private const float OffscreenX = 1300f;
        private const float WalkInSeconds = 1.1f;
        private const float WalkOutSeconds = 0.9f;

        private RectTransform _portraitRect;
        private Vector2 _portraitHome;
        private InspectionSession _session;
        private RecruitmentResult _pendingResult;
        private bool _executionShown;
        private bool _busy;
        private Coroutine _routine;

        private void Awake()
        {
            _portraitRect = (RectTransform)portrait.transform;
            _portraitHome = _portraitRect.anchoredPosition;

            foreach (var item in tableItems)
            {
                var target = item.target;
                item.button.onClick.AddListener(() => OpenDocument(target));
            }

            hireButton.onClick.AddListener(OnHireClicked);
            replacePopup.Close();
            rejectButton.onClick.AddListener(() =>
            {
                if (!replacePopup.IsOpen) recruitmentManager.Reject();
            });
            resultConfirmButton.onClick.AddListener(OnResultConfirm);
            // 심사 중인 지원자는 결정 전이라 저장되지 않으므로, 돌아왔다 다시 오면 같은 지원자부터 이어진다.
            campButton.onClick.AddListener(() =>
            {
                if (!replacePopup.IsOpen) SceneFlow.GoToCamp();
            });
            finishedCampButton.onClick.AddListener(SceneFlow.GoToCamp);
        }

        private void OnEnable()
        {
            recruitmentManager.ApplicantPresented += OnApplicantPresented;
            recruitmentManager.Decided += OnDecided;
            recruitmentManager.Finished += OnFinished;
            adventurerManager.Changed += RefreshAdventurerList;
            RefreshAdventurerList();
        }

        private void OnDisable()
        {
            recruitmentManager.ApplicantPresented -= OnApplicantPresented;
            recruitmentManager.Decided -= OnDecided;
            recruitmentManager.Finished -= OnFinished;
            adventurerManager.Changed -= RefreshAdventurerList;
        }

        // ------------------------------------------------------------------
        // 등장
        // ------------------------------------------------------------------

        private void OnApplicantPresented(InspectionSession session)
        {
            _session = session;
            resultPanel.SetActive(false);
            finishedPanel.SetActive(false);
            headerText.text = $"대기 지원자 {recruitmentManager.WaitingCount}명";
            Play(EnterRoutine(session));
        }

        private IEnumerator EnterRoutine(InspectionSession session)
        {
            SetBusy(true);
            CloseAllDocuments();
            SetSubmittedItemsVisible(false);
            flashOverlay.color = Color.clear;

            portrait.Show(session.Applicant.visibleAppearance);
            portrait.SetRevealed(false);
            portraitGroup.alpha = 1f;
            _portraitRect.anchoredPosition = _portraitHome + new Vector2(-OffscreenX, 0f);
            yield return UiTween.Walk(_portraitRect, _portraitHome, WalkInSeconds);

            // 테이블 위에 서류를 내려놓는다.
            yield return new WaitForSeconds(0.2f);
            SetSubmittedItemsVisible(true);
            SetBusy(false);
        }

        // ------------------------------------------------------------------
        // 서류
        // ------------------------------------------------------------------

        private void OpenDocument(InspectionTarget target)
        {
            if (_session == null) return;

            recruitmentManager.Inspect(target);
            var window = FindWindow(target);
            if (window == null) return;

            if (window.IsOpen)
                window.BringToFront();
            else
                window.Open(InspectionSession.Label(target), _session.GetRevealedText(target));
        }

        private DocumentWindow FindWindow(InspectionTarget target)
        {
            foreach (var w in documentWindows)
            {
                if (w.Target == target)
                    return w;
            }

            return null;
        }

        private void CloseAllDocuments()
        {
            foreach (var w in documentWindows)
                w.Close();
        }

        private void SetSubmittedItemsVisible(bool visible)
        {
            foreach (var item in tableItems)
            {
                if (item.submittedByApplicant)
                    item.button.gameObject.SetActive(visible);
            }
        }

        // ------------------------------------------------------------------
        // 결정
        // ------------------------------------------------------------------

        private void OnDecided(RecruitmentResult result)
        {
            _pendingResult = result;
            _executionShown = false;
            Play(DecisionRoutine(result));
        }

        private IEnumerator DecisionRoutine(RecruitmentResult result)
        {
            SetBusy(true);
            CloseAllDocuments();
            SetSubmittedItemsVisible(false);

            var name = result.applicant.submittedDocuments.name;
            switch (result.outcome)
            {
                case RecruitmentOutcome.Hired:
                    yield return UiTween.Walk(_portraitRect, _portraitHome + new Vector2(OffscreenX, 0f), WalkOutSeconds);
                    ShowResult($"{WithJosa(name, "을", "를")} 고용했다.\n용병 목록에 등록되었다.", "다음 지원자");
                    break;

                case RecruitmentOutcome.RejectedLeft:
                    yield return UiTween.Walk(_portraitRect, _portraitHome + new Vector2(-OffscreenX, 0f), WalkOutSeconds);
                    ShowResult($"{WithJosa(name, "은", "는")} 고개를 숙이고 돌아갔다.", "다음 지원자");
                    break;

                case RecruitmentOutcome.DoppelgangerExecuted:
                    portrait.SetRevealed(true);
                    StartCoroutine(Flash(new Color(0.6f, 0f, 0f, 0.45f), 0.5f));
                    yield return UiTween.Shake(_portraitRect, 18f, 0.9f);
                    ShowResult($"거절당한 '{name}'의 얼굴이 일그러진다.\n도플갱어가 정체를 드러내고 날뛰기 시작했다!", "처리한다");
                    // 처리할 때까지 계속 날뛴다.
                    while (resultPanel.activeSelf && !_executionShown)
                        yield return UiTween.Shake(_portraitRect, 6f, 0.2f);
                    break;

                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private void OnResultConfirm()
        {
            // 도플갱어 거절은 '날뛴다' → '처리' 두 단계로 보여 준다.
            if (_pendingResult.outcome == RecruitmentOutcome.DoppelgangerExecuted && !_executionShown)
            {
                _executionShown = true;
                Play(ExecutionRoutine());
                return;
            }

            resultPanel.SetActive(false);
            recruitmentManager.Advance();
        }

        private IEnumerator ExecutionRoutine()
        {
            resultPanel.SetActive(false);
            _portraitRect.anchoredPosition = _portraitHome;
            StartCoroutine(Flash(new Color(1f, 1f, 1f, 0.8f), 0.35f));
            StartCoroutine(UiTween.Fade(portraitGroup, 0f, 0.6f));
            yield return UiTween.Move(_portraitRect, _portraitHome + new Vector2(0f, -260f), 0.6f);
            ShowResult("캠프의 용병들이 달려들어 도플갱어를 처리했다.", "다음 지원자");
        }

        private void ShowResult(string message, string confirmLabel)
        {
            resultText.text = message;
            resultConfirmLabel.text = confirmLabel;
            resultPanel.SetActive(true);
        }

        private IEnumerator Flash(Color color, float duration)
        {
            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                flashOverlay.color = Color.Lerp(color, Color.clear, t / duration);
                yield return null;
            }

            flashOverlay.color = Color.clear;
        }

        private void OnFinished()
        {
            _session = null;
            StopRoutine();
            CloseAllDocuments();
            SetSubmittedItemsVisible(false);
            portraitGroup.alpha = 0f;
            resultPanel.SetActive(false);
            finishedPanel.SetActive(true);
            SetBusy(true);
            headerText.text = "대기 지원자 없음";
            finishedText.text =
                $"기다리는 지원자를 모두 심사했다.\n탐험을 다녀오면 새 지원자가 온다.\n보유 용병: {adventurerManager.Adventurers.Count}명";
        }

        // ------------------------------------------------------------------
        // 공통
        // ------------------------------------------------------------------

        private void Play(IEnumerator routine)
        {
            StopRoutine();
            _routine = StartCoroutine(routine);
        }

        private void StopRoutine()
        {
            if (_routine != null)
                StopCoroutine(_routine);
            _routine = null;
        }

        /// <summary>보유 용병이 가득 찼으면 내보낼 용병을 고르는 창을 먼저 띄운다.</summary>
        private void OnHireClicked()
        {
            if (_busy || _session == null || replacePopup.IsOpen) return;
            if (!GameSession.State.IsRosterFull)
            {
                recruitmentManager.Hire();
                return;
            }

            // 창이 열린 사이에 지원자가 바뀌었으면 (그럴 일은 없어야 하지만) 고용하지 않는다.
            var applicant = _session.Applicant;
            replacePopup.Open(applicant.submittedDocuments.name, GameSession.State.adventurers, replaced =>
            {
                if (recruitmentManager.CurrentSession?.Applicant == applicant)
                    recruitmentManager.Hire(replaced);
            });
        }

        /// <summary>연출 중에는 고용·거절과 서류 열기를 막는다.</summary>
        private void SetBusy(bool busy)
        {
            _busy = busy;
            hireButton.interactable = !busy;
            rejectButton.interactable = !busy;
            campButton.interactable = !busy;
            foreach (var item in tableItems)
                item.button.interactable = !busy;
        }

        public bool IsBusy => _busy;

        private void RefreshAdventurerList()
        {
            var adventurers = adventurerManager.Adventurers;
            var sb = new StringBuilder();
            sb.Append($"<b>보유 용병 ({adventurers.Count})</b>");
            if (adventurers.Count == 0)
            {
                sb.Append("\n\n<size=85%>아직 고용한 용병이 없다.</size>");
            }
            else
            {
                foreach (var a in adventurers)
                {
                    // 실제 정체는 표시하지 않는다 (기획서 4.1).
                    sb.Append($"\n\n{a.displayIdentity.name}\n<size=80%>{a.displayIdentity.job} · {a.displayIdentity.affiliation}</size>");
                }
            }

            adventurerListText.text = sb.ToString();
        }

        /// <summary>마지막 글자의 받침 유무에 따라 조사를 붙인다. 한글이 아니면 받침 없음으로 본다.</summary>
        private static string WithJosa(string word, string afterBatchim, string afterVowel)
        {
            if (string.IsNullOrEmpty(word)) return word;
            var last = word[word.Length - 1];
            var hasBatchim = last >= '\uAC00' && last <= '\uD7A3' && (last - '\uAC00') % 28 != 0;
            return word + (hasBatchim ? afterBatchim : afterVowel);
        }
    }
}
