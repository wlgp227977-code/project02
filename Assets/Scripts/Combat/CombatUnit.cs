using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Core;
using NotMyCompanion.Data;

namespace NotMyCompanion.Combat
{
    /// <summary>
    /// 전투에 참가한 용병 또는 적 한 명. 전투 중의 체력은 여기에만 있고,
    /// 보유 용병(AdventurerData)에는 전투가 끝난 뒤에 옮긴다.
    /// </summary>
    public sealed class CombatUnit
    {
        private readonly Func<string> _name;

        /// <summary>지금 언어로 쓴 이름. 전투 중에 언어를 바꾸면 이름도 바뀐다.</summary>
        public string Name => _name();

        public readonly CombatStats Stats;
        public readonly int MaxHealth;

        /// <summary>차지하는 열의 수. 큰 보스만 2이고 나머지는 1이다.</summary>
        public readonly int Size;

        /// <summary>이 용병의 보유 데이터. 적이면 null.</summary>
        public readonly AdventurerData Adventurer;

        /// <summary>적의 종류. 용병이면 null.</summary>
        public readonly EnemyKind? Enemy;

        private readonly int _phaseTwoHealthPercent;
        private readonly IReadOnlyList<CombatSkill> _phaseTwoSkills;

        /// <summary>지금 쓰는 스킬. 페이즈 2가 되면 바뀐다.</summary>
        public IReadOnlyList<CombatSkill> Skills { get; private set; }

        /// <summary>페이즈가 있는 적인지.</summary>
        public bool IsBoss => _phaseTwoSkills.Count > 0;

        /// <summary>페이즈 2가 된 보스인지.</summary>
        public bool IsInPhaseTwo { get; private set; }

        /// <summary>묻힌 용병이 라운드마다 받는 피해 (최대 체력 대비 %). 묻을 줄 아는 보스와 무덤에만 있고, 나머지는 0이다.</summary>
        internal int BurialDamagePercent { get; set; }

        /// <summary>쓰러뜨리면 얻는 골드. 용병은 0이다.</summary>
        internal int Gold { get; set; }

        /// <summary>이미 용병을 묻은 보스인지. 전투마다 한 번만 묻는다.</summary>
        internal bool HasBuried { get; set; }

        /// <summary>한 번에 부르는 부하의 최대 수. 부하를 부르는 보스에게만 있고, 나머지는 0이다.</summary>
        internal int SummonCount { get; set; }

        /// <summary>부르는 부하의 종류.</summary>
        internal EnemyKind SummonedKind { get; set; }

        /// <summary>부하를 부른 뒤 다시 부를 때까지의 라운드 수.</summary>
        internal int SummonInterval { get; set; }

        /// <summary>마지막으로 부하를 부른 라운드. 아직 부르지 않았으면 null.</summary>
        internal int? SummonRound { get; set; }

        /// <summary>지금까지 부른 부하의 수. 이름 뒤의 번호를 이어서 붙인다.</summary>
        internal int SummonedTotal { get; set; }

        /// <summary>이 무덤이 생긴 라운드.</summary>
        internal int BurialRound { get; set; }

        /// <summary>이 무덤에 묻힌 용병. 무덤이 아니면 null.</summary>
        public CombatUnit Buried { get; internal set; }
        public bool IsGrave => Buried != null;

        public int Health { get; private set; }
        public bool IsAlive => Health > 0;

        /// <summary>쌓인 스트레스 (0~GameRules.MaxStress). 적과 도플갱어는 항상 0이다.</summary>
        public int Stress { get; private set; }

        /// <summary>스트레스를 받는지. 사람 용병만 받는다.</summary>
        public bool FeelsStress => Adventurer != null && !IsDoppelganger;

        /// <summary>붕괴한 용병. 자기 차례에 말을 듣지 않을 때가 있다. 전투가 끝나도 이어진다.</summary>
        public bool IsCollapsed { get; private set; }

        /// <summary>각성한 용병. 이번 전투 동안 주는 피해가 늘고 받는 피해가 줄어든다.</summary>
        public bool IsAwakened { get; private set; }

        /// <summary>붕괴해서 이번 차례에 말을 듣지 않는지. 차례가 시작될 때 정해진다.</summary>
        public bool IsActingOut { get; internal set; }

        /// <summary>파티에 숨어든 도플갱어인지. 정체를 드러내기 전에는 화면에 보여 주지 않는다.</summary>
        public bool IsDoppelganger => Adventurer != null && Adventurer.IsDoppelganger;

        /// <summary>동료의 상처를 보고 배고파하는 도플갱어. 다음 차례에 정체를 드러낸다. 전투가 끝나면 사라진다.</summary>
        public bool IsHungry { get; internal set; }

        /// <summary>정체를 드러낸 도플갱어. 플레이어가 조종할 수 없고 다친 동료를 공격한다.</summary>
        public bool IsRevealed { get; internal set; }

        private readonly List<CombatStatus> _statuses = new List<CombatStatus>();

        /// <summary>걸려 있는 효과. 먼저 걸린 것부터.</summary>
        public IReadOnlyList<CombatStatus> Statuses => _statuses;

        public bool IsStunned => Has(StatusKind.Stun);
        public bool IsTaunting => Has(StatusKind.Taunt);
        public bool IsStealthed => Has(StatusKind.Stealth);

        /// <summary>다음 공격을 대신 받아 줄 용병. 없으면 null.</summary>
        public CombatUnit Guardian => _statuses.FirstOrDefault(status => status.Kind == StatusKind.Covered)?.Guardian;

        public CombatUnit(Func<string> name, CombatStats stats, IReadOnlyList<CombatSkill> skills, int maxHealth, int health,
            AdventurerData adventurer = null, EnemyKind? enemy = null,
            int phaseTwoHealthPercent = 0, IReadOnlyList<CombatSkill> phaseTwoSkills = null, int size = 1)
        {
            if (maxHealth <= 0) throw new ArgumentOutOfRangeException(nameof(maxHealth));
            if (health <= 0 || health > maxHealth) throw new ArgumentOutOfRangeException(nameof(health));
            if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));
            _name = name ?? throw new ArgumentNullException(nameof(name));
            Stats = stats ?? throw new ArgumentNullException(nameof(stats));
            Skills = skills ?? throw new ArgumentNullException(nameof(skills));
            MaxHealth = maxHealth;
            Size = size;
            Health = health;
            Adventurer = adventurer;
            if (FeelsStress)
            {
                Stress = Math.Max(0, Math.Min(adventurer.stress, GameRules.MaxStress));
                IsCollapsed = adventurer.isCollapsed;
            }
            Enemy = enemy;
            _phaseTwoHealthPercent = phaseTwoHealthPercent;
            _phaseTwoSkills = phaseTwoSkills ?? Array.Empty<CombatSkill>();
        }

        public static CombatUnit FromAdventurer(AdventurerData adventurer)
        {
            // 플레이 중에 에셋의 체력을 낮추면 현재 체력이 최대 체력보다 클 수 있다.
            var maxHealth = adventurer.MaxHealth;
            return new CombatUnit(() => adventurer.displayIdentity?.NameText, adventurer.Stats, adventurer.Skills,
                maxHealth, Math.Min(adventurer.health, maxHealth), adventurer);
        }

        /// <summary>효과를 건다. 같은 효과가 이미 있으면 새것으로 바꿔 지속 시간을 처음으로 돌린다.</summary>
        internal void AddStatus(CombatStatus status)
        {
            var index = _statuses.FindIndex(each => each.IsSameEffect(status));
            if (index >= 0) _statuses[index] = status;
            else _statuses.Add(status);
        }

        internal void Remove(StatusKind kind) => _statuses.RemoveAll(status => status.Kind == kind);

        internal bool Has(StatusKind kind) => _statuses.Any(status => status.Kind == kind);

        /// <summary>기절, 출혈, 독, 디버프를 없앤다. 버프는 남긴다.</summary>
        internal void Cure() => _statuses.RemoveAll(status => status.IsHarmful);

        /// <summary>체력이 기준 이하로 떨어진 보스를 페이즈 2로 바꾼다: 스킬이 바뀌고 기절, 출혈, 독, 디버프가 사라진다. 한 번만 바뀌며, 바뀌었으면 true.</summary>
        internal bool TryEnterPhaseTwo()
        {
            if (IsInPhaseTwo || !IsAlive || _phaseTwoSkills.Count == 0 || Health * 100 > MaxHealth * _phaseTwoHealthPercent) return false;
            IsInPhaseTwo = true;
            Skills = _phaseTwoSkills;
            Cure();
            return true;
        }

        /// <summary>조건에 맞는 효과의 남은 차례를 하나 줄이고, 다 된 것은 없앤다.</summary>
        internal void PassTurn(Predicate<CombatStatus> match)
        {
            for (var i = 0; i < _statuses.Count; i++)
                if (match(_statuses[i])) _statuses[i] = _statuses[i].AfterTurn();
            _statuses.RemoveAll(status => status.Turns <= 0);
        }

        /// <summary>주는 피해나 받는 피해에 곱하는 배율. 여러 개가 걸려 있으면 모두 곱하고, 각성과 장착 아이템의 배율도 곱한다.</summary>
        internal decimal DamageMultiplier(StatusKind kind)
        {
            var awakened = !IsAwakened ? 0 : kind == StatusKind.DamageDealt ? CombatRules.AwakenedDamageBonus : -CombatRules.AwakenedDamageReduction;
            var equipment = kind == StatusKind.DamageDealt ? Stats.AttackMultiplier : 1m;
            return _statuses.Where(status => status.Kind == kind)
                .Aggregate(equipment * (100 + awakened) / 100m, (total, status) => total * (100 + status.Power) / 100m);
        }

        /// <summary>체력을 깎고 실제로 잃은 양을 돌려준다.</summary>
        internal int TakeDamage(int amount)
        {
            var lost = Math.Min(amount, Health);
            Health -= lost;
            return lost;
        }

        /// <summary>체력을 회복하고 실제로 회복한 양을 돌려준다.</summary>
        internal int Restore(int amount)
        {
            var gained = Math.Min(amount, MaxHealth - Health);
            Health += gained;
            return gained;
        }

        /// <summary>스트레스를 올리거나(양수) 내리고(음수) 실제로 바뀐 양을 돌려준다. 스트레스를 받지 않거나 죽었으면 0이다.</summary>
        internal int ChangeStress(int amount)
        {
            if (!FeelsStress || !IsAlive) return 0;
            var before = Stress;
            Stress = Math.Max(0, Math.Min(before + amount, GameRules.MaxStress));
            return Stress - before;
        }

        /// <summary>붕괴한다. 각성해 있었으면 각성은 끝난다.</summary>
        internal void Collapse()
        {
            IsCollapsed = true;
            IsAwakened = false;
        }

        /// <summary>각성하고 스트레스가 내려간다. 붕괴해 있었으면 붕괴는 풀린다.</summary>
        internal void Awaken()
        {
            IsAwakened = true;
            IsCollapsed = false;
            Stress = GameRules.CalmStress;
        }

        internal void CalmDown() => IsCollapsed = false;
    }
}
