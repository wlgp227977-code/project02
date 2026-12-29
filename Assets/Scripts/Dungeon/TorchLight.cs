using System;
using NotMyCompanion.Core;

namespace NotMyCompanion.Dungeon
{
    /// <summary>탐험 한 번의 불빛 (docs/dungeon-structure.md 8장). 가득 찬 채로 시작해 시간이 지나면 타들어 간다.</summary>
    public sealed class TorchLight
    {
        public const float Max = 100f;

        /// <summary>지금 밝기 (0~Max).</summary>
        public float Level { get; private set; } = Max;

        /// <summary>지금 밝기의 비율 (0~1).</summary>
        public float Ratio => Level / Max;

        public bool IsFull => Level >= Max;

        /// <summary>어두워서 파티가 불리한지 (docs/dungeon-structure.md 8장).</summary>
        public bool IsDark => Level <= GameRules.DarkLevel;

        /// <summary>seconds초 동안 탄다.</summary>
        public void Burn(float seconds)
        {
            if (seconds < 0f) throw new ArgumentOutOfRangeException(nameof(seconds));
            Level = Math.Max(0f, Level - Max * seconds / GameRules.TorchBurnSeconds);
        }

        /// <summary>횃불 하나를 더 붙인다. 최대 밝기를 넘는 만큼은 버려진다.</summary>
        public void AddTorch() => Level = Math.Min(Max, Level + GameRules.TorchBrightness);
    }
}
