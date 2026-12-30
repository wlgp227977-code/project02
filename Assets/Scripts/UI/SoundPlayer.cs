using System;
using NotMyCompanion.Combat;
using NotMyCompanion.Data;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace NotMyCompanion.UI
{
    public enum SoundEffect
    {
        SkeletonAttack,
        WraithAttack,
        GravediggerAttack,
        EquipWeapon,
        EquipArmor,
        EquipTrinket,
        OpenDoor,
        OpenChest,
        SpringTrap,
        PassNight,
    }

    /// <summary>
    /// 효과음. 게임을 켤 때 프리팹에서 한 번 만들어 모든 씬에서 쓴다. 씬이 바뀌어도 나오던 소리는 끊기지 않는다.
    /// 전체 음량은 GameSettings가 AudioListener로 조절한다.
    /// </summary>
    public class SoundPlayer : MonoBehaviour
    {
        /// <summary>Resources 폴더 안의 프리팹 이름.</summary>
        public const string PrefabName = "SoundPlayer";

        [Serializable]
        private class Entry
        {
            public SoundEffect effect;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 1f;
        }

        [SerializeField] private Entry[] entries = new Entry[0];

        [NoAutoStaticsCleanup] // 이유는 GameSession을 본다.
        private static SoundPlayer _instance;

        private AudioSource _source;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlayMode() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var prefab = Resources.Load<SoundPlayer>(PrefabName);
            if (prefab == null)
            {
                Debug.LogError($"Resources/{PrefabName} 프리팹이 없습니다. 'Build Sound Player'를 실행하세요.");
                return;
            }

            _instance = Instantiate(prefab);
            DontDestroyOnLoad(_instance.gameObject);
        }

        /// <summary>소리를 한 번 낸다. 나오던 소리와 겹쳐도 끊지 않는다.</summary>
        public static void Play(SoundEffect effect)
        {
            if (_instance == null) return;
            var entry = Array.Find(_instance.entries, each => each.effect == effect);
            if (entry != null && entry.clip != null) _instance._source.PlayOneShot(entry.clip, entry.volume);
        }

        /// <summary>적이 공격하는 소리. 아직 소리가 없는 적은 조용하다.</summary>
        public static void PlayAttack(EnemyKind enemy)
        {
            switch (enemy)
            {
                case EnemyKind.SkeletonSoldier:
                case EnemyKind.SkeletonArcher:
                    Play(SoundEffect.SkeletonAttack);
                    break;
                case EnemyKind.Wraith:
                    Play(SoundEffect.WraithAttack);
                    break;
                case EnemyKind.Gravedigger:
                    Play(SoundEffect.GravediggerAttack);
                    break;
            }
        }

        public static void PlayEquip(EquipmentKind kind) => Play(kind switch
        {
            EquipmentKind.Weapon => SoundEffect.EquipWeapon,
            EquipmentKind.Armor => SoundEffect.EquipArmor,
            EquipmentKind.Trinket => SoundEffect.EquipTrinket,
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        });

        private void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
        }
    }
}
