using System.Collections.Generic;
using System.Linq;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Data;

namespace Tactics.Runtime.Domain.AI
{
    public class EnemyPlanner
    {
        private readonly GridBoard board;
        private readonly ActionSystem actions;
        private readonly Dictionary<int, UnitState> units;

        public EnemyPlanner(GridBoard board, ActionSystem actions, Dictionary<int, UnitState> units)
        {
            this.board = board;
            this.actions = actions;
            this.units = units;
        }

        public List<UnitState> Foes(UnitState c)
        {
            if (c.tauntSourceUid > 0 && this.units.TryGetValue(c.tauntSourceUid, out var t) && t.isAlive)
            {
                return new List<UnitState> { t };
            }

            var foes = this.units.Values.Where(o => o.isAlive && o.team != c.team).ToList();
            var visible = foes.Where(o => !o.HasStatus("stealth")).ToList();
            return visible.Count > 0 ? visible : foes;
        }

        public EnemyPlan MakePlan(int uid)
        {
            var c = this.units[uid];
            if (c.ai == "bruiser" || c.ai == "skirmisher" || c.ai == "caster")
            {
                return this.MakeScoredPlan(c);
            }

            return this.MakeLegacyPlan(c);
        }

        public HexCoord? ChooseApproachCell(int uid)
        {
            var c = this.units[uid];
            var targets = this.PreferredApproachTargets(c);
            if (targets.Count == 0)
            {
                return null;
            }

            var reach = this.board.Reachable(uid);
            int bestD = targets.Min(t => Hex.Distance(c.cell, t.cell));
            HexCoord? best = null;
            HexCoord? casterFallback = null;
            int casterFallbackDistance = bestD;
            foreach (var k in reach.Keys)
            {
                foreach (var t in targets)
                {
                    int d = Hex.Distance(k, t.cell);
                    if (c.ai == "caster")
                    {
                        if (d >= 3 && d <= 5 && (best == null || d < bestD))
                        {
                            best = k;
                            bestD = d;
                        }
                        else if (d < casterFallbackDistance)
                        {
                            casterFallback = k;
                            casterFallbackDistance = d;
                        }

                        continue;
                    }

                    if (d < bestD)
                    {
                        best = k;
                        bestD = d;
                    }
                }
            }

            return best ?? casterFallback;
        }

        private EnemyPlan MakeLegacyPlan(UnitState c)
        {
            int uid = c.uid;
            for (int i = 0; i < this.actions.Count(uid); i++)
            {
                if (this.actions.Check(uid, i) != "")
                {
                    continue;
                }

                var sp = this.actions.Spec(uid, i);
                if (sp.id == "defend")
                {
                    continue;
                }

                int cost = this.actions.Cost(uid, i);
                List<UnitState> targets;
                if (sp.target == TargetKind.Ally)
                {
                    targets = this.units.Values.Where(o => o.isAlive && o.team == c.team && o.hp < o.maxHp * 0.7f)
                        .OrderBy(o => (float)o.hp / o.maxHp).ToList();
                }
                else if (c.ai == "ranged")
                {
                    targets = this.Foes(c).OrderBy(o => o.hp).ToList();
                }
                else
                {
                    targets = this.Foes(c).OrderBy(o => Hex.Distance(o.cell, c.cell)).ToList();
                }

                int steps = this.MoveBudget(c, cost);
                var reach = this.board.Reachable(uid, steps);
                var enemiesOf = this.Foes(c);
                foreach (var t in targets)
                {
                    HexCoord? best = null;
                    int bestScore = 0;
                    foreach (var kv in reach)
                    {
                        if (this.board.ReasonFrom(c, sp, kv.Key, t.cell) != "")
                        {
                            continue;
                        }

                        int score = kv.Value;
                        if (c.ai == "ranged")
                        {
                            int near = enemiesOf.Count == 0 ? 99 : enemiesOf.Min(h => Hex.Distance(kv.Key, h.cell));
                            score = kv.Value - CombatMath.Min(near, 4) * 2;
                        }

                        if (best == null || score < bestScore)
                        {
                            best = kv.Key;
                            bestScore = score;
                        }
                    }

                    if (best != null)
                    {
                        return new EnemyPlan { abilityIndex = i, move = best.Value, target = t.cell };
                    }
                }
            }

            return null;
        }

        private EnemyPlan MakeScoredPlan(UnitState c)
        {
            EnemyPlan bestPlan = null;
            int bestScore = int.MinValue;
            for (int i = 0; i < this.actions.Count(c.uid); i++)
            {
                if (this.actions.Check(c.uid, i) != "")
                {
                    continue;
                }

                var ability = this.actions.Spec(c.uid, i);
                if (ability.id == "defend")
                {
                    continue;
                }

                int cost = this.actions.Cost(c.uid, i);
                int steps = this.MoveBudget(c, cost);
                var reach = this.board.Reachable(c.uid, steps);
                foreach (var origin in reach.Keys)
                {
                    foreach (var targetCell in this.CandidateTargets(c, ability, origin))
                    {
                        if (this.board.ReasonFrom(c, ability, origin, targetCell) != "")
                        {
                            continue;
                        }

                        int score = this.ScorePlan(c, ability, origin, targetCell, reach[origin]);
                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestPlan = new EnemyPlan { abilityIndex = i, move = origin, target = targetCell };
                        }
                    }
                }
            }

            return bestScore > 0 ? bestPlan : null;
        }

        private IEnumerable<HexCoord> CandidateTargets(UnitState actor, AbilityDef ability, HexCoord origin)
        {
            if (ability.target == TargetKind.Self)
            {
                yield return origin;
                yield break;
            }

            if (ability.target == TargetKind.Area || ability.target == TargetKind.Tile)
            {
                foreach (var cell in Hex.MapCells(this.board.radius))
                {
                    if (Hex.Distance(origin, cell) <= ability.range)
                    {
                        yield return cell;
                    }
                }

                yield break;
            }

            if (ability.target == TargetKind.Enemy)
            {
                foreach (var foe in this.Foes(actor))
                {
                    yield return foe.cell;
                }

                yield break;
            }

            foreach (var unit in this.units.Values)
            {
                if (unit.isAlive)
                {
                    yield return unit.cell;
                }
            }
        }

        private int ScorePlan(UnitState actor, AbilityDef ability, HexCoord origin, HexCoord targetCell, int moveSteps)
        {
            var hits = this.PredictHits(actor, ability, origin, targetCell);
            if (hits.Count == 0)
            {
                return 0;
            }

            int score = 10 - moveSteps;
            if (actor.ai == "bruiser")
            {
                score += this.ScoreBruiser(actor, hits, origin);
            }
            else if (actor.ai == "skirmisher")
            {
                score += this.ScoreSkirmisher(actor, hits);
            }
            else
            {
                score += this.ScoreCaster(actor, ability, hits, origin);
            }

            return score;
        }

        private int ScoreBruiser(UnitState actor, List<UnitState> hits, HexCoord origin)
        {
            int score = 0;
            foreach (var hit in hits)
            {
                if (hit.team == actor.team)
                {
                    continue;
                }

                score += 40;
                score += CombatMath.Max(0, 8 - Hex.Distance(origin, hit.cell));
                if (hit.HasStatus("root"))
                {
                    score += 6;
                }
            }

            return score;
        }

        private int ScoreSkirmisher(UnitState actor, List<UnitState> hits)
        {
            int score = 0;
            foreach (var hit in hits)
            {
                if (hit.team == actor.team)
                {
                    continue;
                }

                score += 30;
                score += (hit.maxHp - hit.hp) * 3;
                score += CombatMath.Max(0, 12 - hit.hp);
                score += CombatMath.Max(0, 3 - hit.ArmorValue()) * 4;
                if (hit.HasStatus("root") || hit.HasStatus("taunt"))
                {
                    score += 8;
                }
            }

            return score;
        }

        private int ScoreCaster(UnitState actor, AbilityDef ability, List<UnitState> hits, HexCoord origin)
        {
            int hostileHits = hits.Count(h => h.team != actor.team);
            int score = hostileHits * 28;
            if (ability.aoe > 0)
            {
                score += hostileHits >= 2 ? 36 : -24;
            }

            int nearest = this.Foes(actor).Count == 0 ? 6 : this.Foes(actor).Min(f => Hex.Distance(origin, f.cell));
            score += CombatMath.Min(nearest, 5) * 3;
            foreach (var hit in hits)
            {
                if (hit.team != actor.team)
                {
                    score += CombatMath.Max(0, 10 - hit.hp);
                }
            }

            return score;
        }

        private List<UnitState> PredictHits(UnitState actor, AbilityDef ability, HexCoord origin, HexCoord targetCell)
        {
            var hits = new List<UnitState>();
            HexCoord previous = actor.cell;
            actor.cell = origin;
            var visibleFoes = this.Foes(actor);
            bool hasVisibleFoe = visibleFoes.Count > 0 && visibleFoes.Exists(f => !f.HasStatus("stealth"));
            foreach (int uid in this.board.Affected(actor, ability, targetCell))
            {
                if (this.units.TryGetValue(uid, out var unit) && unit.isAlive)
                {
                    if (hasVisibleFoe && unit.team != actor.team && unit.HasStatus("stealth"))
                    {
                        continue;
                    }

                    hits.Add(unit);
                }
            }

            actor.cell = previous;
            return hits;
        }

        private List<UnitState> PreferredApproachTargets(UnitState c)
        {
            var foes = this.Foes(c);
            if (c.ai == "skirmisher")
            {
                return foes.OrderBy(o => o.hp).ThenBy(o => o.ArmorValue()).ToList();
            }

            if (c.ai == "caster")
            {
                return foes.OrderBy(o => o.hp).ToList();
            }

            return foes.OrderBy(o => Hex.Distance(o.cell, c.cell)).ToList();
        }

        private int MoveBudget(UnitState c, int abilityCost)
        {
            if (c.isRootedNow)
            {
                return 0;
            }

            return CombatMath.Max(0, CombatMath.Min((c.ap - abilityCost) / this.board.moveCost, c.moveRange - c.movedThisTurn));
        }
    }
}
