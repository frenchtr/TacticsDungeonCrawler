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

            return this.units.Values.Where(o => o.isAlive && o.team != c.team).ToList();
        }

        public EnemyPlan MakePlan(int uid)
        {
            var c = this.units[uid];
            for (int i = 0; i < this.actions.Count(uid); i++)
            {
                if (this.actions.Check(uid, i) != "")
                {
                    continue;
                }

                var sp = this.actions.Spec(uid, i);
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

                int steps = c.isRootedNow
                    ? 0
                    : CombatMath.Max(0, CombatMath.Min((c.ap - cost) / this.board.moveCost, c.moveRange - c.movedThisTurn));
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

        public HexCoord? ChooseApproachCell(int uid)
        {
            var c = this.units[uid];
            var targets = this.Foes(c);
            if (targets.Count == 0)
            {
                return null;
            }

            var reach = this.board.Reachable(uid);
            int bestD = targets.Min(t => Hex.Distance(c.cell, t.cell));
            HexCoord? best = null;
            foreach (var k in reach.Keys)
            {
                foreach (var t in targets)
                {
                    int d = Hex.Distance(k, t.cell);
                    if (d < bestD)
                    {
                        best = k;
                        bestD = d;
                    }
                }
            }

            return best;
        }
    }
}
