using System;
using System.IO;
using UnityEngine;

namespace NotMyCompanion.Core
{
    /// <summary>
    /// JSON 파일로 게임 상태(GameState)를 저장하고 불러온다.
    /// 저장: 임시 파일에 쓴 뒤 교체하고, 바로 전 저장은 .bak으로 남긴다.
    /// 불러오기: 저장 파일 → (저장 파일이 없을 때) 쓰다 만 임시 파일 → .bak 순서로 시도한다.
    /// 읽을 수 없는 저장 파일은 지우지 않고 이름을 바꿔 남겨 둔다.
    /// </summary>
    public static class SaveLoadManager
    {
        private const string FileName = "save.json";

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);
        public static string BackupPath => SavePath + ".bak";
        private static string TempPath => SavePath + ".tmp";

        /// <summary>저장한다. 디스크 오류 등으로 실패하면 게임은 계속하고 false를 돌려준다.</summary>
        public static bool Save(GameState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
                state.version = GameState.CurrentVersion;
                File.WriteAllText(TempPath, JsonUtility.ToJson(state, true));

                // 쓰는 도중에 꺼져도 기존 저장이 깨지지 않도록 다 쓴 뒤에 교체한다.
                if (!File.Exists(SavePath))
                {
                    File.Move(TempPath, SavePath);
                    return true;
                }

                try
                {
                    File.Replace(TempPath, SavePath, BackupPath);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    // 백업 파일이 잠겨 교체가 계속 실패하면 저장이 매번 사라진다. 백업 없이라도 새 저장을 덮어쓴다.
                    Debug.LogWarning($"백업을 남기지 못해 백업 없이 저장합니다: {e.Message}");
                    File.Copy(TempPath, SavePath, true);
                    File.Delete(TempPath);
                }
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"게임을 저장하지 못했습니다: {SavePath}\n{e.Message}");
                return false;
            }
        }

        /// <summary>저장을 불러온다. 쓸 수 있는 저장이 하나도 없으면 false.</summary>
        public static bool TryLoad(out GameState state)
        {
            if (TryLoadFile(SavePath, out state)) return true;

            // 임시 파일에 다 쓰고 교체하기 직전에 꺼졌다면 임시 파일이 가장 최근 저장이다.
            if (!File.Exists(SavePath) && TryLoadFile(TempPath, out state))
            {
                Debug.LogWarning("저장 도중 종료된 임시 저장 파일에서 불러왔습니다.");
                return true;
            }

            if (TryLoadFile(BackupPath, out state))
            {
                Debug.LogWarning("저장 파일을 읽을 수 없어 바로 전 저장(.bak)에서 불러왔습니다.");
                return true;
            }

            return false;
        }

        private static bool TryLoadFile(string path, out GameState state)
        {
            state = null;
            if (!File.Exists(path)) return false;

            string json;
            try
            {
                json = File.ReadAllText(path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // 다른 프로그램이 잠시 잡고 있는 등 읽기 자체가 실패한 것은 파일이 깨진 것이 아니므로 그대로 둔다.
                Debug.LogWarning($"저장 파일을 열지 못했습니다: {path}\n{e.Message}");
                return false;
            }

            try
            {
                state = FromJson(json);
                if (state != null) return true;
                throw new InvalidDataException("내용이 비어 있습니다.");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"저장 파일을 읽지 못했습니다: {path}\n{e.Message}");
                KeepCorrupt(path);
                return false;
            }
        }

        /// <summary>읽을 수 없는 파일은 덮어쓰이지 않도록 이름을 바꿔 둔다.</summary>
        private static void KeepCorrupt(string path)
        {
            try
            {
                var target = $"{path}.corrupt-{DateTime.Now:yyyyMMdd-HHmmss}";
                File.Move(path, target);
                Debug.LogWarning($"읽을 수 없는 저장 파일을 {target}(으)로 옮겨 두었습니다.");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"읽을 수 없는 저장 파일을 옮기지 못했습니다: {e.Message}");
            }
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

        /// <summary>
        /// 저장과 백업, 임시 파일을 지운다 (읽을 수 없어 옮겨 둔 파일은 남긴다).
        /// 하나를 지우지 못해도 나머지는 계속 지운다. 남은 파일은 다음 저장이 덮어쓴다.
        /// </summary>
        public static void Delete()
        {
            foreach (var path in new[] { BackupPath, TempPath, SavePath })
            {
                try
                {
                    if (File.Exists(path))
                        File.Delete(path);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    Debug.LogError($"저장 파일을 지우지 못했습니다: {path}\n{e.Message}");
                }
            }
        }
    }
}
