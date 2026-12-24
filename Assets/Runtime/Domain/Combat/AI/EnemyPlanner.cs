using System.Collections.Generic;
using System.Linq;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;
using Grid = Tactics.Runtime.Domain.Grid.Grid;

namespace Tactics.Runtime.Domain.Combat.AI
{
    internal class EnemyPlanner
    {
        private readonly Tactics.Runtime.Domain.Grid.Grid grid;
        private readonly ActionSystem actions;
        private readonly Dictionary<int, Character> characters;

        public EnemyPlanner(Tactics.Runtime.Domain.Grid.Grid grid, ActionSystem actions, Dictionary<int, Character> characters)
        {
            this.grid = grid;
            this.actions = actions;
            this.characters = characters;
        }

        public List<Character> Foes(Character c)
        {
            if (c.TauntSourceUid > 0 && this.characters.TryGetValue(c.TauntSourceUid, out var t) && t.IsAlive)
            {
                return new List<Character> { t };
            }

            var foes = this.characters.Values.Where(o => o.IsAlive && o.Side != c.Side).ToList();
            var visible = foes.Where(o => !o.HasHide()).ToList();
            return visible.Count > 0 ? visible : foes;
        }

        public EnemyPlan MakePlan(int uid)
        {
            var c = this.characters[uid];
            if (c.Ai == "bruiser" || c.Ai == "skirmisher" || c.Ai == "caster")
            {
                return this.MakeScoredPlan(c);
            }

            return this.MakeLegacyPlan(c);
        }

        public CellCoord? ChooseApproachCell(int uid)
        {
            var c = this.characters[uid];
            var targets = this.PreferredApproachTargets(c);
            if (targets.Count == 0)
            {
                return null;
            }

            var reach = this.grid.Reachable(uid);
            int bestD = targets.Min(t => Square.Distance(c.Cell, t.Cell));
            CellCoord? best = null;
            CellCoord? casterFallback = null;
            int casterFallbackDistance = bestD;
            foreach (var k in reach.Keys)
            {
                foreach (var t in targets)
                {
                    int d = Square.Distance(k, t.Cell);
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

        private EnemyPlan MakeLegacyPlan(Character c)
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
                List<Character> targets;
                if (sp.Target == TargetKind.Ally)
                {
                    targets = this.characters.Values.Where(o => o.IsAlive && o.Side == c.Side && o.Health < o.MaxHealth * 0.7f)
                        .OrderBy(o => (float)o.Health / o.MaxHealth).ToList();
                }
                else if (c.Ai == "ranged")
                {
                    targets = this.Foes(c).OrderBy(o => o.Health).ToList();
                }
                else
                {
                    targets = this.Foes(c).OrderBy(o => Square.Distance(o.Cell, c.Cell)).ToList();
                }

                int steps = this.MoveBudget(c, cost);
                var reach = this.grid.Reachable(uid, steps);
                var enemiesOf = this.Foes(c);
                foreach (var t in targets)
                {
                    CellCoord? best = null;
                    int bestScore = 0;
                    foreach (var kv in reach)
                    {
                        if (this.grid.ReasonFrom(c, sp, kv.Key, t.Cell) != "")
                        {
                            continue;
                        }

                        int score = kv.Value;
                        if (c.Ai == "ranged")
                        {
                            int near = enemiesOf.Count == 0 ? 99 : enemiesOf.Min(h => Square.Distance(kv.Key, h.Cell));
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

            return this.DefendFallback(c);
        }

        private EnemyPlan MakeScoredPlan(Character c)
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
                var reach = this.grid.Reachable(c.Uid, steps);
                foreach (var origin in reach.Keys)
                {
                    foreach (var targetCell in this.CandidateTargets(c, ability, origin))
                    {
                        if (this.grid.ReasonFrom(c, ability, origin, targetCell) != "")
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

            if (bestScore > 0)
            {
                return bestPlan;
            }

            return this.DefendFallback(c);
        }

        private EnemyPlan DefendFallback(Character c)
        {
            if (!this.IsManaShort(c))
            {
                return null;
            }

            if (!c.IsRootedNow && this.MoveBudget(c, 0) > 0)
            {
                return null;
            }

            for (int i = 0; i < this.actions.Count(c.Uid); i++)
            {
                Ability ability = this.actions.Spec(c.Uid, i);
                if (ability == null || !InnateAbilities.IsInnate(ability) || ability.TemplateId != InnateAbilities.DefendId)
                {
                    continue;
                }

                if (this.actions.Check(c.Uid, i) != "")
                {
                    continue;
                }

                return new EnemyPlan { abilityIndex = i, move = c.Cell, target = c.Cell };
            }

            return null;
        }

        private IEnumerable<CellCoord> CandidateTargets(Character character, Ability ability, CellCoord origin)
        {
            if (ability.Target == TargetKind.Self)
            {
                yield return origin;
                yield break;
            }

            if (ability.Target == TargetKind.Area || ability.Target == TargetKind.Cell)
            {
                foreach (var cell in Square.MapCells(this.grid.width, this.grid.height))
                {
                    if (Square.Distance(origin, cell) <= ability.Range)
                    {
                        yield return cell;
                    }
                }

                yield break;
            }

            if (ability.Target == TargetKind.Enemy)
            {
                foreach (var foe in this.Foes(character))
                {
                    yield return foe.Cell;
                }

                yield break;
            }

            foreach (var other in this.characters.Values)
            {
                if (other.IsAlive)
                {
                    yield return other.Cell;
                }
            }
        }

        private int ScorePlan(Character character, Ability ability, CellCoord origin, CellCoord targetCell, int moveSteps)
        {
            var hits = this.PredictHits(character, ability, origin, targetCell);
            if (hits.Count == 0)
            {
                return 0;
            }

            int score = 10 - moveSteps;
            if (character.Ai == "bruiser")
            {
                score += this.ScoreBruiser(character, hits, origin);
            }
            else if (character.Ai == "skirmisher")
            {
                score += this.ScoreSkirmisher(character, hits);
            }
            else
            {
                score += this.ScoreCaster(character, ability, hits, origin);
            }

            return score;
        }

        private int ScoreBruiser(Character character, List<Character> hits, CellCoord origin)
        {
            int score = 0;
            foreach (var hit in hits)
            {
                if (hit.Side == character.Side)
                {
                    continue;
                }

                score += 40;
                score += CombatMath.Max(0, 8 - Square.Distance(origin, hit.Cell));
                if (hit.HasMovementPrevention())
                {
                    score += 6;
                }
            }

            return score;
        }

        private int ScoreSkirmisher(Character character, List<Character> hits)
        {
            int score = 0;
            foreach (var hit in hits)
            {
                if (hit.Side == character.Side)
                {
                    continue;
                }

                score += 30;
                score += (hit.MaxHealth - hit.Health) * 3;
                score += CombatMath.Max(0, 12 - hit.Health);
                score += CombatMath.Max(0, 3 - hit.ArmorValue()) * 4;
                if (hit.HasMovementPrevention() || hit.HasForcedTarget())
                {
                    score += 8;
                }
            }

            return score;
        }

        private int ScoreCaster(Character character, Ability ability, List<Character> hits, CellCoord origin)
        {
            int hostileHits = hits.Count(h => h.Side != character.Side);
            int score = hostileHits * 28;
            if (ability.AreaRadius > 0)
            {
                score += hostileHits >= 2 ? 36 : -24;
            }

            int nearest = this.Foes(character).Count == 0 ? 6 : this.Foes(character).Min(f => Square.Distance(origin, f.Cell));
            score += CombatMath.Min(nearest, 5) * 3;
            foreach (var hit in hits)
            {
                if (hit.Side != character.Side)
                {
                    score += CombatMath.Max(0, 10 - hit.Health);
                }
            }

            return score;
        }

        private List<Character> PredictHits(Character character, Ability ability, CellCoord origin, CellCoord targetCell)
        {
            var hits = new List<Character>();
            var visibleFoes = this.Foes(character);
            bool hasVisibleFoe = visibleFoes.Count > 0 && visibleFoes.Exists(f => !f.HasHide());
            foreach (int uid in this.grid.AffectedFrom(character, ability, origin, targetCell))
            {
                if (this.characters.TryGetValue(uid, out var hit) && hit.IsAlive)
                {
                    if (hasVisibleFoe && hit.Side != character.Side && hit.HasHide())
                    {
                        continue;
                    }

                    hits.Add(hit);
                }
            }

            return hits;
        }

        private List<Character> PreferredApproachTargets(Character c)
        {
            var foes = this.Foes(c);
            if (c.Ai == "skirmisher")
            {
                return foes.OrderBy(o => o.Health).ThenBy(o => o.ArmorValue()).ToList();
            }

            if (c.Ai == "caster")
            {
                return foes.OrderBy(o => o.Health).ToList();
            }

            return foes.OrderBy(o => Square.Distance(o.Cell, c.Cell)).ToList();
        }

        private int MoveBudget(Character c, int abilityCost)
        {
            if (c.IsRootedNow)
            {
                return 0;
            }

            return CombatMath.Max(0, CombatMath.Min((c.Ap - abilityCost) / this.grid.moveCost, c.MoveRange - c.MovedThisTurn));
        }

        private bool IsManaShort(Character c)
        {
            for (int i = 0; i < this.actions.Count(c.Uid); i++)
            {
                Ability ability = this.actions.Spec(c.Uid, i);
                if (ability != null && ability.ManaCost > 0 && c.Mana < ability.ManaCost)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
