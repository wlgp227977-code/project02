using System;
using System.Collections.Generic;
using System.IO;
using NotMyCompanion.Data;
using UnityEngine;

namespace NotMyCompanion.Core
{
    /// <summary>저장 파일 내용. 필드를 추가할 때는 version을 올린다.</summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int nextApplicantIndex;
        public List<AdventurerData> adventurers = new List<AdventurerData>();
    }

    /// <summary>JSON 파일로 게임 데이터를 저장하고 불러온다.</summary>
    public static class SaveLoadManager
    {
        private const string FileName = "save.json";

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        public static void Save(SaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));

            data.version = SaveData.CurrentVersion;
            var json = JsonUtility.ToJson(data, true);

            // 임시 파일에 쓴 뒤 교체해서, 쓰는 도중에 종료돼도 기존 저장이 깨지지 않게 한다.
            var tempPath = SavePath + ".tmp";
            File.WriteAllText(tempPath, json);
            if (File.Exists(SavePath))
                File.Replace(tempPath, SavePath, null);
            else
                File.Move(tempPath, SavePath);
        }

        public static bool TryLoad(out SaveData data)
        {
            data = null;
            if (!File.Exists(SavePath)) return false;

            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"저장 파일을 읽지 못했습니다: {SavePath}\n{e.Message}");
                return false;
            }

            if (data == null) return false;
            if (data.adventurers == null) data.adventurers = new List<AdventurerData>();
            return true;
        }

        public static void Delete()
        {
            if (File.Exists(SavePath))
                File.Delete(SavePath);
        }
    }
}
