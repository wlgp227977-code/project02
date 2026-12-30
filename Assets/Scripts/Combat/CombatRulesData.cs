using UnityEngine;

namespace NotMyCompanion.Combat
{
    /// <summary>
    /// 모든 전투에 공통인 규칙 수치 (docs/combat-rules.md 2~4장, 임시값). 전투 코드는 CombatRules로 읽는다.
    /// 위치: Assets/Resources/Combat/Rules.asset
    /// </summary>
    [CreateAssetMenu(fileName = "Rules", menuName = "Not my Companion/Combat Rules Data")]
    public class CombatRulesData : ScriptableObject
    {
        public const string ResourcePath = "Combat/Rules";

        [Header("행동 순서")]
        [Tooltip("같은 편 안에서 행동 순서를 정할 때 속도에 더하는 난수의 최댓값 (1부터)")]
        [SerializeField, Min(1)] private int initiativeDie = 8;

        [Header("명중과 피해")]
        [Tooltip("명중률의 최솟값 (%)")]
        [SerializeField, Range(0, 100)] private int minHitChance = 5;
        [Tooltip("명중률의 최댓값 (%). 최솟값보다 작으면 최솟값과 같게 친다.")]
        [SerializeField, Range(0, 100)] private int maxHitChance = 95;
        [Tooltip("치명타의 기본 피해 (최대 공격력 대비 %)")]
        [SerializeField, Min(0)] private int criticalDamagePercent = 150;
        [Tooltip("맞았을 때 받는 최소 피해")]
        [SerializeField, Min(0)] private int minDamage = 1;
        [Tooltip("피해 %가 0인 공격(표식, 스트레스 스킬)의 최소 피해. 공격력, 방어율, 버프, 어둠, 강화와 상관없다.")]
        [SerializeField, Min(0)] private int minTokenDamage = 0;
        [Tooltip("피해 %가 0인 공격의 최대 피해. 최소보다 작으면 최소와 같게 친다.")]
        [SerializeField, Min(0)] private int maxTokenDamage = 1;
        [Tooltip("피해 %가 0인 공격이 치명타일 때의 피해")]
        [SerializeField, Min(0)] private int criticalTokenDamage = 2;

        [Header("도망")]
        [Tooltip("도망 성공 확률 (%)")]
        [SerializeField, Range(0, 100)] private int fleeChance = 70;
        [Tooltip("같은 전투에서 도망에 실패할 때마다 오르는 성공 확률 (%p)")]
        [SerializeField, Range(0, 100)] private int fleeChancePerFailure = 5;

        [Header("상태 이상과 버프")]
        [Tooltip("출혈, 독, 버프, 디버프, 도발이 이어지는 차례 수")]
        [SerializeField, Min(1)] private int statusTurns = 3;
        [Tooltip("출혈이나 독이 차례마다 주는 피해. 방어율로 줄지 않는다.")]
        [SerializeField, Min(0)] private int damageOverTime = 3;
        [Tooltip("치명타로 맞았을 때 오르는 기절 확률 (%p)")]
        [SerializeField, Range(0, 100)] private int criticalStunBonus = 20;

        [Header("정체를 드러낸 도플갱어의 공격")]
        [Tooltip("명중 (%). 실제 확률은 여기서 대상의 회피를 뺀 값이다.")]
        [SerializeField, Min(0)] private int doppelgangerAccuracy = 90;
        [Tooltip("피해 (자기 공격력 대비 %)")]
        [SerializeField, Min(1)] private int doppelgangerDamagePercent = 100;

        [Header("스트레스")]
        [Tooltip("적에게 치명타를 맞은 용병이 받는 스트레스")]
        [SerializeField, Min(0)] private int stressFromCritical = 25;
        [Tooltip("동료가 죽었을 때 남은 용병이 받는 스트레스")]
        [SerializeField, Min(0)] private int stressFromAllyDeath = 40;
        [Tooltip("동료가 도플갱어로 드러났을 때 남은 용병이 받는 스트레스")]
        [SerializeField, Min(0)] private int stressFromReveal = 45;
        [Tooltip("산 채로 묻힌 용병이 받는 스트레스")]
        [SerializeField, Min(0)] private int stressFromBurial = 45;
        [Tooltip("동료가 묻혔을 때 남은 용병이 받는 스트레스")]
        [SerializeField, Min(0)] private int stressFromAllyBurial = 15;
        [Tooltip("도망에 성공했을 때 파티 전체가 받는 스트레스")]
        [SerializeField, Min(0)] private int stressFromFleeing = 20;
        [Tooltip("치명타를 낸 용병에게서 줄어드는 스트레스")]
        [SerializeField, Min(0)] private int stressReliefFromCritical = 5;
        [Tooltip("적을 쓰러뜨린 용병에게서 줄어드는 스트레스")]
        [SerializeField, Min(0)] private int stressReliefFromKill = 5;

        [Header("붕괴와 각성")]
        [Tooltip("스트레스가 최대가 됐을 때 붕괴하지 않고 각성할 확률 (%)")]
        [SerializeField, Range(0, 100)] private int awakenChance = 25;
        [Tooltip("각성한 용병이 주는 피해가 늘어나는 정도 (%)")]
        [SerializeField, Min(0)] private int awakenedDamageBonus = 25;
        [Tooltip("각성한 용병이 받는 피해가 줄어드는 정도 (%)")]
        [SerializeField, Range(0, 100)] private int awakenedDamageReduction = 25;
        [Tooltip("한 명이 붕괴했을 때 다른 용병이 받는 스트레스")]
        [SerializeField, Min(0)] private int stressFromCollapse = 25;
        [Tooltip("한 명이 각성했을 때 다른 용병에게서 줄어드는 스트레스")]
        [SerializeField, Min(0)] private int stressReliefFromAwakening = 30;
        [Tooltip("붕괴한 용병이 자기 차례에 말을 듣지 않을 확률 (%)")]
        [SerializeField, Range(0, 100)] private int actOutChance = 40;
        [Tooltip("붕괴한 용병이 몰아세운 동료가 받는 스트레스")]
        [SerializeField, Min(0)] private int stressFromAccusation = 15;

        [Header("어둠 (불빛이 GameRules.DarkLevel 이하일 때)")]
        [Tooltip("용병이 받는 스트레스가 늘어나는 정도 (%). 줄어드는 스트레스는 그대로다.")]
        [SerializeField, Min(0)] private int darkStressBonus = 50;
        [Tooltip("적과 정체를 드러낸 도플갱어의 공격 피해가 늘어나는 정도 (%)")]
        [SerializeField, Min(0)] private int darkEnemyDamageBonus = 25;
        [Tooltip("용병의 명중률이 내려가는 정도 (%p)")]
        [SerializeField, Range(0, 100)] private int darkAccuracyPenalty = 15;
        [Tooltip("전투에서 라운드가 시작될 때마다, 방에서 일정 시간마다 파티 전체가 받는 스트레스")]
        [SerializeField, Min(0)] private int stressFromDarkness = 5;

        public int InitiativeDie => initiativeDie;
        public int MinHitChance => minHitChance;
        public int MaxHitChance => Mathf.Max(minHitChance, maxHitChance);
        public int CriticalDamagePercent => criticalDamagePercent;
        public int MinDamage => minDamage;
        public int MinTokenDamage => minTokenDamage;
        public int MaxTokenDamage => Mathf.Max(minTokenDamage, maxTokenDamage);
        public int CriticalTokenDamage => criticalTokenDamage;
        public int FleeChance => fleeChance;
        public int FleeChancePerFailure => fleeChancePerFailure;
        public int StatusTurns => statusTurns;
        public int DamageOverTime => damageOverTime;
        public int CriticalStunBonus => criticalStunBonus;
        public int DoppelgangerAccuracy => doppelgangerAccuracy;
        public int DoppelgangerDamagePercent => doppelgangerDamagePercent;
        public int StressFromCritical => stressFromCritical;
        public int StressFromAllyDeath => stressFromAllyDeath;
        public int StressFromReveal => stressFromReveal;
        public int StressFromBurial => stressFromBurial;
        public int StressFromAllyBurial => stressFromAllyBurial;
        public int StressFromFleeing => stressFromFleeing;
        public int StressReliefFromCritical => stressReliefFromCritical;
        public int StressReliefFromKill => stressReliefFromKill;
        public int AwakenChance => awakenChance;
        public int AwakenedDamageBonus => awakenedDamageBonus;
        public int AwakenedDamageReduction => awakenedDamageReduction;
        public int StressFromCollapse => stressFromCollapse;
        public int StressReliefFromAwakening => stressReliefFromAwakening;
        public int ActOutChance => actOutChance;
        public int StressFromAccusation => stressFromAccusation;
        public int DarkStressBonus => darkStressBonus;
        public int DarkEnemyDamageBonus => darkEnemyDamageBonus;
        public int DarkAccuracyPenalty => darkAccuracyPenalty;
        public int StressFromDarkness => stressFromDarkness;
    }
}
