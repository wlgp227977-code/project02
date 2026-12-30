using System.Collections.Generic;
using UnityEngine;

namespace NotMyCompanion.Combat
{
    /// <summary>
    /// 적 한 종류의 체력·능력치·스킬 (docs/combat-rules.md 7장, 임시값).
    /// 위치: Assets/Resources/Combat/Enemies/{EnemyKind}.asset. 파일 이름이 EnemyKind와 같아야 한다.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyCombatData", menuName = "Not my Companion/Enemy Combat Data")]
    public class EnemyCombatData : ScriptableObject
    {
        public const string ResourceFolder = "Combat/Enemies/";

        [Tooltip("최대 체력")]
        [SerializeField, Min(1)] private int health = 50;
        [Tooltip("차지하는 열의 수. 큰 보스는 2")]
        [SerializeField, Range(1, 2)] private int size = 1;
        [Tooltip("쓰러뜨리면 얻는 골드. 전투가 끝날 때 합쳐서 받는다.")]
        [SerializeField, Min(0)] private int gold;
        [SerializeField] private CombatStats stats = new CombatStats();
        [SerializeField] private CombatSkill[] skills = new CombatSkill[0];

        [Header("페이즈 2 (보스)")]
        [Tooltip("체력이 이 비율(%) 이하가 되면 페이즈 2가 된다. 페이즈 2 스킬이 없으면 쓰지 않는다.")]
        [SerializeField, Range(1, 99)] private int phaseTwoHealthPercent = 50;
        [Tooltip("페이즈 2에서 쓰는 스킬 전체. 페이즈 1에서도 쓰던 스킬이라도 다시 넣는다. 비어 있으면 페이즈가 없는 적이다.")]
        [SerializeField] private CombatSkill[] phaseTwoSkills = new CombatSkill[0];

        [Tooltip("페이즈 2에서 용병을 산 채로 묻는다. 묻힌 용병이 라운드마다 받는 피해 (최대 체력 대비 %). 0이면 묻지 않는 적이다.")]
        [SerializeField, Range(0, 100)] private int burialDamagePercent;

        [Tooltip("페이즈 2에서 부하를 부른다. 한 번에 최대 몇 명이 오는지. 0이면 부르지 않는 적이다.")]
        [SerializeField, Range(0, 3)] private int summonCount;
        [Tooltip("부르는 부하의 종류. 한 열을 차지하는 적이어야 한다.")]
        [SerializeField] private EnemyKind summonedKind;
        [Tooltip("부하를 부른 뒤 다시 부를 때까지의 라운드 수")]
        [SerializeField, Min(1)] private int summonInterval = 3;

        public int Health => health;
        public int Size => size;
        public int Gold => gold;
        public CombatStats Stats => stats;
        public IReadOnlyList<CombatSkill> Skills => skills;
        public int PhaseTwoHealthPercent => phaseTwoHealthPercent;
        public IReadOnlyList<CombatSkill> PhaseTwoSkills => phaseTwoSkills;
        public int BurialDamagePercent => burialDamagePercent;
        public int SummonCount => summonCount;
        public int SummonInterval => summonInterval;
        public EnemyKind SummonedKind => summonedKind;
    }
}
