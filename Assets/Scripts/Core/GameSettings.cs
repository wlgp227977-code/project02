using System;
using Unity.Localization;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace NotMyCompanion.Core
{
    /// <summary>
    /// 옵션 창의 설정(음량, 화면, 언어). 게임 저장(SaveLoadManager)과 따로 PlayerPrefs에 두어, 새 게임을 시작해도 남는다.
    /// </summary>
    public static class GameSettings
    {
        private const string VolumeKey = "settings.volume";
        private const string FullscreenKey = "settings.fullscreen";
        private const string WidthKey = "settings.width";
        private const string HeightKey = "settings.height";
        private const string LanguageKey = "settings.language";

        [NoAutoStaticsCleanup] // 이유는 GameSession을 본다.
        private static Action _languageChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlayMode() => _languageChanged = null;

        /// <summary>언어가 바뀌었음을 알린다. 코드로 글자를 넣는 화면은 이 이벤트로 글자를 다시 쓴다.</summary>
        public static event Action LanguageChanged
        {
            add => _languageChanged += value;
            remove => _languageChanged -= value;
        }

        /// <summary>전체 음량 (0~1).</summary>
        public static float Volume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
            set
            {
                PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
                AudioListener.volume = Volume;
            }
        }

        /// <summary>화면 글자의 언어. 고른 적이 없으면 LocalizationSettings의 시작 언어(영어)를 쓴다.</summary>
        public static Locale Language
        {
            get => LocalizationSettings.SelectedLocale;
            set
            {
                PlayerPrefs.SetString(LanguageKey, value.Code);
                LocalizationSettings.SelectedLocale = value;
                _languageChanged?.Invoke();
            }
        }

        public static bool Fullscreen => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0;

        public static Vector2Int Resolution
            => new Vector2Int(PlayerPrefs.GetInt(WidthKey, Screen.width), PlayerPrefs.GetInt(HeightKey, Screen.height));

        public static void SetScreen(Vector2Int resolution, bool fullscreen)
        {
            PlayerPrefs.SetInt(WidthKey, resolution.x);
            PlayerPrefs.SetInt(HeightKey, resolution.y);
            PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
            ApplyScreen();
        }

        public static void Save() => PlayerPrefs.Save();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyOnStart()
        {
            AudioListener.volume = Volume;
            if (PlayerPrefs.HasKey(WidthKey)) ApplyScreen(); // 바꾼 적이 없으면 기본 화면 그대로 둔다.
            ApplyLanguage();
        }

        private static void ApplyLanguage()
        {
            var code = PlayerPrefs.GetString(LanguageKey, "");
            var locale = code == "" ? null : LocalizationSettings.Instance.GetLocale(new LocaleIdentifier(code));
            if (locale != null) LocalizationSettings.SelectedLocale = locale;
        }

        private static void ApplyScreen()
        {
            var size = Resolution;
            var mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (Screen.width == size.x && Screen.height == size.y && Screen.fullScreenMode == mode) return;
            Screen.SetResolution(size.x, size.y, mode); // 에디터의 Game 뷰에서는 아무 일도 하지 않는다.
        }
    }
}
