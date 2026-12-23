using NotMyCompanion.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>시작화면: 게임 시작, 옵션 창, 종료 확인 창. 마우스와 키보드로 모두 고를 수 있다.</summary>
    public class TitleView : MonoBehaviour
    {
        [SerializeField] private InputSystemUIInputModule inputModule;
        [SerializeField] private CanvasGroup menu;
        [SerializeField] private Button startButton;
        [SerializeField] private Button optionsButton;
        [SerializeField] private Button quitButton;

        [SerializeField] private GameObject optionsPanel;
        [SerializeField] private Selectable optionsFirst;
        [SerializeField] private Button optionsCloseButton;

        [SerializeField] private GameObject quitPanel;
        [SerializeField] private Button quitConfirmButton;
        [SerializeField] private Button quitCancelButton;

        private GameObject _openPanel;
        private Button _openedFrom;

        private void Awake()
        {
            // 저장이 있으면 이어서, 없으면 새 게임으로 시작한다 (GameSession이 처음 쓰일 때 정한다).
            startButton.onClick.AddListener(SceneFlow.GoToCamp);
            optionsButton.onClick.AddListener(() => Open(optionsPanel, optionsButton, optionsFirst));
            quitButton.onClick.AddListener(() => Open(quitPanel, quitButton, quitCancelButton));
            optionsCloseButton.onClick.AddListener(Close);
            quitCancelButton.onClick.AddListener(Close);
            quitConfirmButton.onClick.AddListener(Quit);
        }

        private void Start() => Select(startButton);

        private void Update()
        {
            if (_openPanel != null && inputModule.cancel.action.WasPressedThisFrame()) Close();
        }

        private void Open(GameObject panel, Button from, Selectable first)
        {
            _openPanel = panel;
            _openedFrom = from;
            menu.interactable = false; // 방향키로 뒤에 가려진 메뉴가 선택되지 않게 한다.
            panel.SetActive(true);
            Select(first);
        }

        private void Close()
        {
            _openPanel.SetActive(false);
            _openPanel = null;
            menu.interactable = true;
            Select(_openedFrom);
        }

        private static void Select(Selectable target) => EventSystem.current.SetSelectedGameObject(target.gameObject);

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
