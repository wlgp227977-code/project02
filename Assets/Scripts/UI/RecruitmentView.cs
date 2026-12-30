using System;
using System.Collections;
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
    /// 천막 안 모집 화면. 지원자가 가운데 입구에서 다가와 테이블에 서류를 내고,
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

        [Header("Questions")]
        /// <summary>다음에 할 일을 알려 주는 위쪽 쪽지. 대화창이 떠 있는 동안에는 숨긴다.</summary>
        [SerializeField] private GameObject hintPanel;
        [SerializeField] private TMP_Text hintText;
        /// <summary>지원자의 대답이 나오는 아래쪽 대화창. 누르면 닫힌다.</summary>
        [SerializeField] private CanvasGroup dialogueGroup;
        [SerializeField] private TMP_Text dialogueText;
        [SerializeField] private Button dialogueCloseButton;

        [Header("Result Popup")]
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private TMP_Text resultText;
        [SerializeField] private Button resultConfirmButton;
        [SerializeField] private TMP_Text resultConfirmLabel;
        [SerializeField] private Button resultCampButton;

        [Header("Finished")]
        [SerializeField] private GameObject finishedPanel;
        [SerializeField] private TMP_Text finishedText;
        [SerializeField] private Button finishedCampButton;

        [Header("Navigation")]
        [SerializeField] private Button campButton;

        [Header("Roster Full")]
        [SerializeField] private RosterReplacePopup replacePopup;

        [Header("Roster")]
        [SerializeField] private TMP_Text rosterHeader;
        [SerializeField] private RectTransform rosterContent;
        [SerializeField] private TMP_Text rosterEmptyText;

        /// <summary>천막 UI를 줄이는 배율. 배경과 지원자에는 쓰지 않는다. 바꾸면 15번 메뉴(Resize Tent UI)를 다시 실행한다.</summary>
        public const float UiScale = 0.75f;

        /// <summary>천막 입구 안쪽(멀리 있을 때)의 지원자 크기.</summary>
        private const float FarScale = 0.4f;
        private const float AppearSeconds = 1.1f;
        private const float DisappearSeconds = 0.9f;
        private const float DialogueFadeSeconds = 0.2f;

        private RectTransform _portraitRect;
        private Vector2 _portraitHome;
        private InspectionSession _session;
        private RecruitmentResult _pendingResult;
        /// <summary>대조하려고 처음 고른 항목.</summary>
        private (InspectionTarget target, EntryKey entry)? _firstPick;
        /// <summary>같은 항목을 짚은 다른 자료.</summary>
        private InspectionTarget? _secondPick;
        /// <summary>짚어 물었을 때 지원자의 대답. 있으면 다음에 누를 때 처음부터 다시 고른다.</summary>
        private string _answer;
        /// <summary>지원자가 바로, 또는 증명할 방법을 물었을 때 지인으로 대는 보유 용병. 없으면 null.</summary>
        private Acquaintance _acquaintance;
        /// <summary>짚은 항목이 더 증명할 방법을 물을 수 있는 불일치인지.</summary>
        private bool _canAskProof;
        private bool _proofAsked;
        private bool _acquaintanceAsked;
        private DialogueChoice _dialogueChoice;
        private AcquaintancePopup _acquaintancePopup;
        private TableItemLabel _itemLabel;
        private PickedEntryLine _pickLine;
        /// <summary>마우스로 가리킨 테이블 위 물건. 없으면 null.</summary>
        private TableItem _hoveredItem;
        private Coroutine _dialogueFade;
        private bool _executionShown;
        /// <summary>결과 창의 글과 확인 버튼 글자. 언어가 바뀌면 다시 읽는다.</summary>
        private Func<string> _resultMessage;
        private string _resultConfirmKey;
        private bool _busy;
        private Coroutine _routine;

        private void Awake()
        {
            _portraitRect = (RectTransform)portrait.transform;
            _portraitHome = _portraitRect.anchoredPosition;

            _itemLabel = TableItemLabel.Create(tableItems[0].button.transform.parent);
            foreach (var item in tableItems)
            {
                var target = item.target;
                item.button.onClick.AddListener(() => OpenDocument(target));
                item.button.gameObject.AddComponent<PointerHover>().Changed += entered => HoverItem(item, entered);
            }

            foreach (var window in documentWindows)
            {
                window.EntryClicked += OnEntryClicked;
                window.Closed += OnDocumentClosed;
            }

            _pickLine = PickedEntryLine.Create(documentWindows[0].transform.parent);
            dialogueCloseButton.onClick.AddListener(ClearPicks);
            _acquaintancePopup = AcquaintancePopup.Create(dialogueGroup.transform);
            _dialogueChoice = DialogueChoice.Create((RectTransform)dialogueGroup.transform, dialogueText.rectTransform, OnDialogueChoice);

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
            // 결과 창이 떴을 때는 결정이 이미 반영되어 있으므로 바로 캠프로 가도 된다.
            resultCampButton.onClick.AddListener(SceneFlow.GoToCamp);
            finishedCampButton.onClick.AddListener(SceneFlow.GoToCamp);
        }

        private void OnEnable()
        {
            recruitmentManager.ApplicantPresented += OnApplicantPresented;
            recruitmentManager.Decided += OnDecided;
            recruitmentManager.Finished += OnFinished;
            recruitmentManager.WaitingCountChanged += ShowWaitingCount;
            adventurerManager.Changed += RefreshAdventurerList;
            GameSettings.LanguageChanged += OnLanguageChanged;
            RefreshAdventurerList();
        }

        private void OnDisable()
        {
            recruitmentManager.ApplicantPresented -= OnApplicantPresented;
            recruitmentManager.Decided -= OnDecided;
            recruitmentManager.Finished -= OnFinished;
            recruitmentManager.WaitingCountChanged -= ShowWaitingCount;
            adventurerManager.Changed -= RefreshAdventurerList;
            GameSettings.LanguageChanged -= OnLanguageChanged;
        }

        /// <summary>진행은 그대로 두고 보이는 글자만 다시 쓴다.</summary>
        private void OnLanguageChanged()
        {
            RefreshAdventurerList();
            ShowItemLabel();
            if (finishedPanel.activeSelf) ShowFinishedTexts();
            else ShowWaitingCount();
            if (resultPanel.activeSelf) ShowResultTexts();
            if (_session == null) return;

            foreach (var window in documentWindows)
                if (window.IsOpen) window.SetText(InspectionSession.Label(window.Target), _session.GetRevealedText(window.Target));

            if (_answer != null)
            {
                Ask();
                dialogueText.text = _answer;
                _acquaintancePopup.RefreshTexts();
                ShowDialogueChoice();
            }
            else hintText.text = Hint();
        }

        // ------------------------------------------------------------------
        // 등장
        // ------------------------------------------------------------------

        private void OnApplicantPresented(InspectionSession session)
        {
            _session = session;
            resultPanel.SetActive(false);
            finishedPanel.SetActive(false);
            ShowWaitingCount();
            Play(EnterRoutine(session));
        }

        private void ShowWaitingCount()
            => headerText.text = GameText.Get("recruit.waiting", ("count", recruitmentManager.WaitingCount));

        private IEnumerator EnterRoutine(InspectionSession session)
        {
            ClearPicks();
            SetBusy(true);
            CloseAllDocuments();
            SetSubmittedItemsVisible(false);
            flashOverlay.color = Color.clear;

            portrait.Show(session.Applicant.visibleAppearance);
            portraitGroup.alpha = 0f;
            _portraitRect.anchoredPosition = _portraitHome;
            _portraitRect.localScale = Vector3.one * FarScale;
            yield return UiTween.ScaleFade(_portraitRect, portraitGroup, 1f, 1f, AppearSeconds);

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
                window.Open(InspectionSession.Label(target), _session.GetRevealedText(target), _session.GetRevealedPortrait(target));
        }

        /// <summary>가리킨 물건의 이름을 그 위에 띄운다.</summary>
        private void HoverItem(TableItem item, bool entered)
        {
            if (entered) _hoveredItem = item;
            else if (_hoveredItem == item) _hoveredItem = null;
            ShowItemLabel();
        }

        private void ShowItemLabel()
        {
            if (_hoveredItem == null) _itemLabel.Hide();
            else _itemLabel.Show((RectTransform)_hoveredItem.button.transform, InspectionSession.Label(_hoveredItem.target));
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

            // 물건이 꺼지면 마우스가 나갔다는 신호가 오지 않을 수 있다.
            if (!visible && _hoveredItem is { submittedByApplicant: true }) HoverItem(_hoveredItem, false);

            // 서류를 내기 전에는 물어볼 것도 없다.
            hintPanel.SetActive(visible);
            if (!visible) HideDialogue();
        }

        // ------------------------------------------------------------------
        // 질문
        // ------------------------------------------------------------------

        /// <summary>
        /// 서류(신분증이나 지원서)와 명부에서 같은 항목을 하나씩 고르면 바로 지원자에게 묻는다. 고른 항목을 다시 누르면 취소되고,
        /// 대조할 수 없는 항목을 누르면 나중에 누른 쪽만 남는다.
        /// </summary>
        private void OnEntryClicked(DocumentWindow window, EntryKey entry)
        {
            if (!CanAsk()) return;
            if (_answer != null) ClearPicks();

            if (_firstPick is var (target, picked) && picked.Equals(entry))
            {
                if (target == window.Target)
                {
                    ClearPicks();
                    return;
                }

                if (InspectionSession.CanConfront(target, window.Target))
                {
                    Confront(window.Target);
                    return;
                }
            }

            _firstPick = (window.Target, entry);
            ShowPicks();
        }

        private bool CanAsk() => !_busy && _session != null && !replacePopup.IsOpen;

        /// <summary>처음 고른 항목과 second의 같은 항목을 짚어 묻는다.</summary>
        private void Confront(InspectionTarget second)
        {
            _secondPick = second;
            Ask();
            ShowPicks();
        }

        /// <summary>짚은 두 자료로 대답을 정한다. 같은 것을 짚으면 언제나 같은 대답이다.</summary>
        private void Ask()
        {
            var (first, entry) = _firstPick.Value;
            var paper = first == InspectionTarget.Roster ? _secondPick.Value : first;
            _answer = _proofAsked ? _session.AskProof(paper, entry) : _session.Confront(paper, entry);
            _acquaintance = _session.AcquaintanceFor(paper, entry);
            _canAskProof = _session.CanAskProof(paper, entry);
        }

        /// <summary>지원자가 이미 지인을 댔는지. 바로 대지 않은 지인은 증명할 방법을 물어야 알 수 있다.</summary>
        private bool HasNamedAcquaintance => _acquaintance != null && (_acquaintance.IsVolunteered || _proofAsked);

        /// <summary>대화창의 버튼: 지인을 댔으면 그 용병에게 묻고, 아니면 더 증명할 방법이 있냐고 묻는다. 한 번씩만 묻는다.</summary>
        private void ShowDialogueChoice()
        {
            string text = null;
            if (HasNamedAcquaintance)
            {
                if (!_acquaintanceAsked)
                    text = GameText.Get("ask.button.acquaintance", ("name", _acquaintance.Adventurer.displayIdentity.NameText));
            }
            else if (_canAskProof && !_proofAsked)
            {
                text = GameText.Get("ask.button.proof");
            }

            _dialogueChoice.Show(text, _canAskProof);
        }

        private void OnDialogueChoice()
        {
            if (!CanAsk() || _answer == null) return;

            if (HasNamedAcquaintance)
            {
                _acquaintanceAsked = true;
                _acquaintancePopup.Show(_acquaintance);
                ShowDialogueChoice();
                return;
            }

            _proofAsked = true;
            Ask();
            ShowDialogue(_answer);
        }

        /// <summary>창을 닫으면 그 창에서 고른 항목도 취소한다. 이미 들은 대답은 남겨 둔다.</summary>
        private void OnDocumentClosed(DocumentWindow window)
        {
            if (_answer == null && _firstPick?.target == window.Target) ClearPicks();
        }

        private void ClearPicks()
        {
            _firstPick = null;
            _secondPick = null;
            _answer = null;
            _acquaintance = null;
            _canAskProof = _proofAsked = _acquaintanceAsked = false;
            ShowPicks();
        }

        /// <summary>고른 항목에 외곽선을 두르고 짚은 두 항목은 선으로 잇는다. 대답은 아래쪽 대화창에, 다음에 할 일은 위쪽 쪽지에 보여 준다.</summary>
        private void ShowPicks()
        {
            foreach (var window in documentWindows)
            {
                var picked = _firstPick?.target == window.Target || _secondPick == window.Target;
                window.SetSelectedEntry(picked ? _firstPick?.entry : null);
            }

            if (_firstPick is var (first, _) && _secondPick is { } second) _pickLine.Show(FindWindow(first), FindWindow(second));
            else _pickLine.Hide();

            if (_answer != null)
            {
                hintPanel.SetActive(false);
                ShowDialogue(_answer);
                return;
            }

            // 지원자가 서류를 내기 전에는 쪽지도 보이지 않는다.
            if (dialogueGroup.gameObject.activeSelf) hintPanel.SetActive(true);
            HideDialogue();
            hintText.text = Hint();
        }

        private void ShowDialogue(string text)
        {
            HideDialogue();
            dialogueText.text = text;
            ShowDialogueChoice();
            dialogueGroup.alpha = 0f;
            dialogueGroup.gameObject.SetActive(true);
            _dialogueFade = StartCoroutine(UiTween.Fade(dialogueGroup, 1f, DialogueFadeSeconds));
        }

        private void HideDialogue()
        {
            if (_dialogueFade != null) StopCoroutine(_dialogueFade);
            _dialogueFade = null;
            dialogueGroup.gameObject.SetActive(false);
            _acquaintancePopup.Hide();
        }

        private string Hint()
        {
            if (!(_firstPick is var (target, entry))) return GameText.Get("ask.hint.start");

            // 생김새는 지원서에 없으므로 신분증에서만 고른다.
            var key = target != InspectionTarget.Roster ? "ask.hint.pick_roster" : entry.IsAppearance ? "ask.hint.pick_card" : "ask.hint.pick_paper";
            return GameText.Get(key, ("entry", entry.Label));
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

            var applicant = result.applicant.submittedDocuments;
            switch (result.outcome)
            {
                case RecruitmentOutcome.Hired:
                    yield return UiTween.ScaleFade(_portraitRect, portraitGroup, FarScale, 0f, DisappearSeconds);
                    ShowResult(() => GameText.Get("recruit.result.hired", ("name", applicant.NameText)), "recruit.result.next");
                    break;

                case RecruitmentOutcome.RejectedLeft:
                    yield return UiTween.ScaleFade(_portraitRect, portraitGroup, FarScale, 0f, DisappearSeconds);
                    ShowResult(() => GameText.Get("recruit.result.rejected", ("name", applicant.NameText)), "recruit.result.next");
                    break;

                case RecruitmentOutcome.DoppelgangerExecuted:
                    portrait.ShowMonster();
                    StartCoroutine(Flash(new Color(0.6f, 0f, 0f, 0.45f), 0.5f));
                    yield return UiTween.Shake(_portraitRect, 18f, 0.9f);
                    ShowResult(() => GameText.Get("recruit.result.berserk", ("name", applicant.NameText)), "recruit.result.execute", false);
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
            ShowResult(() => GameText.Get("recruit.result.executed"), "recruit.result.next");
        }

        /// <summary>canLeave가 false면 캠프로 돌아가는 버튼을 숨기고 확인 버튼을 가운데에 둔다 (날뛰는 도플갱어는 먼저 처리해야 한다).</summary>
        private void ShowResult(Func<string> message, string confirmKey, bool canLeave = true)
        {
            _resultMessage = message;
            _resultConfirmKey = confirmKey;
            ShowResultTexts();
            resultCampButton.gameObject.SetActive(canLeave);
            // 두 버튼은 가운데를 기준으로 좌우 대칭이다.
            var confirmRect = (RectTransform)resultConfirmButton.transform;
            var campRect = (RectTransform)resultCampButton.transform;
            confirmRect.anchoredPosition = new Vector2(canLeave ? -campRect.anchoredPosition.x : 0f, confirmRect.anchoredPosition.y);
            resultPanel.SetActive(true);
        }

        private void ShowResultTexts()
        {
            resultText.text = _resultMessage();
            resultConfirmLabel.text = GameText.Get(_resultConfirmKey);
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
            ShowFinishedTexts();
        }

        private void ShowFinishedTexts()
        {
            headerText.text = GameText.Get("recruit.waiting_none");
            finishedText.text = GameText.Get("recruit.finished", ("count", adventurerManager.Adventurers.Count));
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
            replacePopup.Open(applicant.submittedDocuments, GameSession.State.adventurers, replaced =>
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

        /// <summary>캠프와 같은 모양의 보유 용병 목록. 여기서는 보기만 한다 (상세·편성은 캠프에서).</summary>
        private void RefreshAdventurerList()
        {
            var adventurers = adventurerManager.Adventurers;
            rosterHeader.text = GameText.Get("common.roster_count", ("count", adventurers.Count), ("max", GameRules.MaxRoster));
            rosterEmptyText.gameObject.SetActive(adventurers.Count == 0);

            foreach (Transform row in rosterContent) Destroy(row.gameObject);
            foreach (var adventurer in adventurers)
                RosterRow.Create(rosterContent, adventurer);
        }
    }
}
