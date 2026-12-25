using System.Collections.Generic;
using NotMyCompanion.Core;
using TMPro;
using Unity.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>옵션 창: 전체 음량, 전체 화면, 해상도, 언어. 바꾸는 즉시 적용하고, 닫을 때 저장한다.</summary>
    public class OptionsPanel : MonoBehaviour
    {
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Text volumeText;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Button previousResolutionButton;
        [SerializeField] private Button nextResolutionButton;
        [SerializeField] private TMP_Text resolutionText;

        // 게임 도중에는 이미 만들어진 글자가 바뀌지 않으므로 언어는 시작화면에서만 고른다. Esc 창에서는 비어 있다.
        [SerializeField] private Button previousLanguageButton;
        [SerializeField] private Button nextLanguageButton;
        [SerializeField] private TMP_Text languageText;

        private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
        private int _index;

        private void Awake()
        {
            volumeSlider.onValueChanged.AddListener(SetVolume);
            fullscreenToggle.onValueChanged.AddListener(_ => ApplyScreen());
            previousResolutionButton.onClick.AddListener(() => StepResolution(-1));
            nextResolutionButton.onClick.AddListener(() => StepResolution(1));
            if (languageText == null) return;
            previousLanguageButton.onClick.AddListener(() => StepLanguage(-1));
            nextLanguageButton.onClick.AddListener(() => StepLanguage(1));
        }

        private void OnEnable()
        {
            volumeSlider.SetValueWithoutNotify(GameSettings.Volume);
            ShowVolume();
            fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);
            ListResolutions();
            ShowResolution();
            if (languageText != null) ShowLanguage();
        }

        private void OnDisable() => GameSettings.Save();

        /// <summary>모니터가 지원하는 크기를 작은 것부터 모은다. 주사율만 다른 것은 하나로 합친다.</summary>
        private void ListResolutions()
        {
            _resolutions.Clear();
            foreach (var resolution in Screen.resolutions)
            {
                var size = new Vector2Int(resolution.width, resolution.height);
                if (!_resolutions.Contains(size)) _resolutions.Add(size);
            }

            var current = GameSettings.Resolution;
            if (!_resolutions.Contains(current)) _resolutions.Add(current);
            _resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            _index = _resolutions.IndexOf(current);
        }

        private void SetVolume(float value)
        {
            GameSettings.Volume = value;
            ShowVolume();
        }

        private void StepResolution(int step)
        {
            // 끝에서 버튼을 끄면 키보드 선택이 갈 곳을 잃으므로 처음과 끝을 잇는다.
            _index = (_index + step + _resolutions.Count) % _resolutions.Count;
            ShowResolution();
            ApplyScreen();
        }

        private void StepLanguage(int step)
        {
            var locales = LocalizationSettings.Instance.AvailableLocales;
            var index = 0;
            for (var i = 0; i < locales.Count; i++)
                if (locales[i].Code == GameSettings.Language.Code) index = i;
            GameSettings.Language = locales[(index + step + locales.Count) % locales.Count];
            ShowLanguage();
        }

        private void ApplyScreen() => GameSettings.SetScreen(_resolutions[_index], fullscreenToggle.isOn);

        private void ShowVolume() => volumeText.text = $"{Mathf.RoundToInt(volumeSlider.value * 100f)}%";

        private void ShowLanguage() => languageText.text = GameSettings.Language.LocaleName;

        private void ShowResolution() => resolutionText.text = $"{_resolutions[_index].x} x {_resolutions[_index].y}";
    }
}
