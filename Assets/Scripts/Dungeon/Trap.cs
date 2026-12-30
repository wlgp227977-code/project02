using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Data;

namespace NotMyCompanion.Dungeon
{
    public enum TrapState
    {
        /// <summary>아직 작동한다.</summary>
        Armed,
        Disarmed,

        /// <summary>파티를 다치게 하고 끝났다.</summary>
        Sprung,
    }

    /// <summary>방의 길바닥에 놓인 가시 함정 (docs/dungeon-structure.md 6장). 밟기 전에 해제하지 않으면 반드시 걸린다.</summary>
    public sealed class Trap
    {
        // 확률과 수치는 모두 임시값이다.
        internal const double RoomChance = 0.35;
        private const int Damage = 15;
        private const int Stress = 10;

        // 놓이는 범위 (방의 가로 위치). 들어서자마자 밟지 않고, 적을 만나기 전에 밟거나 해제하게 된다.
        private const float MinPosition = 2.5f;
        private const float MaxPosition = 7f;

        /// <summary>방에서의 가로 위치. 함정의 가운데다.</summary>
        public float Position { get; }

        public TrapState State { get; private set; } = TrapState.Armed;

        internal Trap(float position)
        {
            Position = position;
        }

        internal static Trap Create(Random rng) => new Trap(MinPosition + (float)rng.NextDouble() * (MaxPosition - MinPosition));

        /// <summary>함정을 밟는다. 맨 앞 용병이 다치고 모두가 놀란다. 바뀐 용병만 돌려준다.</summary>
        /// <param name="party">1열부터 순서대로.</param>
        internal IReadOnlyList<MemberChange> Spring(IReadOnlyList<AdventurerData> party, bool isDark)
        {
            Finish(TrapState.Sprung);
            return party.Select((member, index) =>
                    new MemberChange(member, index == 0 ? -MemberChange.Hurt(member, Damage) : 0, MemberChange.Frighten(member, Stress, isDark)))
                .Where(change => change.Health != 0 || change.Stress != 0)
                .ToList();
        }

        internal void Disarm() => Finish(TrapState.Disarmed);

        private void Finish(TrapState state)
        {
            if (State != TrapState.Armed) throw new InvalidOperationException("이미 끝난 함정입니다.");
            State = state;
        }
    }
}
