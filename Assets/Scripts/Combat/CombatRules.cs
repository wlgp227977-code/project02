using System;
using UnityEngine;

namespace NotMyCompanion.Combat
{
    /// <summary>모든 전투에 공통인 규칙 수치를 CombatRulesData 에셋에서 가져온다. 값을 바꾸면 docs/combat-rules.md도 함께 고친다. 확률의 단위는 %다.</summary>
    public static class CombatRules
    {
        /// <summary>같은 편 안에서 행동 순서를 정할 때 속도에 더하는 난수의 최댓값 (1부터).</summary>
        public static int InitiativeDie => Data.InitiativeDie;

        public static int MinHitChance => Data.MinHitChance;
        public static int MaxHitChance => Data.MaxHitChance;

        /// <summary>치명타의 기본 피해: 최대 공격력에 곱하는 배율.</summary>
        public static decimal CriticalMultiplier => Data.CriticalDamagePercent / 100m;

        public static int MinDamage => Data.MinDamage;

        /// <summary>표식이나 스트레스 스킬처럼 피해 %가 0인 공격의 피해 (포함). 다른 수치의 영향을 받지 않는다.</summary>
        public static int MinTokenDamage => Data.MinTokenDamage;
        public static int MaxTokenDamage => Data.MaxTokenDamage;
        public static int CriticalTokenDamage => Data.CriticalTokenDamage;

        public static int FleeChance => Data.FleeChance;

        /// <summary>같은 전투에서 도망에 실패할 때마다 오르는 성공 확률.</summary>
        public static int FleeChancePerFailure => Data.FleeChancePerFailure;

        /// <summary>출혈·독·버프·디버프·도발이 이어지는 차례 수.</summary>
        public static int StatusTurns => Data.StatusTurns;

        /// <summary>출혈이나 독이 차례마다 주는 피해. 방어율로 줄지 않는다.</summary>
        public static int DamageOverTime => Data.DamageOverTime;

        /// <summary>치명타로 맞았을 때 오르는 기절 확률.</summary>
        public static int CriticalStunBonus => Data.CriticalStunBonus;

        /// <summary>정체를 드러낸 도플갱어의 공격. 피해는 자기 공격력 대비 %다.</summary>
        public static int DoppelgangerAccuracy => Data.DoppelgangerAccuracy;
        public static int DoppelgangerDamagePercent => Data.DoppelgangerDamagePercent;

        /// <summary>적에게 치명타를 맞은 용병이 받는 스트레스.</summary>
        public static int StressFromCritical => Data.StressFromCritical;

        /// <summary>동료가 죽었을 때 남은 용병이 받는 스트레스.</summary>
        public static int StressFromAllyDeath => Data.StressFromAllyDeath;

        /// <summary>동료가 도플갱어로 드러났을 때 남은 용병이 받는 스트레스.</summary>
        public static int StressFromReveal => Data.StressFromReveal;

        /// <summary>산 채로 묻힌 용병이 받는 스트레스.</summary>
        public static int StressFromBurial => Data.StressFromBurial;

        /// <summary>동료가 묻혔을 때 남은 용병이 받는 스트레스.</summary>
        public static int StressFromAllyBurial => Data.StressFromAllyBurial;

        /// <summary>도망에 성공했을 때 파티 전체가 받는 스트레스.</summary>
        public static int StressFromFleeing => Data.StressFromFleeing;

        /// <summary>치명타를 낸 용병에게서 줄어드는 스트레스.</summary>
        public static int StressReliefFromCritical => Data.StressReliefFromCritical;

        /// <summary>적을 쓰러뜨린 용병에게서 줄어드는 스트레스.</summary>
        public static int StressReliefFromKill => Data.StressReliefFromKill;

        /// <summary>스트레스가 최대가 됐을 때 붕괴하지 않고 각성할 확률.</summary>
        public static int AwakenChance => Data.AwakenChance;

        /// <summary>각성한 용병이 주는 피해가 늘고 받는 피해가 줄어드는 정도.</summary>
        public static int AwakenedDamageBonus => Data.AwakenedDamageBonus;
        public static int AwakenedDamageReduction => Data.AwakenedDamageReduction;

        /// <summary>한 명이 붕괴했을 때 다른 용병이 받는 스트레스.</summary>
        public static int StressFromCollapse => Data.StressFromCollapse;

        /// <summary>한 명이 각성했을 때 다른 용병에게서 줄어드는 스트레스.</summary>
        public static int StressReliefFromAwakening => Data.StressReliefFromAwakening;

        /// <summary>붕괴한 용병이 자기 차례에 말을 듣지 않을 확률.</summary>
        public static int ActOutChance => Data.ActOutChance;

        /// <summary>붕괴한 용병이 몰아세운 동료가 받는 스트레스.</summary>
        public static int StressFromAccusation => Data.StressFromAccusation;

        /// <summary>어두울 때 적의 공격 피해가 늘어나는 정도.</summary>
        public static int DarkEnemyDamageBonus => Data.DarkEnemyDamageBonus;

        /// <summary>어두울 때 용병의 명중률이 내려가는 정도 (%p).</summary>
        public static int DarkAccuracyPenalty => Data.DarkAccuracyPenalty;

        /// <summary>어두운 동안 라운드마다, 방에서는 GameRules.DarkStressSeconds마다 파티 전체가 받는 스트레스. DarkStress로 늘리지 않는다.</summary>
        public static int StressFromDarkness => Data.StressFromDarkness;

        /// <summary>어두울 때 실제로 받는 스트레스. 반올림한다.</summary>
        public static int DarkStress(int amount) => (int)Math.Round(amount * (100 + Data.DarkStressBonus) / 100m, MidpointRounding.AwayFromZero);

        private static CombatRulesData Data
        {
            get
            {
                var data = Resources.Load<CombatRulesData>(CombatRulesData.ResourcePath);
                if (data == null) throw new InvalidOperationException($"전투 규칙 에셋이 없습니다: Resources/{CombatRulesData.ResourcePath}");
                return data;
            }
        }
    }
}
