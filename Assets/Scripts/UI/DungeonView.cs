using System.Collections;
using NotMyCompanion.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 던전 화면: 암흑 속에 스테이지가 원으로 놓여 있고, 1번 스테이지에만 불이 들어와 있다.
    /// 캠프의 입구 연출(DungeonEntrance)이 검은 화면으로 끝나므로 검은 화면에서 서서히 밝아진다.
    /// </summary>
    public class DungeonView : MonoBehaviour
    {
        private const float FadeInDuration = 0.8f;

        [Tooltip("스테이지를 나타내는 원. 1번 스테이지부터 순서대로")]
        [SerializeField] private Image[] stageCircles = new Image[0];
        [Tooltip("불이 켜진 스테이지 둘레로 번지는 빛")]
        [SerializeField] private Image[] stageLights = new Image[0];
        [SerializeField] private Button campButton;
        [SerializeField] private CanvasGroup blackout;

        private void Awake()
        {
            // 임시 도형은 씬에 저장되지 않아 실행할 때 넣는다.
            foreach (var circle in stageCircles) circle.sprite = PlaceholderSprites.Circle;
            foreach (var glow in stageLights) glow.sprite = PlaceholderSprites.Glow;
            campButton.onClick.AddListener(SceneFlow.GoToCamp);
            blackout.alpha = 1f;
        }

        private IEnumerator Start()
        {
            yield return UiTween.Fade(blackout, 0f, FadeInDuration);
            blackout.gameObject.SetActive(false);
        }
    }
}
