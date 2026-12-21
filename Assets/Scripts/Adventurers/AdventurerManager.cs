using System;
using System.Collections.Generic;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using UnityEngine;

namespace NotMyCompanion.Adventurers
{
    /// <summary>
    /// 씬에서 보유 용병 목록을 다루는 창구. 실제 목록은 GameSession의 게임 상태에 있어서
    /// 씬이 바뀌어도 유지된다.
    /// </summary>
    public class AdventurerManager : MonoBehaviour
    {
        public IReadOnlyList<AdventurerData> Adventurers => GameSession.State.adventurers;

        /// <summary>게임 상태가 바뀔 때 (용병 추가·편성·골드 등).</summary>
        public event Action Changed;

        private void OnEnable() => GameSession.Changed += RaiseChanged;

        private void OnDisable() => GameSession.Changed -= RaiseChanged;

        public void Add(AdventurerData adventurer)
        {
            GameSession.State.AddAdventurer(adventurer);
            GameSession.NotifyChanged();
        }

        private void RaiseChanged() => Changed?.Invoke();
    }
}
