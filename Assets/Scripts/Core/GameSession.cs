using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace NotMyCompanion.Core
{
    /// <summary>
    /// 현재 게임 상태를 들고 있는 곳. 씬이 바뀌어도 유지된다.
    /// 처음 접근할 때 저장 파일을 불러오고, 없으면 새 게임으로 시작한다.
    /// </summary>
    /// <remarks>
    /// 이 프로젝트는 도메인 리로드 없이 Play 모드에 들어간다. 자동 정리([AutoStaticsCleanup])는
    /// 씬 오브젝트가 이벤트를 구독한 뒤에 실행될 수 있어 구독이 지워지므로 쓰지 않고,
    /// 씬을 불러오기 전(SubsystemRegistration)에 직접 비운다.
    /// </remarks>
    public static class GameSession
    {
        [NoAutoStaticsCleanup]
        private static GameState _state;

        [NoAutoStaticsCleanup]
        private static Action _changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlayMode()
        {
            _state = null;
            _changed = null;
        }

        public static GameState State
        {
            get
            {
                if (_state == null) Load();
                return _state;
            }
        }

        /// <summary>상태가 바뀌었음을 알린다. 화면은 이 이벤트로 다시 그린다.</summary>
        public static event Action Changed
        {
            add => _changed += value;
            remove => _changed -= value;
        }

        /// <summary>저장 파일에서 다시 불러온다. 없거나 읽을 수 없으면 새 게임.</summary>
        public static void Load()
        {
            _state = SaveLoadManager.TryLoad(out var loaded) ? loaded : GameState.CreateNew();
            NotifyChanged();
        }

        /// <summary>바뀐 상태를 알리고 저장한다. 저장에 실패해도 게임은 계속된다 (오류는 로그로 남는다).</summary>
        public static void Commit()
        {
            NotifyChanged();
            SaveLoadManager.Save(State);
        }

        /// <summary>저장을 지우고 새 게임으로 시작한다.</summary>
        public static void StartNewGame()
        {
            SaveLoadManager.Delete();
            _state = GameState.CreateNew();
            NotifyChanged();
        }

        public static void NotifyChanged() => _changed?.Invoke();
    }
}
