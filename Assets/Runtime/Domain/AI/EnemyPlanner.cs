using System.Collections.Generic;
using System.Linq;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.AI
{
    public class EnemyPlanner
    {
        private readonly GridBoard board;
        private readonly ActionSystem actions;
        private readonly Dictionary<int, Actor> units;

        public EnemyPlanner(GridBoard board, ActionSystem actions, Dictionary<int, Actor> units)
        {
            this.board = board;
            this.actions = actions;
            this.units = units;
        }

        public List<Actor> Foes(Actor c)
        {
            if (c.TauntSourceUid > 0 && this.units.TryGetValue(c.TauntSourceUid, out var t) && t.IsAlive)
            {
                return new List<Actor> { t };
            }

            var foes = this.units.Values.Where(o => o.IsAlive && o.Team != c.Team).ToList();
            var visible = foes.Where(o => !o.HasStealth()).ToList();
            return visible.Count > 0 ? visible : foes;
        }

        public EnemyPlan MakePlan(int uid)
        {
            var c = this.units[uid];
            if (c.Ai == "bruiser" || c.Ai == "skirmisher" || c.Ai == "caster")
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
            int bestD = targets.Min(t => Hex.Distance(c.Cell, t.Cell));
            HexCoord? best = null;
            HexCoord? casterFallback = null;
            int casterFallbackDistance = bestD;
            foreach (var k in reach.Keys)
            {
                foreach (var t in targets)
                {
                    int d = Hex.Distance(k, t.Cell);
                    if (c.Ai == "caster")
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

        private EnemyPlan MakeLegacyPlan(Actor c)
        {
            int uid = c.Uid;
            for (int i = 0; i < this.actions.Count(uid); i++)
            {
                if (this.actions.Check(uid, i) != "")
                {
                    continue;
                }

                var sp = this.actions.Spec(uid, i);
                if (InnateAbilities.IsInnate(sp) && sp.TemplateId == InnateAbilities.DefendId)
                {
                    continue;
                }

                int cost = this.actions.Cost(uid, i);
                List<Actor> targets;
                if (sp.Target == TargetKind.Ally)
                {
                    targets = this.units.Values.Where(o => o.IsAlive && o.Team == c.Team && o.Hp < o.MaxHp * 0.7f)
                        .OrderBy(o => (float)o.Hp / o.MaxHp).ToList();
                }
                else if (c.Ai == "ranged")
                {
                    targets = this.Foes(c).OrderBy(o => o.Hp).ToList();
                }
                else
                {
                    targets = this.Foes(c).OrderBy(o => Hex.Distance(o.Cell, c.Cell)).ToList();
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
                        if (this.board.ReasonFrom(c, sp, kv.Key, t.Cell) != "")
                        {
                            continue;
                        }

                        int score = kv.Value;
                        if (c.Ai == "ranged")
                        {
                            int near = enemiesOf.Count == 0 ? 99 : enemiesOf.Min(h => Hex.Distance(kv.Key, h.Cell));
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
                        return new EnemyPlan { abilityIndex = i, move = best.Value, target = t.Cell };
                    }
                }
            }

            return null;
        }

        private EnemyPlan MakeScoredPlan(Actor c)
        {
            EnemyPlan bestPlan = null;
            int bestScore = int.MinValue;
            for (int i = 0; i < this.actions.Count(c.Uid); i++)
            {
                if (this.actions.Check(c.Uid, i) != "")
                {
                    continue;
                }

                var ability = this.actions.Spec(c.Uid, i);
                if (InnateAbilities.IsInnate(ability) && ability.TemplateId == InnateAbilities.DefendId)
                {
                    continue;
                }

                int cost = this.actions.Cost(c.Uid, i);
                int steps = this.MoveBudget(c, cost);
                var reach = this.board.Reachable(c.Uid, steps);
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

        private IEnumerable<HexCoord> CandidateTargets(Actor actor, Ability ability, HexCoord origin)
        {
            if (ability.Target == TargetKind.Self)
            {
                yield return origin;
                yield break;
            }

            if (ability.Target == TargetKind.Area || ability.Target == TargetKind.Tile)
            {
                foreach (var cell in Hex.MapCells(this.board.radius))
                {
                    if (Hex.Distance(origin, cell) <= ability.Range)
                    {
                        yield return cell;
                    }
                }

                yield break;
            }

            if (ability.Target == TargetKind.Enemy)
            {
                foreach (var foe in this.Foes(actor))
                {
                    yield return foe.Cell;
                }

                yield break;
            }

            foreach (var unit in this.units.Values)
            {
                if (unit.IsAlive)
                {
                    yield return unit.Cell;
                }
            }
        }

        private int ScorePlan(Actor actor, Ability ability, HexCoord origin, HexCoord targetCell, int moveSteps)
        {
            var hits = this.PredictHits(actor, ability, origin, targetCell);
            if (hits.Count == 0)
            {
                return 0;
            }

            int score = 10 - moveSteps;
            if (actor.Ai == "bruiser")
            {
                score += this.ScoreBruiser(actor, hits, origin);
            }
            else if (actor.Ai == "skirmisher")
            {
                score += this.ScoreSkirmisher(actor, hits);
            }
            else
            {
                score += this.ScoreCaster(actor, ability, hits, origin);
            }

            return score;
        }

        private int ScoreBruiser(Actor actor, List<Actor> hits, HexCoord origin)
        {
            int score = 0;
            foreach (var hit in hits)
            {
                if (hit.Team == actor.Team)
                {
                    continue;
                }

                score += 40;
                score += CombatMath.Max(0, 8 - Hex.Distance(origin, hit.Cell));
                if (hit.HasMovementPrevention())
                {
                    score += 6;
                }
            }

            return score;
        }

        private int ScoreSkirmisher(Actor actor, List<Actor> hits)
        {
            int score = 0;
            foreach (var hit in hits)
            {
                if (hit.Team == actor.Team)
                {
                    continue;
                }

                score += 30;
                score += (hit.MaxHp - hit.Hp) * 3;
                score += CombatMath.Max(0, 12 - hit.Hp);
                score += CombatMath.Max(0, 3 - hit.ArmorValue()) * 4;
                if (hit.HasMovementPrevention() || hit.HasForcedTarget())
                {
                    score += 8;
                }
            }

            return score;
        }

        private int ScoreCaster(Actor actor, Ability ability, List<Actor> hits, HexCoord origin)
        {
            int hostileHits = hits.Count(h => h.Team != actor.Team);
            int score = hostileHits * 28;
            if (ability.AreaRadius > 0)
            {
                score += hostileHits >= 2 ? 36 : -24;
            }

            int nearest = this.Foes(actor).Count == 0 ? 6 : this.Foes(actor).Min(f => Hex.Distance(origin, f.Cell));
            score += CombatMath.Min(nearest, 5) * 3;
            foreach (var hit in hits)
            {
                if (hit.Team != actor.Team)
                {
                    score += CombatMath.Max(0, 10 - hit.Hp);
                }
            }

            return score;
        }

        private List<Actor> PredictHits(Actor actor, Ability ability, HexCoord origin, HexCoord targetCell)
        {
            var hits = new List<Actor>();
            var visibleFoes = this.Foes(actor);
            bool hasVisibleFoe = visibleFoes.Count > 0 && visibleFoes.Exists(f => !f.HasStealth());
            foreach (int uid in this.board.AffectedFrom(actor, ability, origin, targetCell))
            {
                if (this.units.TryGetValue(uid, out var unit) && unit.IsAlive)
                {
                    if (hasVisibleFoe && unit.Team != actor.Team && unit.HasStealth())
                    {
                        continue;
                    }

                    hits.Add(unit);
                }
            }

            return hits;
        }

        private List<Actor> PreferredApproachTargets(Actor c)
        {
            var foes = this.Foes(c);
            if (c.Ai == "skirmisher")
            {
                return foes.OrderBy(o => o.Hp).ThenBy(o => o.ArmorValue()).ToList();
            }

            if (c.Ai == "caster")
            {
                return foes.OrderBy(o => o.Hp).ToList();
            }

            return foes.OrderBy(o => Hex.Distance(o.Cell, c.Cell)).ToList();
        }

        private int MoveBudget(Actor c, int abilityCost)
        {
            if (c.IsRootedNow)
            {
                return 0;
            }

            return CombatMath.Max(0, CombatMath.Min((c.Ap - abilityCost) / this.board.moveCost, c.MoveRange - c.MovedThisTurn));
        }
    }
}
