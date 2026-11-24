using System;
using System.Collections.Generic;
using System.Linq;
using TacticsDungeon.Domain.Catalog;
using TacticsDungeon.Domain.Party;
using TacticsDungeon.Domain.Shared;
using TacticsDungeon.Domain.Shared.Events;

namespace TacticsDungeon.Domain.Encounter
{
    public enum EncounterStatus
    {
        Pending = 0,
        Active = 1,
        Won = 2,
        Wiped = 3
    }

    /// <summary>
    /// Encounter aggregate — separate from Run. Owns Board, Turn order, AP spend, Downed/Wipe.
    /// </summary>
    public sealed class Encounter
    {
        readonly List<Hero> _heroes = new List<Hero>();
        readonly List<Enemy> _enemies = new List<Enemy>();
        readonly List<Unit> _turnOrder = new List<Unit>();
        readonly DomainEventCollector _events;

        int _turnIndex;
        Turn _currentTurn;

        public EntityId Id { get; }
        public EntityId? RunId { get; }
        public EntityId RoomId { get; }
        public Board Board { get; }
        public EncounterStatus Status { get; private set; }
        public Turn CurrentTurn => _currentTurn;
        public IReadOnlyList<Hero> Heroes => _heroes;
        public IReadOnlyList<Enemy> Enemies => _enemies;
        public IReadOnlyList<Unit> TurnOrder => _turnOrder;
        public DomainEventCollector Events => _events;

        public Encounter(
            EntityId roomId,
            IEnumerable<Hero> heroes,
            IEnumerable<(Enemy enemy, GridPosition position)> enemies,
            IEnumerable<GridPosition> heroPositions = null,
            EntityId? runId = null,
            Board board = null,
            DomainEventCollector events = null)
        {
            Id = EntityId.New("encounter");
            RoomId = roomId;
            RunId = runId;
            Board = board ?? new Board();
            _events = events ?? new DomainEventCollector();
            Status = EncounterStatus.Pending;

            _heroes.AddRange(heroes ?? throw new ArgumentNullException(nameof(heroes)));
            if (_heroes.Count == 0)
                throw new ArgumentException("Encounter requires Heroes.", nameof(heroes));

            var positions = (heroPositions ?? DefaultHeroPositions(_heroes.Count)).ToList();
            if (positions.Count < _heroes.Count)
                throw new ArgumentException("Not enough hero spawn positions.");

            for (var i = 0; i < _heroes.Count; i++)
                Board.Place(_heroes[i], positions[i]);

            foreach (var (enemy, position) in enemies ?? Array.Empty<(Enemy, GridPosition)>())
            {
                _enemies.Add(enemy);
                Board.Place(enemy, position);
            }
        }

        public void Start()
        {
            EnsureStatus(EncounterStatus.Pending);
            RebuildTurnOrder();
            Status = EncounterStatus.Active;
            _events.Raise(new EncounterStarted(Id, RoomId));
            BeginNextEligibleTurn();
        }

        public void SpendActionPoints(int cost)
        {
            EnsureActiveTurn();
            _currentTurn.Spend(cost);
        }

        public AbilityResolution ResolveAbility(string abilityId, EntityId targetId)
        {
            EnsureActiveTurn();
            if (!(_currentTurn.Actor is Hero hero))
                throw new InvalidOperationException("Only Heroes resolve Abilities via this API in MVP.");

            var ability = hero.FindAbility(abilityId)
                ?? throw new InvalidOperationException($"Unknown Ability '{abilityId}'.");

            if (!_currentTurn.ActionPoints.CanSpend(ability.ActionPointCost))
                throw new InvalidOperationException("Insufficient AP.");

            if (!Board.TryFindUnit(targetId, out var targetPos, out var target))
                throw new InvalidOperationException("Target not on Board.");

            if (!Board.TryFindUnit(hero.Id, out var actorPos, out _))
                throw new InvalidOperationException("Actor not on Board.");

            var range = ability.ResolveRange();
            if (ability.TargetKind != AbilityTargetKind.Self &&
                actorPos.ManhattanDistance(targetPos) > range)
                throw new InvalidOperationException("Target out of range.");

            _currentTurn.Spend(ability.ActionPointCost);
            var damage = 0;
            if (ability.TargetKind != AbilityTargetKind.Self && ability.ResolvePower() > 0)
            {
                damage = target.ApplyDamage(ability.ResolvePower());
                if (target.IsDowned)
                    _events.Raise(new UnitDowned(Id, target.Id));
            }

            var resolution = new AbilityResolution(hero.Id, abilityId, targetId, damage, ability.ActionPointCost);
            _events.Raise(new AbilityResolved(Id, hero.Id, abilityId, targetId, damage, ability.ActionPointCost));
            EvaluateEndConditions();
            return resolution;
        }

        public void EndCurrentTurn()
        {
            EnsureStatus(EncounterStatus.Active);
            if (_currentTurn == null)
                throw new InvalidOperationException("No active Turn.");

            var actorId = _currentTurn.Actor.Id;
            _currentTurn.End();
            _events.Raise(new TurnEnded(Id, actorId));
            EvaluateEndConditions();
            if (Status == EncounterStatus.Active)
                BeginNextEligibleTurn();
        }

        /// <summary>
        /// Applies damage outside Ability resolution (traps, DoTs, tests) and re-checks win/wipe.
        /// Downed Units remain on their Cell.
        /// </summary>
        public int ApplyDamage(EntityId unitId, int amount)
        {
            EnsureStatus(EncounterStatus.Active);
            if (!Board.TryFindUnit(unitId, out _, out var unit))
                throw new InvalidOperationException("Unit not on Board.");

            var dealt = unit.ApplyDamage(amount);
            if (dealt > 0 && unit.IsDowned)
                _events.Raise(new UnitDowned(Id, unit.Id));
            EvaluateEndConditions();
            return dealt;
        }

        public Loot BuildLoot()
        {
            var defeated = _enemies.Where(e => e.IsDowned).ToList();
            return Loot.FromDefeatedEnemies(defeated);
        }

        void BeginNextEligibleTurn()
        {
            var safety = _turnOrder.Count * 2 + 1;
            while (safety-- > 0)
            {
                if (_turnOrder.Count == 0)
                    return;

                var actor = _turnOrder[_turnIndex % _turnOrder.Count];
                _turnIndex = (_turnIndex + 1) % _turnOrder.Count;
                _currentTurn = new Turn(actor);
                _currentTurn.Begin();

                if (_currentTurn.WasSkipped)
                {
                    _events.Raise(new TurnStarted(Id, actor.Id, 0));
                    _events.Raise(new TurnEnded(Id, actor.Id));
                    continue;
                }

                _events.Raise(new TurnStarted(Id, actor.Id, _currentTurn.ActionPoints.Current));
                return;
            }
        }

        void RebuildTurnOrder()
        {
            _turnOrder.Clear();
            _turnOrder.AddRange(
                _heroes.Cast<Unit>()
                    .Concat(_enemies)
                    .OrderByDescending(u => u.Initiative)
                    .ThenBy(u => u.DisplayName, StringComparer.Ordinal));
            _turnIndex = 0;
        }

        void EvaluateEndConditions()
        {
            if (_heroes.All(h => h.IsDowned))
            {
                Status = EncounterStatus.Wiped;
                _events.Raise(new Wipe(Id, RunId.GetValueOrDefault()));
                return;
            }

            if (_enemies.All(e => e.IsDowned))
            {
                Status = EncounterStatus.Won;
                _events.Raise(new EncounterWon(Id, RunId.GetValueOrDefault()));
            }
        }

        void EnsureActiveTurn()
        {
            EnsureStatus(EncounterStatus.Active);
            if (_currentTurn == null || !_currentTurn.IsActive)
                throw new InvalidOperationException("No active Turn.");
        }

        void EnsureStatus(EncounterStatus expected)
        {
            if (Status != expected)
                throw new InvalidOperationException($"Encounter status is {Status}, expected {expected}.");
        }

        static IEnumerable<GridPosition> DefaultHeroPositions(int count)
        {
            for (var i = 0; i < count; i++)
                yield return new GridPosition(1, 2 + i);
        }
    }

    public readonly struct AbilityResolution
    {
        public EntityId ActorId { get; }
        public string AbilityId { get; }
        public EntityId TargetId { get; }
        public int DamageDealt { get; }
        public int ActionPointsSpent { get; }

        public AbilityResolution(
            EntityId actorId,
            string abilityId,
            EntityId targetId,
            int damageDealt,
            int actionPointsSpent)
        {
            ActorId = actorId;
            AbilityId = abilityId;
            TargetId = targetId;
            DamageDealt = damageDealt;
            ActionPointsSpent = actionPointsSpent;
        }
    }
}
