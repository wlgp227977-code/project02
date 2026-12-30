using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Core;

namespace NotMyCompanion.Combat
{
    /// <summary>
    /// 전투 한 번의 진행과 규칙 (docs/combat-rules.md 2~4장). 화면과 저장을 모른다.
    /// Current의 행동(UseSkill, Move, TryFlee, Pass)을 하나 실행하면 결과를 순서대로 돌려주고 다음 차례로 넘어간다.
    /// </summary>
    public sealed class Battle
    {
        private readonly List<CombatUnit> _allies;
        private readonly List<CombatUnit> _enemies;
        private readonly List<CombatUnit> _party;
        private readonly Random _rng;
        private readonly Func<bool> _isDark;
        private readonly CombatSkill _doppelgangerAttack = CombatSkill.CreateDoppelgangerAttack();

        /// <summary>이번 라운드에 아직 행동하지 않은 인원. 맨 앞이 지금 차례다.</summary>
        private readonly List<CombatUnit> _turnOrder = new List<CombatUnit>();

        private List<BattleEvent> _events = new List<BattleEvent>();
        private int _failedFlees;

        /// <summary>살아 있는 용병과 적. 1열부터 순서대로이며 빈칸이 없다.</summary>
        public IReadOnlyList<CombatUnit> Allies => _allies;
        public IReadOnlyList<CombatUnit> Enemies => _enemies;

        /// <summary>전투에 나간 용병 모두, 시작할 때의 1열부터. 죽은 용병도 남아 있다.</summary>
        public IReadOnlyList<CombatUnit> Party => _party;

        /// <summary>지금 차례부터 이번 라운드의 남은 순서.</summary>
        public IReadOnlyList<CombatUnit> TurnOrder => _turnOrder;

        public int Round { get; private set; }
        public BattleOutcome Outcome { get; private set; } = BattleOutcome.Ongoing;

        private int _loot; // 지금까지 쓰러뜨린 적의 골드

        /// <summary>적이 모두 죽었는지. 정체를 드러낸 도플갱어는 적으로 치지 않는다.</summary>
        public bool EnemiesDefeated => _enemies.Count == 0;

        /// <summary>
        /// 끝난 전투에서 얻은 골드. 쓰러뜨린 적의 골드를 모두 더한 값이다.
        /// 패배했거나 적을 남기고 도망쳤으면 0이다. 도망친 방의 적은 되살아나므로, 주면 싸우다 도망치기를 되풀이해 모을 수 있다.
        /// </summary>
        public int EarnedGold => EnemiesDefeated && (Outcome == BattleOutcome.Victory || Outcome == BattleOutcome.Escaped) ? _loot : 0;

        /// <summary>지금 행동할 차례. 전투가 끝났으면 null.</summary>
        public CombatUnit Current => Outcome == BattleOutcome.Ongoing ? _turnOrder[0] : null;

        public int FleeChance => Math.Min(100, CombatRules.FleeChance + CombatRules.FleeChancePerFailure * _failedFlees);

        /// <param name="allies">1열부터 순서대로. 편성의 빈 열은 앞으로 당겨진다.</param>
        /// <param name="enemies">1열부터 순서대로.</param>
        /// <param name="isDark">지금 어두운지. 불빛은 전투 중에도 바뀌므로 쓸 때마다 묻는다.</param>
        public Battle(IEnumerable<CombatUnit> allies, IEnumerable<CombatUnit> enemies, Random rng, Func<bool> isDark)
        {
            _isDark = isDark ?? throw new ArgumentNullException(nameof(isDark));
            _allies = allies.ToList();
            _enemies = enemies.ToList();
            _party = new List<CombatUnit>(_allies);
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            if (_allies.Count == 0 || _enemies.Count == 0)
                throw new ArgumentException("양쪽에 1명 이상 있어야 전투할 수 있습니다.");
            StartRound();
            DecideActingOut(_turnOrder[0]);
        }

        // ------------------------------------------------------------------
        // 조회
        // ------------------------------------------------------------------

        /// <summary>파티의 열에 서는지. 정체를 드러낸 도플갱어도 포함한다.</summary>
        public bool IsAlly(CombatUnit unit) => _party.Contains(unit);

        /// <summary>플레이어가 행동을 고르는 용병인지. 배고파하는 도플갱어는 차례가 오면 스스로 정체를 드러내고, 붕괴한 용병은 말을 듣지 않을 때가 있다.</summary>
        public bool IsControllable(CombatUnit unit) => IsAlly(unit) && !unit.IsHungry && !unit.IsRevealed && !unit.IsActingOut;

        /// <summary>서 있는 열 (1부터). 여러 열을 차지하면 맨 앞 열이다. 죽었으면 0.</summary>
        public int RankOf(CombatUnit unit)
        {
            var side = SideOf(unit);
            var index = side.IndexOf(unit);
            return index < 0 ? 0 : side.Take(index).Sum(each => each.Size) + 1;
        }

        /// <summary>지금 서 있는 열에서 쓸 수 있는 스킬인지. 여러 열을 차지하면 그중 하나만 맞으면 된다.</summary>
        public bool CanUseFrom(CombatUnit unit, CombatSkill skill)
            => Enumerable.Range(RankOf(unit), unit.Size).Any(skill.CanUseFrom);

        /// <summary>스킬의 대상 열에 있는지. 여러 열을 차지하면 그중 하나만 닿으면 맞는다.</summary>
        private bool IsReached(CombatUnit unit, CombatSkill skill)
            => Enumerable.Range(RankOf(unit), unit.Size).Any(skill.Reaches);

        /// <summary>
        /// 지금 이 스킬로 노릴 수 있는 대상. 쓸 수 없는 스킬이면 비어 있다.
        /// 대상을 고르지 않는 스킬이면 맞을 수 있는 대상 모두다.
        /// </summary>
        public IReadOnlyList<CombatUnit> GetTargets(CombatUnit user, CombatSkill skill)
        {
            if (!user.IsAlive || !skill.HasEffect || !CanUseFrom(user, skill)) return Array.Empty<CombatUnit>();
            if (skill.Target == SkillTarget.Self)
            {
                // 상대가 노릴 다른 동료가 없으면 숨을 수 없다.
                if (skill.Applies(StatusKind.Stealth) && SideOf(user).All(unit => unit == user || unit.IsStealthed || unit.IsRevealed)) return Array.Empty<CombatUnit>();
                return new[] { user };
            }

            if (!skill.TargetsEnemies)
                return SideOf(user).Where(unit => !unit.IsRevealed && !unit.IsGrave && !(unit == user && skill.Applies(StatusKind.Covered))).ToArray();
            var targets = OpponentsOf(user).Where(unit => IsReached(unit, skill));
            // 정체를 드러낸 도플갱어는 옆에 서 있으므로, 한 명을 고르는 공격이면 열과 상관없이 노릴 수 있다.
            if (IsAlly(user) && skill.Target == SkillTarget.OneEnemy) targets = targets.Concat(_allies.Where(unit => unit.IsRevealed));
            // 적은 정체를 드러낸 도플갱어를 공격하지 않는다. 전체 공격도 비껴간다.
            if (!IsAlly(user)) targets = targets.Where(unit => !unit.IsRevealed);
            if (skill.Target == SkillTarget.AllEnemies) return targets.ToArray();

            // 한 명을 노리는 공격은 숨은 상대에게 닿지 않는다. 적의 공격은 도발한 용병이 있으면 열과 상관없이 그쪽으로만 향한다.
            targets = targets.Where(unit => !unit.IsStealthed);
            if (IsAlly(user)) return targets.ToArray();
            var taunting = _allies.Where(unit => unit.IsTaunting && !unit.IsStealthed).ToArray();
            return taunting.Length > 0 ? taunting : targets.ToArray();
        }

        public bool CanUse(CombatUnit user, CombatSkill skill) => GetTargets(user, skill).Count > 0;

        /// <summary>앞(-1)이나 뒤(+1)의 아군과 자리를 바꿀 수 있는지.</summary>
        public bool CanMove(CombatUnit unit, int direction)
        {
            if (!unit.IsAlive || Math.Abs(direction) != 1) return false;
            var side = SideOf(unit);
            var index = side.IndexOf(unit) + direction;
            return index >= 0 && index < side.Count && !unit.IsGrave && !side[index].IsGrave; // 무덤은 움직이지 않는다.
        }

        public int HitChance(CombatUnit user, CombatSkill skill, CombatUnit target)
            => target.IsGrave || skill.AlwaysHits ? 100 // 무덤은 움직이지 않으므로 언제나 맞는다. 어둠과 최대 명중률도 따르지 않는다.
                : Math.Max(CombatRules.MinHitChance, Math.Min(CombatRules.MaxHitChance, AccuracyOf(user, skill) - target.Stats.Dodge));

        /// <summary>대상의 회피를 빼기 전의 명중. 어두우면 용병만 내려간다.</summary>
        public int AccuracyOf(CombatUnit user, CombatSkill skill)
            => skill.AlwaysHits ? 100 : Math.Max(0, skill.Accuracy - (_isDark() && !IsHostile(user) ? CombatRules.DarkAccuracyPenalty : 0));

        /// <summary>파티를 공격하는 쪽인지: 적이거나 정체를 드러낸 도플갱어.</summary>
        private bool IsHostile(CombatUnit unit) => !IsAlly(unit) || unit.IsRevealed;

        // ------------------------------------------------------------------
        // 행동
        // ------------------------------------------------------------------

        /// <param name="target">대상을 고르는 스킬(NeedsTargetChoice)에만 필요하다.</param>
        public IReadOnlyList<BattleEvent> UseSkill(CombatSkill skill, CombatUnit target = null)
        {
            var user = RequireTurn();
            if (!user.Skills.Contains(skill)) throw new ArgumentException("이 용병의 스킬이 아닙니다.", nameof(skill));
            var targets = GetTargets(user, skill);
            if (targets.Count == 0) throw new InvalidOperationException("지금 쓸 수 없는 스킬입니다.");

            if (skill.NeedsTargetChoice)
            {
                if (!targets.Contains(target)) throw new ArgumentException("노릴 수 없는 대상입니다.", nameof(target));
                targets = new[] { target };
            }
            else if (skill.Target == SkillTarget.RandomEnemy)
            {
                targets = new[] { targets[_rng.Next(targets.Count)] };
            }

            user.Remove(StatusKind.Stealth);
            Emit(new BattleEvent(BattleEventType.SkillUsed, user) { Skill = skill });
            var reached = new List<CombatUnit>();
            foreach (var each in targets)
            {
                if (!each.IsAlive) continue; // 보스가 먼저 죽어 함께 무너진 무덤
                var receiver = skill.Target == SkillTarget.OneEnemy || skill.Target == SkillTarget.RandomEnemy ? TakeCover(each) : each;
                var isReached = true;
                if (skill.TargetsEnemies) isReached = Attack(user, skill, receiver);
                else Support(user, skill, receiver);
                if (isReached && receiver.IsAlive) reached.Add(receiver);
            }

            if (skill.Stress != 0) ChangeStress(reached, skill.Stress); // 여러 명이면 모두 바꾼 뒤에 붕괴와 각성을 판정한다.
            if (skill.RetreatsAfterUse) Swap(user, 1);
            foreach (var enemy in _enemies) ChangePhase(enemy); // 연속 공격과 전체 공격이 다 끝난 뒤에 바뀐다.
            return EndTurn();
        }

        /// <summary>앞(-1)이나 뒤(+1)로 한 칸 옮기며 그 자리의 아군과 교대한다.</summary>
        public IReadOnlyList<BattleEvent> Move(int direction)
        {
            var unit = RequireTurn();
            if (!CanMove(unit, direction)) throw new InvalidOperationException("옮길 수 없는 자리입니다.");
            Swap(unit, direction);
            return EndTurn();
        }

        /// <summary>도망을 시도한다. 성공하면 파티 전체가 빠져나가고 전투가 끝난다.</summary>
        public IReadOnlyList<BattleEvent> TryFlee()
        {
            var unit = RequireTurn();
            if (!IsAlly(unit)) throw new InvalidOperationException("적은 도망치지 않습니다.");
            unit.Remove(StatusKind.Stealth);

            if (Roll(FleeChance))
            {
                Emit(new BattleEvent(BattleEventType.Fled, unit));
                StressParty(CombatRules.StressFromFleeing);
                Outcome = BattleOutcome.Escaped;
            }
            else
            {
                _failedFlees++;
                Emit(new BattleEvent(BattleEventType.FleeFailed, unit));
            }

            return EndTurn();
        }

        public IReadOnlyList<BattleEvent> Pass()
        {
            Emit(new BattleEvent(BattleEventType.Passed, RequireTurn()));
            return EndTurn();
        }

        /// <summary>지금 이 보급품이 도움이 되는 용병인지. 정체를 드러낸 도플갱어와 묻힌 용병에게는 쓸 수 없다. 횃불은 전투와 상관없다.</summary>
        public bool CanReceive(SupplyKind kind, CombatUnit unit)
        {
            if (Outcome != BattleOutcome.Ongoing || !_allies.Contains(unit) || unit.IsRevealed) return false;
            switch (kind)
            {
                case SupplyKind.Food: return unit.Health < unit.MaxHealth;
                case SupplyKind.Bandage: return unit.Has(StatusKind.Bleeding);
                case SupplyKind.Antidote: return unit.Has(StatusKind.Poison);
                default: return false;
            }
        }

        /// <summary>용병 한 명에게 보급품을 쓴다. 차례는 그대로다. 개수는 부르는 쪽에서 줄인다.</summary>
        public IReadOnlyList<BattleEvent> UseSupply(SupplyKind kind, CombatUnit target)
        {
            RequireTurn();
            if (!CanReceive(kind, target)) throw new ArgumentException("이 보급품을 쓸 수 없는 대상입니다.", nameof(target));
            if (kind == SupplyKind.Food)
            {
                Emit(new BattleEvent(BattleEventType.Healed, target) { Amount = target.Restore(GameRules.FoodHeal) });
            }
            else
            {
                target.Remove(kind == SupplyKind.Bandage ? StatusKind.Bleeding : StatusKind.Poison);
                Emit(new BattleEvent(BattleEventType.Cured, target));
            }

            return FinishAction();
        }

        /// <summary>
        /// 배고파하거나 정체를 드러낸 도플갱어의 차례를 진행한다 (기획서 4.2 B).
        /// 숨어 있었으면 정체를 드러내고, 다친 동료가 있으면 열과 상관없이 공격한다.
        /// </summary>
        public IReadOnlyList<BattleEvent> TakeDoppelgangerTurn()
        {
            var unit = RequireTurn();
            if (!unit.IsHungry && !unit.IsRevealed) throw new InvalidOperationException("정체를 드러낼 도플갱어의 차례가 아닙니다.");

            if (!unit.IsRevealed)
            {
                unit.IsHungry = false;
                unit.IsRevealed = true;
                unit.Remove(StatusKind.Taunt);
                unit.Remove(StatusKind.Stealth);
                unit.Remove(StatusKind.Covered);
                StopCovering(unit);
                EndFullStealth();
                Emit(new BattleEvent(BattleEventType.Revealed, unit));
                StressParty(CombatRules.StressFromReveal);
            }

            var prey = FindPrey();
            if (prey == null) return Pass();
            Emit(new BattleEvent(BattleEventType.SkillUsed, unit) { Skill = _doppelgangerAttack });
            Attack(unit, _doppelgangerAttack, TakeCover(prey));
            return EndTurn();
        }

        /// <summary>
        /// 붕괴해서 말을 듣지 않는 용병의 차례를 진행한다 (docs/combat-rules.md 4.5).
        /// 행동을 거부하거나, 옆 열로 멋대로 옮기거나, 동료를 도플갱어라고 몰아세운다. 할 수 없는 것이 나오면 거부한다.
        /// </summary>
        public IReadOnlyList<BattleEvent> TakeCollapsedTurn()
        {
            var unit = RequireTurn();
            if (!unit.IsActingOut) throw new InvalidOperationException("붕괴해서 말을 듣지 않는 용병의 차례가 아닙니다.");

            var directions = new[] { -1, 1 }.Where(direction => CanMove(unit, direction)).ToArray();
            var others = _allies.Where(ally => ally != unit && !ally.IsRevealed).ToArray();
            var choice = _rng.Next(3);
            if (choice == 1 && directions.Length > 0)
            {
                Emit(new BattleEvent(BattleEventType.Wandered, unit));
                Swap(unit, directions[_rng.Next(directions.Length)]);
            }
            else if (choice == 2 && others.Length > 0)
            {
                var accused = others[_rng.Next(others.Length)];
                Emit(new BattleEvent(BattleEventType.Accused, unit) { Other = accused });
                ChangeStress(accused, CombatRules.StressFromAccusation);
            }
            else
            {
                Emit(new BattleEvent(BattleEventType.Refused, unit));
            }

            return EndTurn();
        }

        /// <summary>붕괴한 용병이 이번 차례에 말을 들을지 정한다.</summary>
        private void DecideActingOut(CombatUnit unit) => unit.IsActingOut = unit.IsCollapsed && Roll(CombatRules.ActOutChance);

        /// <summary>지금 용병을 묻을 수 있는 보스인지. 페이즈 2에서 한 번만 묻고, 묻고도 파티에 한 명은 남아야 한다. 숨지 않은 용병이 있어야 한다.</summary>
        public bool CanBury(CombatUnit unit)
            => !IsAlly(unit) && !unit.IsGrave && unit.IsInPhaseTwo && unit.BurialDamagePercent > 0 && !unit.HasBuried
               && FreeEnemyRanks > 0 && _allies.Count(ally => !ally.IsRevealed) > 1
               && _allies.Any(ally => !ally.IsRevealed && !ally.IsStealthed);

        /// <summary>
        /// 숨지 않은 용병 한 명을 무작위로 골라 산 채로 묻는다.
        /// 한 명을 노리는 공격처럼 도발한 용병에게 끌리고, 대신 맞아 줄 용병이 있으면 그 용병이 묻힌다.
        /// </summary>
        public IReadOnlyList<BattleEvent> TakeBurialTurn()
        {
            var boss = RequireTurn();
            if (!CanBury(boss)) throw new InvalidOperationException("지금은 묻을 수 없습니다.");

            var candidates = _allies.Where(unit => !unit.IsRevealed && !unit.IsStealthed).ToArray();
            var taunting = candidates.Where(unit => unit.IsTaunting).ToArray();
            if (taunting.Length > 0) candidates = taunting;
            Bury(boss, TakeCover(candidates[_rng.Next(candidates.Length)]));
            return EndTurn();
        }

        /// <summary>적의 빈 열의 수.</summary>
        private int FreeEnemyRanks => EnemyGroupData.MaxSize - _enemies.Sum(enemy => enemy.Size);

        /// <summary>지금 부하를 부를 수 있는 보스인지. 페이즈 2에서 정해진 라운드마다 부르고, 빈 열이 있어야 한다.</summary>
        public bool CanSummon(CombatUnit unit)
            => !IsAlly(unit) && unit.IsInPhaseTwo && unit.SummonCount > 0 && FreeEnemyRanks > 0
               && (unit.SummonRound == null || Round >= unit.SummonRound + unit.SummonInterval);

        /// <summary>
        /// 빈 열만큼 부하를 불러 맨 뒤에 세운다. 온 부하는 다음 라운드부터 행동한다.
        /// 보스를 살려 두고 부하만 잡아 골드를 모으지 못하게, 처음 부른 부하만 골드를 준다.
        /// </summary>
        public IReadOnlyList<BattleEvent> TakeSummonTurn()
        {
            var boss = RequireTurn();
            if (!CanSummon(boss)) throw new InvalidOperationException("지금은 부하를 부를 수 없습니다.");

            Emit(new BattleEvent(BattleEventType.Summoned, boss));
            var isFirst = boss.SummonRound == null;
            boss.SummonRound = Round;
            for (var count = Math.Min(boss.SummonCount, FreeEnemyRanks); count > 0; count--)
            {
                var unit = EnemyCatalog.CreateNumbered(boss.SummonedKind, ++boss.SummonedTotal);
                if (!isFirst) unit.Gold = 0;
                _enemies.Add(unit);
                Emit(new BattleEvent(BattleEventType.Joined, unit));
            }

            return EndTurn();
        }

        /// <summary>치트: 누구 차례든 남은 적과 정체를 드러낸 도플갱어를 모두 쓰러뜨리고 승리로 끝낸다.</summary>
        public void WinNow()
        {
            RequireTurn();
            _loot += _enemies.Sum(enemy => enemy.Gold);
            foreach (var enemy in _enemies) enemy.TakeDamage(enemy.Health);
            _enemies.Clear();
            foreach (var unit in _allies.Where(unit => unit.IsRevealed)) unit.TakeDamage(unit.Health);
            _allies.RemoveAll(unit => !unit.IsAlive);
            EndTurn();
        }

        /// <summary>치트: 누구 차례든 아군을 모두 쓰러뜨리고 패배로 끝낸다. 무덤에 묻힌 용병도 죽는다.</summary>
        public void LoseNow()
        {
            RequireTurn();
            foreach (var unit in _allies) unit.TakeDamage(unit.Health);
            _allies.Clear();
            EndTurn();
        }

        /// <summary>
        /// 치트: 누구 차례든 살아 있는 한 명을 바로 죽인다. 지금 차례인 인원이 죽으면 다음 차례로 넘어가고, 아니면 차례는 그대로다.
        /// 아군이 죽으면 맞아 죽었을 때처럼 도플갱어가 배고파한다.
        /// </summary>
        public IReadOnlyList<BattleEvent> KillNow(CombatUnit unit)
        {
            var current = RequireTurn();
            if (RankOf(unit) == 0) throw new ArgumentException("전투에 서 있지 않은 대상입니다.", nameof(unit));
            unit.TakeDamage(unit.Health);
            Kill(unit);
            WakeHunger(unit);
            CheckOutcome();
            if (unit == current) StartNextTurn();
            return FinishAction();
        }

        /// <summary>치트: 누구 차례든 서 있는 아군 한 명의 스트레스를 올린다. 최대가 되면 평소처럼 붕괴하거나 각성한다. 차례는 그대로고, 도플갱어는 받지 않는다.</summary>
        public IReadOnlyList<BattleEvent> AddStressNow(CombatUnit unit, int amount)
        {
            RequireStandingAlly(unit);
            ApplyStress(new[] { unit }, amount);
            return FinishAction();
        }

        /// <summary>
        /// 치트: 누구 차례든 서 있는 아군 한 명의 스트레스를 최대로 올리고, 확률과 상관없이 각성시키거나 붕괴시킨다.
        /// 이미 붕괴했거나 각성했어도 바뀐다. 차례는 그대로고, 도플갱어에게는 아무 일도 없다.
        /// </summary>
        public IReadOnlyList<BattleEvent> ResolveNow(CombatUnit unit, bool awakens)
        {
            RequireStandingAlly(unit);
            if (unit.FeelsStress)
            {
                var changed = unit.ChangeStress(GameRules.MaxStress);
                if (changed != 0) Emit(new BattleEvent(BattleEventType.StressChanged, unit) { Amount = changed });
                Resolve(unit, awakens);
            }

            return FinishAction();
        }

        private void RequireStandingAlly(CombatUnit unit)
        {
            RequireTurn();
            if (!IsAlly(unit) || RankOf(unit) == 0) throw new ArgumentException("파티의 열에 서 있지 않은 대상입니다.", nameof(unit));
        }

        /// <summary>치트: 보스의 남은 체력을 절반 깎는다. 차례는 그대로다. 기준 이하가 되면 평소처럼 페이즈 2가 되고, 이것으로 죽지는 않는다.</summary>
        public IReadOnlyList<BattleEvent> HalveBossHealth()
        {
            RequireTurn();
            foreach (var boss in _enemies.Where(CanHalve).ToArray())
            {
                var damage = boss.Health / 2;
                boss.TakeDamage(damage);
                Emit(new BattleEvent(BattleEventType.Damaged, boss) { Amount = damage });
                ChangePhase(boss);
            }

            return FinishAction();
        }

        public bool CanHalveBossHealth => Outcome == BattleOutcome.Ongoing && _enemies.Any(CanHalve);

        private static bool CanHalve(CombatUnit unit) => unit.IsBoss && unit.Health > 1;

        // ------------------------------------------------------------------
        // 계산
        // ------------------------------------------------------------------

        /// <returns>한 발이라도 맞았는지.</returns>
        private bool Attack(CombatUnit user, CombatSkill skill, CombatUnit target)
        {
            var wasHit = false;
            var wasCritical = false;
            for (var i = 0; i < skill.Hits && target.IsAlive; i++)
            {
                if (!Roll(HitChance(user, skill, target)))
                {
                    Emit(new BattleEvent(BattleEventType.Missed, target) { Skill = skill });
                    continue;
                }

                wasHit = true;
                if (skill.DamagePercent == 0) // 표식 찍기처럼 효과만 걸거나 스트레스만 주는 스킬
                {
                    if (skill.Stress > 0) Emit(new BattleEvent(BattleEventType.Frightened, target) { Skill = skill });
                    continue;
                }

                var critical = Roll(user.Stats.Critical);
                wasCritical |= critical;
                var damage = RollDamage(user, skill, target, critical);
                target.TakeDamage(damage);
                Emit(new BattleEvent(BattleEventType.Damaged, target) { Skill = skill, Amount = damage, IsCritical = critical });
                if (!critical) continue;
                ChangeStress(target, CombatRules.StressFromCritical);
                ChangeStress(user, -CombatRules.StressReliefFromCritical);
            }

            if (!target.IsAlive)
            {
                Kill(target);
                if (!target.IsGrave) ChangeStress(user, -CombatRules.StressReliefFromKill);
            }
            else if (wasHit)
            {
                ApplyEffects(user, skill, target, wasCritical);
                if (skill.PushesTarget) Swap(target, 1);
            }

            if (wasHit && skill.DamagePercent > 0) WakeHunger(target);
            return wasHit;
        }

        /// <summary>아군이나 자신에게 쓰는 스킬: 회복하고, 상태 이상을 없애고, 효과를 건다.</summary>
        private void Support(CombatUnit user, CombatSkill skill, CombatUnit target)
        {
            if (skill.MaxHeal > 0) Heal(skill, target);
            if (skill.CuresStatus)
            {
                target.Cure();
                Emit(new BattleEvent(BattleEventType.Cured, target) { Skill = skill });
            }

            ApplyEffects(user, skill, target, false);
        }

        /// <summary>한 명을 노린 공격을 실제로 받을 쪽. 대신 맞아 줄 용병이 있으면 그 용병이 받고, 대신 맞기는 끝난다.</summary>
        private CombatUnit TakeCover(CombatUnit target)
        {
            var guardian = target.Guardian;
            if (guardian == null) return target;
            target.Remove(StatusKind.Covered);
            Emit(new BattleEvent(BattleEventType.Covered, target) { Other = guardian });
            return guardian;
        }

        /// <summary>이 용병이 지켜 주던 아군의 대신 맞기를 없앤다.</summary>
        private void StopCovering(CombatUnit guardian)
        {
            foreach (var unit in SideOf(guardian))
                if (unit.Guardian == guardian) unit.Remove(StatusKind.Covered);
        }

        private void ApplyEffects(CombatUnit user, CombatSkill skill, CombatUnit target, bool wasCritical)
        {
            if (target.IsGrave) return; // 차례가 없으므로 효과가 걸리지 않는다.
            foreach (var effect in skill.Effects)
            {
                var isStun = effect.Kind == StatusKind.Stun;
                if (isStun && target.IsStunned) continue; // 이미 기절했으면 한 번만 쉰다.
                if (effect.Kind == StatusKind.Bleeding && target.Stats.IsBleedingImmune)
                {
                    // 확률을 굴리지 않고 언제나 알려서, 운이 나빠 안 걸린 것으로 보이지 않게 한다.
                    Emit(new BattleEvent(BattleEventType.Immune, target) { Skill = skill });
                    continue;
                }

                var chance = effect.Chance;
                if (isStun)
                {
                    // 저항이 100%면 치명타 보너스가 있어도 기절하지 않는다.
                    var resistance = target.Stats.StunResistance;
                    chance = resistance >= 100 ? 0 : chance + (wasCritical ? CombatRules.CriticalStunBonus : 0) - resistance;
                }
                if (!Roll(chance))
                {
                    if (isStun) Emit(new BattleEvent(BattleEventType.StunResisted, target) { Skill = skill });
                    continue;
                }

                var isCover = effect.Kind == StatusKind.Covered;
                if (isCover) StopCovering(user); // 한 번에 한 명만 지킨다.
                var status = new CombatStatus(effect.Kind, effect.Power, isStun ? 1 : CombatRules.StatusTurns,
                    skill.Info.Id, target == _turnOrder[0], isCover ? user : null);
                target.AddStatus(status);
                Emit(new BattleEvent(BattleEventType.StatusApplied, target) { Skill = skill, Status = status });
            }
        }

        /// <summary>동료가 다치면 숨어 있던 도플갱어가 배고파한다. 자기가 다친 것으로는 배고파하지 않는다.</summary>
        private void WakeHunger(CombatUnit wounded)
        {
            if (!IsAlly(wounded) || wounded.IsRevealed) return;
            foreach (var unit in _allies)
            {
                if (unit == wounded || !unit.IsDoppelganger || !IsControllable(unit)) continue;
                unit.IsHungry = true;
                Emit(new BattleEvent(BattleEventType.Hungered, unit));
            }
        }

        /// <summary>남은 체력 비율이 가장 낮은 다친 동료. 같으면 앞 열이다. 없으면 null.</summary>
        private CombatUnit FindPrey() => _allies
            .Where(unit => !unit.IsRevealed && unit.Health < unit.MaxHealth)
            .OrderBy(unit => (double)unit.Health / unit.MaxHealth)
            .FirstOrDefault();

        private void ChangeStress(CombatUnit unit, int amount) => ChangeStress(new[] { unit }, amount);

        /// <summary>어두우면 오르는 양이 늘어난다. 줄어드는 양은 그대로다.</summary>
        private void ChangeStress(IReadOnlyList<CombatUnit> units, int amount) => ApplyStress(units, InLight(amount));

        /// <summary>지금 불빛에서 실제로 바뀌는 스트레스.</summary>
        private int InLight(int stress) => stress > 0 && _isDark() ? CombatRules.DarkStress(stress) : stress;

        /// <summary>받는 스트레스는 장착 아이템만큼 줄어든다. 실제로 바뀌었을 때만 알린다. 모두의 스트레스를 먼저 바꾼 뒤 앞에서부터 한 명씩 판정한다. 앞사람이 각성하면 뒷사람은 스트레스가 내려가 붕괴를 면할 수 있고, 붕괴하면 뒷사람도 이어서 200이 될 수 있다.</summary>
        private void ApplyStress(IReadOnlyList<CombatUnit> units, int amount)
        {
            foreach (var unit in units)
            {
                var changed = unit.ChangeStress(unit.Stats.StressTaken(amount));
                if (changed != 0) Emit(new BattleEvent(BattleEventType.StressChanged, unit) { Amount = changed });
            }

            foreach (var unit in units) TestResolve(unit, amount);
        }

        /// <summary>스트레스를 받아 최대가 됐으면 붕괴하거나 각성하고, 충분히 내려갔으면 붕괴가 풀린다. 이미 붕괴했으면 다시 판정하지 않는다.</summary>
        /// <param name="amount">방금 바꾸려던 양. 이미 최대여서 실제로는 오르지 않았어도 판정한다.</param>
        private void TestResolve(CombatUnit unit, int amount)
        {
            if (!unit.FeelsStress || !unit.IsAlive) return;
            if (unit.IsCollapsed)
            {
                if (unit.Stress > GameRules.CalmStress) return;
                unit.CalmDown();
                Emit(new BattleEvent(BattleEventType.Calmed, unit));
            }
            else if (amount > 0 && unit.Stress >= GameRules.MaxStress)
            {
                Resolve(unit, Roll(CombatRules.AwakenChance));
            }
        }

        /// <summary>각성하거나 붕괴한다. 각성하면 다른 용병의 스트레스가 줄고, 붕괴하면 오른다. 이미 붕괴한 용병은 다시 판정하지 않으므로 이어지는 붕괴는 끝이 있다.</summary>
        private void Resolve(CombatUnit unit, bool awakens)
        {
            if (awakens) unit.Awaken();
            else unit.Collapse();
            Emit(new BattleEvent(awakens ? BattleEventType.Awakened : BattleEventType.Collapsed, unit));
            if (RankOf(unit) == 0) return; // 묻힌 용병은 동료가 볼 수 없다.
            ChangeStress(_allies.Where(ally => ally != unit).ToArray(),
                awakens ? -CombatRules.StressReliefFromAwakening : CombatRules.StressFromCollapse);
        }

        /// <summary>지금 파티의 열에 서 있는 용병 모두의 스트레스를 올린다. 묻힌 용병은 빠진다.</summary>
        private void StressParty(int amount) => ChangeStress(_allies, amount);

        private int RollDamage(CombatUnit user, CombatSkill skill, CombatUnit target, bool critical)
        {
            // 0.5 근처의 반올림이 어긋나지 않도록 십진수로 계산한다.
            var attack = critical
                ? user.Stats.MaxAttack * CombatRules.CriticalMultiplier
                : _rng.Next(user.Stats.MinAttack, user.Stats.MaxAttack + 1);
            var darkness = _isDark() && IsHostile(user) ? (100 + CombatRules.DarkEnemyDamageBonus) / 100m : 1m;
            return DamageOf(skill, attack, darkness * (100 - target.Stats.Protection) / 100m
                * user.DamageMultiplier(StatusKind.DamageDealt) * target.DamageMultiplier(StatusKind.DamageTaken));
        }

        /// <summary>공격력이 attack으로 정해졌을 때 한 발의 피해. 스킬 설명에 보이는 피해도 이것으로 계산한다.</summary>
        internal static int DamageOf(CombatSkill skill, decimal attack, decimal multiplier)
            => Math.Max(CombatRules.MinDamage, (int)Math.Round(attack * skill.DamagePercent / 100m * multiplier, MidpointRounding.AwayFromZero));

        /// <summary>체력이 기준 이하인 보스를 페이즈 2로 바꾼다. 차례는 쓰지 않는다. 바뀌었으면 true.</summary>
        private bool ChangePhase(CombatUnit unit)
        {
            if (!unit.TryEnterPhaseTwo()) return false;
            Emit(new BattleEvent(BattleEventType.PhaseChanged, unit));
            return true;
        }

        /// <summary>용병을 파티의 열에서 빼고 적 1열에 무덤을 세운다.</summary>
        private void Bury(CombatUnit boss, CombatUnit unit)
        {
            boss.HasBuried = true;
            unit.Remove(StatusKind.Taunt);
            unit.Remove(StatusKind.Stealth);
            unit.Remove(StatusKind.Covered);
            StopCovering(unit);
            _allies.Remove(unit);
            _turnOrder.Remove(unit);

            var grave = EnemyCatalog.CreateGrave(unit, boss.BurialDamagePercent, Round);
            _enemies.Insert(0, grave);
            var stress = unit.ChangeStress(unit.Stats.StressTaken(InLight(CombatRules.StressFromBurial)));
            Emit(new BattleEvent(BattleEventType.Buried, unit) { Other = grave, Amount = stress });
            TestResolve(unit, CombatRules.StressFromBurial);
            StressParty(CombatRules.StressFromAllyBurial);
            EndFullStealth();
        }

        /// <summary>라운드가 끝날 때 묻힌 용병이 피해를 받는다. 죽으면 무덤 자리에 해골 병사가 선다. 묻힌 라운드에는 받지 않는다.</summary>
        private void HurtBuried()
        {
            for (var i = 0; i < _enemies.Count; i++)
            {
                var grave = _enemies[i];
                if (!grave.IsGrave || grave.BurialRound == Round) continue;
                var unit = grave.Buried;
                var damage = Math.Max(CombatRules.MinDamage, (unit.MaxHealth * grave.BurialDamagePercent + 99) / 100);
                unit.TakeDamage(damage);
                Emit(new BattleEvent(BattleEventType.BurialDamaged, unit) { Other = grave, Amount = damage });
                if (unit.IsAlive) continue;

                _enemies[i] = EnemyCatalog.CreateRisen(unit);
                Emit(new BattleEvent(BattleEventType.Risen, grave) { Other = _enemies[i] });
                StressParty(CombatRules.StressFromAllyDeath);
            }
        }

        private void Heal(CombatSkill skill, CombatUnit target)
        {
            var healed = target.Restore(_rng.Next(skill.MinHeal, skill.MaxHeal + 1));
            Emit(new BattleEvent(BattleEventType.Healed, target) { Skill = skill, Amount = healed });
        }

        private void Kill(CombatUnit unit)
        {
            Emit(new BattleEvent(BattleEventType.Died, unit));
            StopCovering(unit);
            SideOf(unit).Remove(unit);
            _turnOrder.Remove(unit);
            _loot += unit.Gold;
            if (IsAlly(unit) && !unit.IsRevealed) StressParty(CombatRules.StressFromAllyDeath);

            if (unit.IsGrave)
            {
                _allies.Insert(0, unit.Buried); // 1열로 돌아오고, 다음 라운드부터 행동한다.
                Emit(new BattleEvent(BattleEventType.Unburied, unit.Buried) { Other = unit });
            }

            if (unit.IsBoss) BreakGraves();
            EndFullStealth();
        }

        /// <summary>보스가 죽으면 남은 무덤이 무너져 묻힌 용병이 풀려난다.</summary>
        private void BreakGraves()
        {
            foreach (var grave in _enemies.Where(enemy => enemy.IsGrave).ToArray())
            {
                grave.TakeDamage(grave.Health);
                Kill(grave);
            }
        }

        /// <summary>한쪽이 모두 숨어 있으면 노릴 상대가 없어 전투가 끝나지 않으므로 은신이 풀린다. 정체를 드러낸 도플갱어는 적이 노리지 않는다.</summary>
        private void EndFullStealth()
        {
            foreach (var side in new[] { _allies, _enemies })
                if (side.All(unit => unit.IsStealthed || unit.IsRevealed))
                    foreach (var unit in side) unit.Remove(StatusKind.Stealth);
        }

        /// <summary>옆 열의 아군과 자리를 바꾼다. 아무도 없으면 움직이지 않는다.</summary>
        private void Swap(CombatUnit unit, int direction)
        {
            if (!CanMove(unit, direction)) return;
            var side = SideOf(unit);
            var from = side.IndexOf(unit);
            var other = side[from + direction];
            side[from + direction] = unit;
            side[from] = other;
            Emit(new BattleEvent(BattleEventType.Swapped, unit) { Other = other });
        }

        private bool Roll(int percent) => _rng.Next(100) < percent;

        // ------------------------------------------------------------------
        // 차례
        // ------------------------------------------------------------------

        /// <summary>라운드마다 파티가 모두 행동한 뒤 적이 모두 행동한다. 같은 편 안에서는 속도로 순서를 정한다.</summary>
        private void StartRound()
        {
            Round++;
            _turnOrder.Clear();
            _turnOrder.AddRange(_allies.Concat(_enemies)
                .Where(unit => !unit.IsGrave)
                .Select(unit => (unit, roll: unit.Stats.Speed + _rng.Next(1, CombatRules.InitiativeDie + 1), tie: _rng.Next()))
                .OrderByDescending(entry => IsAlly(entry.unit))
                .ThenByDescending(entry => entry.roll)
                .ThenBy(entry => entry.tie)
                .Select(entry => entry.unit));
        }

        /// <summary>지금 차례를 끝내고, 행동할 수 있는 인원의 차례가 올 때까지 진행한다. 그동안 일어난 일을 모두 돌려준다.</summary>
        private IReadOnlyList<BattleEvent> EndTurn()
        {
            _turnOrder[0].PassTurn(status => status.EndsWithTurns);
            _turnOrder[0].IsActingOut = false;
            _turnOrder.RemoveAt(0);
            CheckOutcome();
            StartNextTurn();
            return FinishAction();
        }

        /// <summary>전투가 이어지면 행동할 수 있는 인원의 차례가 올 때까지 진행한다.</summary>
        private void StartNextTurn()
        {
            while (Outcome == BattleOutcome.Ongoing && !BeginTurn()) CheckOutcome();
        }

        /// <summary>전투가 끝났으면 마무리하고, 그동안 일어난 일을 모두 돌려준다.</summary>
        private IReadOnlyList<BattleEvent> FinishAction()
        {
            if (Outcome != BattleOutcome.Ongoing)
            {
                _turnOrder.Clear();
                if (Outcome != BattleOutcome.Victory) AbandonBuried();
                foreach (var unit in _allies.Where(unit => unit.IsRevealed)) Emit(new BattleEvent(BattleEventType.Vanished, unit));
                _allies.RemoveAll(unit => unit.IsRevealed);
                Emit(new BattleEvent(BattleEventType.Ended));
            }

            var events = _events;
            _events = new List<BattleEvent>();
            return events;
        }

        /// <summary>도망치거나 패배하면 무덤에 남은 용병은 죽는다.</summary>
        private void AbandonBuried()
        {
            foreach (var grave in _enemies.Where(unit => unit.IsGrave))
            {
                grave.Buried.TakeDamage(grave.Buried.Health);
                if (Outcome != BattleOutcome.Escaped) continue;
                Emit(new BattleEvent(BattleEventType.LeftBehind, grave.Buried) { Other = grave });
                StressParty(CombatRules.StressFromAllyDeath);
            }
        }

        private void CheckOutcome()
        {
            if (Outcome != BattleOutcome.Ongoing) return;
            if (_allies.All(unit => unit.IsRevealed)) Outcome = BattleOutcome.Defeat; // 모두 죽었거나 정체를 드러낸 도플갱어만 남았다.
            else if (_enemies.Count == 0 && !_allies.Any(unit => unit.IsRevealed)) Outcome = BattleOutcome.Victory;
        }

        /// <summary>
        /// 다음 차례를 시작한다. 출혈과 독의 피해를 먼저 받고, 기절했으면 차례를 쉰다.
        /// 피해로 죽거나 쉬어서 행동하지 못하면 false.
        /// </summary>
        private bool BeginTurn()
        {
            if (_turnOrder.Count == 0)
            {
                HurtBuried();
                StartRound();
                Emit(new BattleEvent(BattleEventType.RoundStarted));
                if (_isDark()) ApplyStress(_allies, CombatRules.StressFromDarkness);
            }

            var unit = _turnOrder[0];
            foreach (var status in unit.Statuses.Where(status => status.IsDamageOverTime).ToArray())
            {
                unit.TakeDamage(CombatRules.DamageOverTime);
                unit.PassTurn(each => each.Kind == status.Kind);
                Emit(new BattleEvent(BattleEventType.StatusDamaged, unit) { Status = status, Amount = CombatRules.DamageOverTime });
                WakeHunger(unit);
                if (!unit.IsAlive)
                {
                    Kill(unit);
                    return false;
                }

                if (ChangePhase(unit)) break; // 남은 출혈과 독도 함께 사라졌다.
            }

            if (!unit.IsStunned)
            {
                DecideActingOut(unit);
                return true;
            }

            unit.Remove(StatusKind.Stun);
            unit.PassTurn(status => status.EndsWithTurns);
            Emit(new BattleEvent(BattleEventType.TurnSkipped, unit));
            _turnOrder.RemoveAt(0);
            return false;
        }

        private CombatUnit RequireTurn() => Current ?? throw new InvalidOperationException("이미 끝난 전투입니다.");

        private void Emit(BattleEvent battleEvent) => _events.Add(battleEvent);

        private List<CombatUnit> SideOf(CombatUnit unit) => IsAlly(unit) ? _allies : _enemies;

        private List<CombatUnit> OpponentsOf(CombatUnit unit) => IsAlly(unit) ? _enemies : _allies;
    }
}
