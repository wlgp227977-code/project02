using System;
using NotMyCompanion.UI;
using UnityEditor;
using UnityEngine;

namespace NotMyCompanion.EditorTools
{
    /// <summary>배경음악 파일의 임포트 설정을 맞추고, 화면마다 틀 곡을 담은 프리팹(MusicPlayer)을 만든다.</summary>
    public static class MusicPlayerBuilder
    {
        private const string PrefabPath = "Assets/Resources/" + MusicPlayer.PrefabName + ".prefab";
        private const string MusicFolder = "Assets/Imported/SFX/BGM/";

        // volume: 곡마다 녹음된 크기가 달라 비슷하게 들리도록 맞춘다. 전투만 조금 크게 한다.
        // endTime: MusicPlayer의 설명을 본다.
        private static readonly (MusicTrack track, string file, float volume, float endTime)[] Tracks =
        {
            (MusicTrack.Camp, "FracturedKeys_Loop01_AmbientPiano.wav", 0.7f, 0f),
            (MusicTrack.Stage, "Dungeon background.mp3", 0.2f, 0f),
            (MusicTrack.Battle, "battle.mp3", 0.23f, 158.25f),
        };

        [MenuItem("Tools/Not my Companion/21. Build Music Player")]
        public static string Build()
        {
            var go = new GameObject(MusicPlayer.PrefabName) { hideFlags = HideFlags.HideInHierarchy };
            try
            {
                var so = new SerializedObject(go.AddComponent<MusicPlayer>());
                var entries = so.FindProperty("entries");
                entries.arraySize = Tracks.Length;
                for (var i = 0; i < Tracks.Length; i++)
                {
                    var entry = entries.GetArrayElementAtIndex(i);
                    entry.FindPropertyRelative("track").intValue = (int)Tracks[i].track;
                    entry.FindPropertyRelative("clip").objectReferenceValue = ImportMusic(MusicFolder + Tracks[i].file);
                    entry.FindPropertyRelative("volume").floatValue = Tracks[i].volume;
                    entry.FindPropertyRelative("endTime").floatValue = Tracks[i].endTime;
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

        /// <summary>긴 곡은 메모리에 통째로 풀지 않고 조금씩 읽어 튼다.</summary>
        private static AudioClip ImportMusic(string path)
        {
            if (AssetImporter.GetAtPath(path) is not AudioImporter importer)
                throw new InvalidOperationException($"Music file not found: {path}");

            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
