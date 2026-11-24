using System;
using System.Collections.Generic;
using System.Linq;
using TacticsDungeonCrawler.Domain.Catalog;
using TacticsDungeonCrawler.Domain.Party;
using TacticsDungeonCrawler.Domain.Shared;

namespace TacticsDungeonCrawler.Domain.Encounter
{
    public sealed class AbilityResolution
    {
        public List<DomainEvent> Events { get; } = new List<DomainEvent>();
        public List<string> TargetIds { get; } = new List<string>();
        public int ApCost { get; set; }
        public int BloodpriceSelfDamage { get; set; }
    }

    public static class AbilityResolver
    {
        public static AbilityResolution Resolve(
            Hero caster,
            AbilityInstance ability,
            CellCoord? targetCell,
            Board board,
            IReadOnlyDictionary<string, ICombatUnit> units)
        {
            var def = MvpCatalog.GetAbility(ability.AbilityId);
            var result = new AbilityResolution
            {
                ApCost = ability.EffectiveApCost(def)
            };

            if (ability.SocketedOrb == OrbKind.Bloodprice)
                result.BloodpriceSelfDamage = 3;

            var casterCell = board.Find(caster.Id);
            var shape = EffectiveShape(def, ability.SocketedOrb);
            var range = EffectiveRange(def, ability.SocketedOrb);
            var power = def.Power + (caster.Weapon?.Definition.BonusPower ?? 0);

            var primaryTargets = CollectTargets(shape, range, caster, casterCell, targetCell, board, units);
            result.TargetIds.AddRange(primaryTargets.Select(t => t.Id));

            ApplyEffect(def, caster, primaryTargets, power, result);

            if (ability.SocketedOrb == OrbKind.Chain)
            {
                var chainTarget = FindChainTarget(caster, primaryTargets, board, units, range + 1);
                if (chainTarget != null)
                {
                    result.TargetIds.Add(chainTarget.Id);
                    ApplyEffect(def, caster, new[] { chainTarget }, Math.Max(1, power / 2), result);
                }
            }

            result.Events.Insert(0, new AbilityResolved(
                caster.Id,
                ability.AbilityId,
                result.TargetIds.ToArray(),
                ability.SocketedOrb));

            if (result.BloodpriceSelfDamage > 0)
                result.Events.AddRange(caster.ApplyDamage(result.BloodpriceSelfDamage));

            return result;
        }

        static AbilityShape EffectiveShape(AbilityDefinition def, OrbKind? orb)
        {
            if (orb == OrbKind.Widen)
            {
                if (def.Shape == AbilityShape.RangedSingle || def.Shape == AbilityShape.MeleeAdjacent)
                    return AbilityShape.CrossAoE;
                if (def.Shape == AbilityShape.Line)
                    return AbilityShape.CrossAoE;
            }
            return def.Shape;
        }

        static int EffectiveRange(AbilityDefinition def, OrbKind? orb)
        {
            if (orb == OrbKind.Widen)
                return Math.Max(def.Range, 1) + 1;
            return def.Range;
        }

        static List<ICombatUnit> CollectTargets(
            AbilityShape shape,
            int range,
            Hero caster,
            CellCoord casterCell,
            CellCoord? targetCell,
            Board board,
            IReadOnlyDictionary<string, ICombatUnit> units)
        {
            switch (shape)
            {
                case AbilityShape.Self:
                    return new List<ICombatUnit> { units[caster.Id] };

                case AbilityShape.PartyAll:
                    return units.Values.Where(u => u.Side == UnitSide.Hero && !u.IsDownedOrDefeated).ToList();

                case AbilityShape.AllySingle:
                {
                    if (!targetCell.HasValue || !board.TryGetOccupant(targetCell.Value, out var allyId))
                        throw new InvalidOperationException("Ally target required.");
                    var ally = units[allyId];
                    if (ally.Side != UnitSide.Hero)
                        throw new InvalidOperationException("Target must be an ally.");
                    if (casterCell.ManhattanTo(targetCell.Value) > range)
                        throw new InvalidOperationException("Ally out of range.");
                    return new List<ICombatUnit> { ally };
                }

                case AbilityShape.MeleeAdjacent:
                case AbilityShape.RangedSingle:
                {
                    if (!targetCell.HasValue || !board.TryGetOccupant(targetCell.Value, out var enemyId))
                        throw new InvalidOperationException("Enemy target required.");
                    var enemy = units[enemyId];
                    if (enemy.Side != UnitSide.Enemy || enemy.IsDownedOrDefeated)
                        throw new InvalidOperationException("Invalid enemy target.");
                    if (casterCell.ManhattanTo(targetCell.Value) > Math.Max(1, range))
                        throw new InvalidOperationException("Target out of range.");
                    return new List<ICombatUnit> { enemy };
                }

                case AbilityShape.Line:
                {
                    if (!targetCell.HasValue)
                        throw new InvalidOperationException("Line target cell required.");
                    var cells = board.LineToward(casterCell, targetCell.Value, range);
                    return OccupantsOnCells(cells, units, board, UnitSide.Enemy);
                }

                case AbilityShape.CrossAoE:
                {
                    var center = targetCell ?? casterCell;
                    if (casterCell.ManhattanTo(center) > Math.Max(1, range) && center != casterCell)
                        throw new InvalidOperationException("AoE center out of range.");
                    var cells = board.Cross(center, 1);
                    return OccupantsOnCells(cells, units, board, UnitSide.Enemy);
                }

                default:
                    throw new InvalidOperationException($"Unhandled shape {shape}");
            }
        }

        static List<ICombatUnit> OccupantsOnCells(
            IEnumerable<CellCoord> cells,
            IReadOnlyDictionary<string, ICombatUnit> units,
            Board board,
            UnitSide side)
        {
            var list = new List<ICombatUnit>();
            foreach (var cell in cells)
            {
                if (!board.TryGetOccupant(cell, out var id)) continue;
                if (!units.TryGetValue(id, out var unit)) continue;
                if (unit.Side != side || unit.IsDownedOrDefeated) continue;
                list.Add(unit);
            }
            return list;
        }

        static void ApplyEffect(
            AbilityDefinition def,
            Hero caster,
            IEnumerable<ICombatUnit> targets,
            int power,
            AbilityResolution result)
        {
            foreach (var target in targets)
            {
                switch (def.Effect)
                {
                    case AbilityEffectKind.Damage:
                        result.Events.AddRange(target.ApplyDamage(power));
                        break;
                    case AbilityEffectKind.Heal:
                        result.Events.AddRange(target.ApplyHealing(power));
                        break;
                    case AbilityEffectKind.Guard:
                        // Thin: self heal-as-armor proxy via small heal + status
                        result.Events.AddRange(target.ApplyHealing(power));
                        result.Events.Add(new StatusApplied(target.Id, "guard", 1));
                        break;
                    case AbilityEffectKind.PartyBuff:
                        result.Events.Add(new StatusApplied(target.Id, "bulwark", def.StatusDuration));
                        result.Events.AddRange(target.ApplyHealing(power));
                        break;
                    case AbilityEffectKind.Root:
                        if (target is EnemyCombatUnit enemyRoot)
                        {
                            enemyRoot.ApplyStatus("root", def.StatusDuration);
                            result.Events.Add(new StatusApplied(target.Id, "root", def.StatusDuration));
                        }
                        break;
                    case AbilityEffectKind.Mark:
                        if (target is EnemyCombatUnit enemyMark)
                        {
                            enemyMark.ApplyStatus("mark", def.StatusDuration);
                            result.Events.Add(new StatusApplied(target.Id, "mark", def.StatusDuration));
                        }
                        break;
                    case AbilityEffectKind.Shove:
                        result.Events.AddRange(target.ApplyDamage(Math.Max(1, power / 2)));
                        break;
                    default:
                        result.Events.AddRange(target.ApplyDamage(power));
                        break;
                }
            }
        }

        static ICombatUnit FindChainTarget(
            Hero caster,
            List<ICombatUnit> alreadyHit,
            Board board,
            IReadOnlyDictionary<string, ICombatUnit> units,
            int range)
        {
            var casterCell = board.Find(caster.Id);
            var hitIds = new HashSet<string>(alreadyHit.Select(t => t.Id));
            ICombatUnit best = null;
            var bestDist = int.MaxValue;
            foreach (var unit in units.Values)
            {
                if (unit.Side != UnitSide.Enemy || unit.IsDownedOrDefeated) continue;
                if (hitIds.Contains(unit.Id)) continue;
                if (!board.TryFind(unit.Id, out var cell)) continue;
                var dist = casterCell.ManhattanTo(cell);
                if (dist <= range && dist < bestDist)
                {
                    bestDist = dist;
                    best = unit;
                }
            }
            return best;
        }
    }
}
