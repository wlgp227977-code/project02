namespace NotMyCompanion.Combat
{
    /// <summary>전투 규칙 수치. 모두 임시값이며 docs/combat-rules.md와 함께 바꾼다. 확률의 단위는 %다.</summary>
    public static class CombatRules
    {
        /// <summary>행동 순서를 정할 때 속도에 더하는 난수의 최댓값 (1부터).</summary>
        public const int InitiativeDie = 8;

        public const int MinHitChance = 5;
        public const int MaxHitChance = 95;

        /// <summary>치명타의 기본 피해: 최대 공격력에 곱하는 배율.</summary>
        public const decimal CriticalMultiplier = 1.5m;

        public const int MinDamage = 1;

        public const int FleeChance = 70;

        /// <summary>같은 전투에서 도망에 실패할 때마다 오르는 성공 확률.</summary>
        public const int FleeChancePerFailure = 5;

        /// <summary>정체를 드러낸 도플갱어의 공격. 피해는 자기 공격력 대비 %다.</summary>
        public const int DoppelgangerAccuracy = 90;
        public const int DoppelgangerDamagePercent = 100;
    }
}
