// STUB: Domain/Encounter — prefer Domain branch types on merge; keep ubiquitous language identical.
using System;
using System.Collections.Generic;
using System.Linq;

namespace TacticsDungeonCrawler.Domain.Encounter
{
    /// <summary>
    /// Aggregate root for grid combat. Presentation talks to this via Move / BasicAttack /
    /// UseAbility / EndTurn. Legal Cells are queryable for range ghosts.
    /// </summary>
    public sealed class Encounter
    {
        public Board Board { get; }
        public IReadOnlyList<Unit> Units => _units;
        public InitiativeOrder Initiative { get; } = new();
        public Turn Turn { get; } = new();
        public EncounterOutcome Outcome { get; private set; } = EncounterOutcome.InProgress;
        public EncounterEventBus Events { get; } = new();

        readonly List<Unit> _units = new();

        public Encounter(Board board)
        {
            Board = board ?? throw new ArgumentNullException(nameof(board));
        }

        public void AddUnit(Unit unit)
        {
            if (Outcome != EncounterOutcome.InProgress)
                return;

            var cell = Board.GetCell(unit.Position);
            if (!cell.Walkable || cell.IsOccupied)
                throw new InvalidOperationException($"Cannot place {unit.Id} on {unit.Position}.");

            cell.SetOccupant(unit);
            _units.Add(unit);
        }

        public void Start()
        {
            Initiative.Rebuild(_units);
            var first = Initiative.Order.Count > 0 ? Initiative.Order[0] : null;
            BeginTurn(first);
        }

        public Unit ActiveUnit => Turn.ActiveUnit;

        public bool IsPlayerControllable(Unit unit) =>
            Outcome == EncounterOutcome.InProgress
            && unit != null
            && !unit.IsDowned
            && unit.Team == Team.Hero
            && ReferenceEquals(unit, ActiveUnit);

        public IReadOnlyList<CellCoord> GetLegalMoveCells(Unit unit)
        {
            var result = new List<CellCoord>();
            if (unit == null || unit.IsDowned || unit.Ap <= 0)
                return result;

            var remaining = unit.Ap;
            var visited = new HashSet<CellCoord> { unit.Position };
            var frontier = new Queue<(CellCoord coord, int cost)>();
            frontier.Enqueue((unit.Position, 0));

            while (frontier.Count > 0)
            {
                var (coord, cost) = frontier.Dequeue();
                foreach (var neighbor in Board.Neighbors4(coord))
                {
                    if (!neighbor.Walkable || neighbor.IsOccupied)
                        continue;
                    if (visited.Contains(neighbor.Coord))
                        continue;

                    var nextCost = cost + 1;
                    if (nextCost > remaining)
                        continue;

                    visited.Add(neighbor.Coord);
                    result.Add(neighbor.Coord);
                    frontier.Enqueue((neighbor.Coord, nextCost));
                }
            }

            return result;
        }

        public IReadOnlyList<CellCoord> GetLegalAbilityCells(Unit unit, AbilityDefinition ability)
        {
            var result = new List<CellCoord>();
            if (unit == null || ability == null || unit.IsDowned || unit.Ap < ability.ApCost)
                return result;

            var range = EffectiveRange(ability);
            for (var x = 0; x < Board.Width; x++)
            for (var y = 0; y < Board.Height; y++)
            {
                var coord = new CellCoord(x, y);
                var dist = unit.Position.ManhattanTo(coord);
                if (dist > range)
                    continue;

                if (ability.Targeting == AbilityTargeting.Self)
                {
                    if (coord == unit.Position)
                        result.Add(coord);
                    continue;
                }

                if (ability.Targeting == AbilityTargeting.Cell)
                {
                    result.Add(coord);
                    continue;
                }

                var cell = Board.GetCell(coord);
                if (cell.Occupant == null || cell.Occupant.IsDowned)
                    continue;

                if (ability.Targeting == AbilityTargeting.SingleEnemy
                    && cell.Occupant.Team != unit.Team)
                    result.Add(coord);

                if (ability.Targeting == AbilityTargeting.SingleAlly
                    && cell.Occupant.Team == unit.Team)
                    result.Add(coord);
            }

            return result;
        }

        public bool TryMove(Unit unit, CellCoord destination)
        {
            if (!IsActionAllowed(unit))
                return false;

            var legal = GetLegalMoveCells(unit);
            if (!legal.Contains(destination))
                return false;

            // BFS path cost (obstacles may force longer than Manhattan).
            var pathCost = PathCost(unit.Position, destination, unit.Ap);
            if (pathCost < 0 || !unit.TrySpendAp(pathCost))
                return false;

            var from = unit.Position;
            Board.GetCell(from).ClearOccupant();
            unit.PlaceAt(destination);
            Board.GetCell(destination).SetOccupant(unit);

            Events.Raise(new UnitMoved(unit, from, destination, pathCost));
            Events.NotifyStateChanged();
            return true;
        }

        public bool TryBasicAttack(Unit unit, CellCoord targetCell) =>
            TryUseAbility(unit, unit?.BasicAttack?.Id, targetCell);

        public bool TryUseAbility(Unit unit, string abilityId, CellCoord targetCell)
        {
            if (!IsActionAllowed(unit) || string.IsNullOrEmpty(abilityId))
                return false;

            var ability = unit.FindAbility(abilityId);
            if (ability == null)
                return false;

            var legal = GetLegalAbilityCells(unit, ability);
            if (!legal.Contains(targetCell))
                return false;

            if (!unit.TrySpendAp(ability.ApCost))
                return false;

            var damage = ability.Damage;
            var healing = ability.Healing;
            var aoe = ability.AoERadius;

            // Orb sockets (sandbox stubs until Catalog).
            if (ability.OrbSocket == OrbKind.Bloodprice && damage > 0)
            {
                damage += 3;
                var selfDmg = unit.ApplyDamage(2);
                Events.Raise(new OrbApplied(
                    OrbKind.Bloodprice, unit, ability.Id,
                    $"Bloodprice: +3 damage, {selfDmg} self HP."));
                if (unit.IsDowned)
                    HandleDowned(unit);
            }
            else if (ability.OrbSocket == OrbKind.Widen)
            {
                aoe += 1;
                Events.Raise(new OrbApplied(
                    OrbKind.Widen, unit, ability.Id,
                    "Widen: AoE radius +1."));
            }

            if (!unit.IsDowned)
                ApplyAbilityEffects(unit, ability, targetCell, damage, healing, aoe);

            EvaluateOutcome();
            Events.NotifyStateChanged();
            return true;
        }

        public void EndTurn()
        {
            if (Outcome != EncounterOutcome.InProgress)
                return;

            var ending = ActiveUnit;
            Turn.End();
            Initiative.Rebuild(_units);

            if (Initiative.Order.Count == 0)
            {
                EvaluateOutcome();
                return;
            }

            Unit next;
            var endIdx = ending != null ? Initiative.IndexOf(ending) : -1;
            if (endIdx < 0)
            {
                next = Initiative.Order[0];
            }
            else
            {
                var nextIdx = (endIdx + 1) % Initiative.Order.Count;
                if (nextIdx == 0)
                    Turn.AdvanceRound();
                next = Initiative.Order[nextIdx];
            }

            BeginTurn(next);
        }

        bool IsActionAllowed(Unit unit) =>
            Outcome == EncounterOutcome.InProgress
            && unit != null
            && !unit.IsDowned
            && ReferenceEquals(unit, ActiveUnit)
            && Turn.Phase == TurnPhase.Active;

        void BeginTurn(Unit unit)
        {
            if (unit == null || unit.IsDowned)
            {
                EvaluateOutcome();
                return;
            }

            Turn.Begin(unit);
            Events.Raise(new TurnStarted(unit, Turn.Round));
            Events.NotifyStateChanged();
        }

        void ApplyAbilityEffects(
            Unit caster,
            AbilityDefinition ability,
            CellCoord targetCell,
            int damage,
            int healing,
            int aoeRadius)
        {
            var targets = new HashSet<Unit>();

            if (ability.Targeting == AbilityTargeting.Self || aoeRadius > 0)
            {
                foreach (var cell in Board.AllCells())
                {
                    if (cell.Occupant == null || cell.Occupant.IsDowned)
                        continue;
                    if (cell.Coord.ManhattanTo(targetCell) <= aoeRadius
                        || (aoeRadius == 0 && cell.Coord == targetCell))
                    {
                        if (aoeRadius > 0)
                        {
                            // AoE hits enemies for damage, allies for healing when both present.
                            if (damage > 0 && cell.Occupant.Team != caster.Team)
                                targets.Add(cell.Occupant);
                            if (healing > 0 && cell.Occupant.Team == caster.Team)
                                targets.Add(cell.Occupant);
                        }
                        else if (cell.Coord == targetCell)
                        {
                            targets.Add(cell.Occupant);
                        }
                    }
                }

                if (ability.Targeting == AbilityTargeting.Self && aoeRadius == 0)
                    targets.Add(caster);
            }
            else
            {
                var cell = Board.GetCell(targetCell);
                if (cell.Occupant != null && !cell.Occupant.IsDowned)
                    targets.Add(cell.Occupant);
            }

            // Channeler Siphon: damage enemy + heal self.
            if (ability.Id == "channeler_drain" && healing > 0)
            {
                caster.ApplyHealing(healing);
            }

            foreach (var target in targets)
            {
                if (damage > 0 && target.Team != caster.Team)
                {
                    var dealt = target.ApplyDamage(damage);
                    Events.Raise(new DamageApplied(caster, target, dealt, ability.Id));
                    if (target.IsDowned)
                        HandleDowned(target);
                }

                if (healing > 0 && target.Team == caster.Team)
                    target.ApplyHealing(healing);
            }
        }

        void HandleDowned(Unit unit)
        {
            Board.GetCell(unit.Position).ClearOccupant();

            if (unit is Hero hero)
                Events.Raise(new HeroDowned(hero));
            else if (unit is Enemy enemy)
                Events.Raise(new EnemyDefeated(enemy));

            Initiative.Rebuild(_units);
        }

        void EvaluateOutcome()
        {
            if (Outcome != EncounterOutcome.InProgress)
                return;

            var heroesAlive = _units.Any(u => u.Team == Team.Hero && !u.IsDowned);
            var enemiesAlive = _units.Any(u => u.Team == Team.Enemy && !u.IsDowned);

            if (!enemiesAlive)
            {
                Outcome = EncounterOutcome.Won;
                Events.Raise(new EncounterWon(Turn.Round));
                Events.NotifyStateChanged();
            }
            else if (!heroesAlive)
            {
                Outcome = EncounterOutcome.Lost;
                Events.Raise(new EncounterLost(Turn.Round));
                Events.NotifyStateChanged();
            }
        }

        static int EffectiveRange(AbilityDefinition ability) => ability.Range;

        int PathCost(CellCoord from, CellCoord to, int maxAp)
        {
            if (from == to)
                return 0;

            var visited = new HashSet<CellCoord> { from };
            var frontier = new Queue<(CellCoord coord, int cost)>();
            frontier.Enqueue((from, 0));

            while (frontier.Count > 0)
            {
                var (coord, cost) = frontier.Dequeue();
                foreach (var neighbor in Board.Neighbors4(coord))
                {
                    if (!neighbor.Walkable)
                        continue;
                    // Allow stepping onto destination even if conceptually occupied check —
                    // destination was already validated empty.
                    if (neighbor.Coord != to && neighbor.IsOccupied)
                        continue;
                    if (!visited.Add(neighbor.Coord))
                        continue;

                    var next = cost + 1;
                    if (next > maxAp)
                        continue;
                    if (neighbor.Coord == to)
                        return next;
                    frontier.Enqueue((neighbor.Coord, next));
                }
            }

            return -1;
        }
    }
}
