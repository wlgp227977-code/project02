using System;
using NotMyCompanion.UI;
using UnityEditor;
using UnityEngine;

namespace NotMyCompanion.EditorTools
{
    /// <summary>효과음 파일의 임포트 설정을 맞추고, 상황마다 낼 소리를 담은 프리팹(SoundPlayer)을 만든다.</summary>
    public static class SoundPlayerBuilder
    {
        private const string PrefabPath = "Assets/Resources/" + SoundPlayer.PrefabName + ".prefab";
        private const string SoundFolder = "Assets/Imported/SFX/sfx/";

        // volume: 배경음악보다 조금 크게 들리도록 소리마다 맞춘다. 전투 음악이 커서 공격이 가장 크다.
        private static readonly (SoundEffect effect, string file, float volume)[] Sounds =
        {
            (SoundEffect.SkeletonAttack, "해골공격.wav", 0.6f),
            (SoundEffect.WraithAttack, "망령공격.wav", 0.45f),
            (SoundEffect.GravediggerAttack, "묘지기공격.wav", 0.5f),
            (SoundEffect.EquipWeapon, "무기착용.wav", 0.7f),
            (SoundEffect.EquipArmor, "방어구착용.wav", 0.4f),
            (SoundEffect.EquipTrinket, "장신구착용.wav", 0.35f),
            (SoundEffect.OpenDoor, "상자열림.wav", 0.6f), // 문과 상자는 파일 이름과 반대로 쓰는 편이 더 어울려 일부러 바꿨다.
            (SoundEffect.OpenChest, "문열리는소리.wav", 0.6f),
            (SoundEffect.SpringTrap, "함정발동.ogg", 0.5f),
            (SoundEffect.PassNight, "하룻밤넘기는소리.wav", 0.4f),
        };

        [MenuItem("Tools/Not my Companion/22. Build Sound Player")]
        public static string Build()
        {
            var go = new GameObject(SoundPlayer.PrefabName) { hideFlags = HideFlags.HideInHierarchy };
            try
            {
                var so = new SerializedObject(go.AddComponent<SoundPlayer>());
                var entries = so.FindProperty("entries");
                entries.arraySize = Sounds.Length;
                for (var i = 0; i < Sounds.Length; i++)
                {
                    var entry = entries.GetArrayElementAtIndex(i);
                    entry.FindPropertyRelative("effect").intValue = (int)Sounds[i].effect;
                    entry.FindPropertyRelative("clip").objectReferenceValue = ImportSound(SoundFolder + Sounds[i].file);
                    entry.FindPropertyRelative("volume").floatValue = Sounds[i].volume;
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                go.hideFlags = HideFlags.None;
                PrefabUtility.SaveAsPrefabAsset(go, PrefabPath, out var saved);
                if (!saved) throw new InvalidOperationException($"Failed to save prefab {PrefabPath}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }

            return $"Built {PrefabPath}";
        }

        /// <summary>모노로 합치면 가장 큰 곳이 같아지도록 유니티가 크기를 맞춘다 (Normalize, 기본값). 아주 작게 녹음된 파일도 들리게 된다.</summary>
        private static AudioClip ImportSound(string path)
        {
            if (AssetImporter.GetAtPath(path) is not AudioImporter importer)
                throw new InvalidOperationException($"Sound file not found: {path}");

            importer.forceToMono = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
