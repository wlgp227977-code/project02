using UnityEngine;
using UnityEngine.SceneManagement;

namespace NotMyCompanion.Core
{
    /// <summary>
    /// 씬 이동. 게임 상태는 GameSession에 있으므로 씬을 바꿔도 유지된다.
    /// 씬 이름은 Build Profiles의 씬 목록과 같아야 한다.
    /// </summary>
    public static class SceneFlow
    {
        public const string TitleScene = "Title";
        public const string CampScene = "Camp";
        public const string RecruitmentScene = "Recruitment";
        public const string DungeonScene = "Dungeon";

        public static void GoToCamp() => SceneManager.LoadScene(CampScene);

        public static void GoToRecruitment() => SceneManager.LoadScene(RecruitmentScene);

        public static void GoToDungeon() => SceneManager.LoadScene(DungeonScene);

        /// <summary>게임을 끝낸다. 에디터에서는 Play 모드를 끝낸다.</summary>
        public static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
