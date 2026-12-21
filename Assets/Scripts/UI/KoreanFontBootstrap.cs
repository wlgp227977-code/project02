using System.Collections.Generic;
using TMPro;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// TMP 기본 폰트에는 한글 글리프가 없으므로, 실행 시 OS에 설치된 한글 폰트로
    /// 동적 폰트 에셋을 만들어 TMP 전역 Fallback에 추가한다.
    /// 폰트 파일을 프로젝트에 포함하지 않는다 (PC 빌드 전용, 최종 폰트는 아트 스타일과 함께 결정).
    /// </summary>
    public static partial class KoreanFontBootstrap
    {
        private static readonly string[] CandidateFamilies = { "Malgun Gothic", "맑은 고딕", "Gulim", "굴림" };

        [AutoStaticsCleanup]
        private static TMP_FontAsset _fontAsset;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (_fontAsset != null) return;

            foreach (var family in CandidateFamilies)
            {
                _fontAsset = TMP_FontAsset.CreateFontAsset(family, "Regular");
                if (_fontAsset != null) break;
            }

            if (_fontAsset == null)
            {
                Debug.LogWarning("한글 OS 폰트를 찾지 못했습니다. 한글이 표시되지 않을 수 있습니다.");
                return;
            }

            // 씬 로드 시 참조되지 않은 에셋 언로드로 머티리얼·아틀라스가 파괴되지 않도록 보호한다.
            _fontAsset.name = "Korean OS Fallback (runtime)";
            _fontAsset.hideFlags = HideFlags.DontSave;
            _fontAsset.material.hideFlags = HideFlags.DontSave;
            foreach (var atlas in _fontAsset.atlasTextures)
            {
                if (atlas != null)
                    atlas.hideFlags = HideFlags.DontSave;
            }

            if (TMP_Settings.instance == null)
            {
                Debug.LogWarning("TMP Settings가 없습니다. TMP Essential Resources를 가져와야 합니다.");
                return;
            }

            if (TMP_Settings.fallbackFontAssets == null)
                TMP_Settings.fallbackFontAssets = new List<TMP_FontAsset>();
            if (!TMP_Settings.fallbackFontAssets.Contains(_fontAsset))
                TMP_Settings.fallbackFontAssets.Add(_fontAsset);

            // 에디터에서 Play 모드를 끝낼 때 TMP Settings 에셋에 런타임 폰트 참조가 남지 않게 한다.
            Application.quitting += RemoveFallback;
        }

        private static void RemoveFallback()
        {
            Application.quitting -= RemoveFallback;
            if (_fontAsset != null && TMP_Settings.instance != null && TMP_Settings.fallbackFontAssets != null)
                TMP_Settings.fallbackFontAssets.Remove(_fontAsset);
            _fontAsset = null;
        }
    }
}
