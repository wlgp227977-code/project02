using NotMyCompanion.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 게임 도중 Esc로 여는 창: 계속하기, 옵션, 나가기. 떠 있는 동안 게임 시간을 멈춘다.
    /// 게임을 켤 때 프리팹에서 한 번 만들어 모든 씬에서 쓰고, 시작화면에서는 열리지 않는다.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        /// <summary>Resources 폴더 안의 프리팹 이름.</summary>
        public const string PrefabName = "PauseMenu";

        [SerializeField] private GameObject dim;
        [SerializeField] private GameObject menu;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button optionsButton;
        [SerializeField] private Button quitButton;

        [SerializeField] private GameObject optionsPanel;
        [SerializeField] private Selectable optionsFirst;
        [SerializeField] private Button optionsCloseButton;

        [SerializeField] private GameObject quitPanel;
        [SerializeField] private Button quitConfirmButton;
        [SerializeField] private Button quitCancelButton;

        [SerializeField] private Button cheatButton;
        [SerializeField] private CheatPanel cheatPanel;

        private bool _isOpen;
        private GameObject _openPanel;
        private Button _openedFrom;

        // 열기 전의 상태. 닫을 때 되돌린다.
        private GameObject _previousSelection;
        private float _previousTimeScale;
        private bool _previousDeselect;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var prefab = Resources.Load<PauseMenu>(PrefabName);
            if (prefab == null)
            {
                Debug.LogError($"Resources/{PrefabName} 프리팹이 없습니다. 'Build Pause Menu'를 실행하세요.");
                return;
            }

            DontDestroyOnLoad(Instantiate(prefab).gameObject);
        }

        private void Awake()
        {
            resumeButton.onClick.AddListener(Resume);
            optionsButton.onClick.AddListener(() => OpenPanel(optionsPanel, optionsButton, optionsFirst));
            quitButton.onClick.AddListener(() => OpenPanel(quitPanel, quitButton, quitCancelButton));
            optionsCloseButton.onClick.AddListener(ClosePanel);
            quitCancelButton.onClick.AddListener(ClosePanel);
            quitConfirmButton.onClick.AddListener(SceneFlow.QuitGame);
            cheatButton.onClick.AddListener(() => cheatPanel.gameObject.SetActive(!cheatPanel.gameObject.activeSelf));
        }

        private void OnDestroy()
        {
            if (_isOpen) Time.timeScale = _previousTimeScale;
        }

        private void Update()
        {
            var input = InputModule;
            if (input == null || !input.cancel.action.WasPressedThisFrame()) return;

            if (_openPanel != null) ClosePanel();
            else if (_isOpen) Resume();
            else if (SceneManager.GetActiveScene().name != SceneFlow.TitleScene) Open(input);
        }

        private static InputSystemUIInputModule InputModule
            => EventSystem.current != null ? EventSystem.current.currentInputModule as InputSystemUIInputModule : null;

        private void Open(InputSystemUIInputModule input)
        {
            _isOpen = true;
            _previousSelection = EventSystem.current.currentSelectedGameObject;
            _previousTimeScale = Time.timeScale;
            _previousDeselect = input.deselectOnBackgroundClick;

            Time.timeScale = 0f;
            input.deselectOnBackgroundClick = false; // 빈 곳을 눌러도 키보드 선택이 풀리지 않게 한다.
            dim.SetActive(true);
            menu.SetActive(true);
            Select(resumeButton.gameObject);
        }

        /// <summary>창을 닫고 게임을 이어 간다. 열려 있지 않으면 아무 일도 하지 않는다.</summary>
        public void Resume()
        {
            if (!_isOpen) return;
            if (_openPanel != null) ClosePanel();
            _isOpen = false;
            dim.SetActive(false);
            Time.timeScale = _previousTimeScale;
            var input = InputModule;
            if (input != null) input.deselectOnBackgroundClick = _previousDeselect;
            Select(_previousSelection);
        }

        /// <summary>
        /// 치트 창의 버튼을 누른 뒤 부른다. 창이 열려 있으면 키보드로 계속 고를 수 있게 버튼을 다시 선택하고,
        /// 게임 중이면 선택을 비워 Enter로 치트가 또 눌리지 않게 한다.
        /// </summary>
        public void RestoreSelection()
        {
            if (_isOpen && _openPanel != null) return;
            Select(_isOpen ? cheatButton.gameObject : null);
        }

        private void OpenPanel(GameObject panel, Button from, Selectable first)
        {
            _openPanel = panel;
            _openedFrom = from;
            menu.SetActive(false);
            panel.SetActive(true);
            Select(first.gameObject);
        }

        private void ClosePanel()
        {
            _openPanel.SetActive(false);
            _openPanel = null;
            menu.SetActive(true);
            Select(_openedFrom.gameObject);
        }

        private static void Select(GameObject target) => EventSystem.current.SetSelectedGameObject(target);
    }
}
