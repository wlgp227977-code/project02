using System;
using System.IO;
using UnityEngine;

namespace NotMyCompanion.Core
{
    /// <summary>JSON 파일로 게임 상태(GameState)를 저장하고 불러온다.</summary>
    public static class SaveLoadManager
    {
        private const string FileName = "save.json";

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        public static void Save(GameState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));

            state.version = GameState.CurrentVersion;
            var json = JsonUtility.ToJson(state, true);

            // 임시 파일에 쓴 뒤 교체해서, 쓰는 도중에 종료돼도 기존 저장이 깨지지 않게 한다.
            var tempPath = SavePath + ".tmp";
            File.WriteAllText(tempPath, json);
            if (File.Exists(SavePath))
                File.Replace(tempPath, SavePath, null);
            else
                File.Move(tempPath, SavePath);
        }

        public static bool TryLoad(out GameState state)
        {
            state = null;
            if (!File.Exists(SavePath)) return false;

            try
            {
                state = FromJson(File.ReadAllText(SavePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"저장 파일을 읽지 못했습니다: {SavePath}\n{e.Message}");
                return false;
            }

            return state != null;
        }

        /// <summary>저장 JSON을 읽어 현재 버전 구조로 바꾼다. 이전 버전(M1의 버전 1)도 읽을 수 있다.</summary>
        public static GameState FromJson(string json)
        {
            var state = JsonUtility.FromJson<GameState>(json);
            if (state == null) return null;

            if (state.version > GameState.CurrentVersion)
                Debug.LogWarning($"더 새로운 버전({state.version})의 저장 파일입니다. 알 수 없는 내용은 무시합니다.");
            else if (state.version < GameState.CurrentVersion)
                state.MigrateFrom(state.version);

            state.Normalize();
            return state;
        }

        public static void Delete()
        {
            if (File.Exists(SavePath))
                File.Delete(SavePath);
        }
    }
}
