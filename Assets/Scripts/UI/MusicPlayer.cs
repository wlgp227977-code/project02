using System;
using NotMyCompanion.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NotMyCompanion.UI
{
    public enum MusicTrack
    {
        None,
        Camp,
        Stage,
        Battle,
    }

    /// <summary>
    /// 배경음악. 게임을 켤 때 프리팹에서 한 번 만들어 모든 씬에서 쓰고, 화면이 바뀌면 곡을 서서히 바꾼다.
    /// 씬마다 정해진 곡을 틀고, 던전 씬 안에서 스테이지에 드나들거나 전투가 시작되고 끝날 때는 DungeonView가 Play로 바꾼다.
    /// 전체 음량은 GameSettings가 AudioListener로 조절한다.
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        /// <summary>Resources 폴더 안의 프리팹 이름.</summary>
        public const string PrefabName = "MusicPlayer";

        private const float FadeDuration = 1.5f;

        [Serializable]
        private class Entry
        {
            public MusicTrack track;
            public AudioClip clip;
            [Tooltip("곡마다 다른 크기를 맞추는 음량")]
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("곡이 끝나는 시각 (초). 파일 끝에 무음이 길면 여기서 처음으로 돌아간다. 0이면 파일 끝까지 튼다.")]
            public float endTime;

            [NonSerialized] public AudioSource Source;
        }

        [SerializeField] private Entry[] entries = new Entry[0];

        [NoAutoStaticsCleanup] // 이유는 GameSession을 본다.
        private static MusicPlayer _instance;

        private AudioListener _listener;
        private MusicTrack _current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlayMode() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var prefab = Resources.Load<MusicPlayer>(PrefabName);
            if (prefab == null)
            {
                Debug.LogError($"Resources/{PrefabName} 프리팹이 없습니다. 'Build Music Player'를 실행하세요.");
                return;
            }

            _instance = Instantiate(prefab);
            DontDestroyOnLoad(_instance.gameObject);
        }

        /// <summary>곡을 바꾼다. 이미 나오는 곡이면 그대로 둔다.</summary>
        public static void Play(MusicTrack track)
        {
            if (_instance != null) _instance._current = track;
        }

        private void Awake()
        {
            _listener = gameObject.AddComponent<AudioListener>();
            foreach (var entry in entries)
            {
                entry.Source = gameObject.AddComponent<AudioSource>();
                entry.Source.playOnAwake = false;
                entry.Source.clip = entry.clip;
                entry.Source.loop = true;
                entry.Source.volume = 0f;
            }

            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single); // 첫 씬은 이미 불러온 뒤다.
        }

        private void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // AudioListener는 하나만 있어야 한다. 시작화면의 카메라에는 있고 다른 씬에는 없다.
            var sceneCamera = Camera.main;
            _listener.enabled = sceneCamera == null || !sceneCamera.TryGetComponent<AudioListener>(out _);
            _current = TrackOf(scene.name);
        }

        /// <summary>씬에 들어왔을 때 트는 곡. 시작화면, 모집 천막, 스테이지 선택 화면에서도 캠프의 곡이 이어진다.</summary>
        private static MusicTrack TrackOf(string sceneName) => sceneName switch
        {
            SceneFlow.TitleScene => MusicTrack.Camp,
            SceneFlow.CampScene => MusicTrack.Camp,
            SceneFlow.RecruitmentScene => MusicTrack.Camp,
            SceneFlow.DungeonScene => MusicTrack.Camp,
            _ => MusicTrack.None,
        };

        private void Update()
        {
            // 게임을 멈춘 동안에도 곡이 바뀌게 한다. 씬을 불러오느라 오래 걸린 프레임에 음량이 튀지 않게 막는다.
            var step = Mathf.Min(Time.unscaledDeltaTime, 0.1f) / FadeDuration;
            foreach (var entry in entries)
            {
                var source = entry.Source;
                var isCurrent = entry.track == _current;
                if (isCurrent && !source.isPlaying) source.Play();
                if (entry.endTime > 0f && source.time >= entry.endTime) source.time = 0f;
                source.volume = Mathf.MoveTowards(source.volume, isCurrent ? entry.volume : 0f, step * entry.volume);
                if (!isCurrent && source.isPlaying && source.volume <= 0f) source.Stop(); // 다시 틀면 처음부터 나온다.
            }
        }
    }
}
