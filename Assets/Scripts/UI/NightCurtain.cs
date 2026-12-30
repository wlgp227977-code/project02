using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NotMyCompanion.UI
{
    /// <summary>하룻밤이 지나는 연출. 화면이 어두워지고, 며칠째인지 보여 준 뒤 다시 밝아진다.</summary>
    public class NightCurtain : MonoBehaviour
    {
        private const float DarkenTime = 0.7f;
        private const float HoldTime = 1f;
        private const float BrightenTime = 0.6f;

        [Tooltip("화면을 검게 덮는 그림. 연출 중에는 클릭도 막는다")]
        [SerializeField] private CanvasGroup curtain;
        [SerializeField] private TMP_Text dayText;

        public bool IsPlaying { get; private set; }

        private void Awake() => curtain.gameObject.SetActive(false);

        /// <param name="onDark">화면이 완전히 어두워졌을 때 부른다. 보여 줄 날짜를 돌려받는다.</param>
        /// <param name="onDawn">다시 밝아지기 직전에 부른다.</param>
        public void Play(Func<string> onDark, Action onDawn)
        {
            if (IsPlaying) return;
            IsPlaying = true;
            SoundPlayer.Play(SoundEffect.PassNight);
            EventSystem.current.SetSelectedGameObject(null); // 연출 중에 키보드로 뒤의 버튼을 누르지 못하게 한다.
            StartCoroutine(Pass(onDark, onDawn));
        }

        private IEnumerator Pass(Func<string> onDark, Action onDawn)
        {
            dayText.text = "";
            curtain.alpha = 0f;
            curtain.gameObject.SetActive(true);
            yield return UiTween.Fade(curtain, 1f, DarkenTime);
            dayText.text = onDark();
            yield return new WaitForSeconds(HoldTime);
            onDawn();
            yield return UiTween.Fade(curtain, 0f, BrightenTime);
            curtain.gameObject.SetActive(false);
            IsPlaying = false;
        }
    }
}
