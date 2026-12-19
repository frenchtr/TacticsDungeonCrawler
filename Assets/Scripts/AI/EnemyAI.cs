using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Tactics.Combat;
using Tactics.Data;
using Tactics.Session;
using UnityEngine;

namespace Tactics.AI
{
    public class EnemyAI
    {
        class Plan
        {
            public int i;
            public Vector2Int move, target;
        }

        readonly CombatSession session;
        readonly GridBoard board;
        readonly ActionSystem actions;
        readonly Dictionary<int, UnitState> units;

        public EnemyAI(CombatSession session, GridBoard board, ActionSystem actions, Dictionary<int, UnitState> units)
        {
            this.session = session;
            this.board = board;
            this.actions = actions;
            this.units = units;
        }

        List<UnitState> Foes(UnitState c)
        {
            if (c.tauntSourceUid > 0 && units.TryGetValue(c.tauntSourceUid, out var t) && t.alive)
                return new List<UnitState> { t };
            return units.Values.Where(o => o.alive && o.team != c.team).ToList();
        }

        Plan MakePlan(int uid)
        {
            var c = units[uid];
            for (int i = 0; i < actions.Count(uid); i++)
            {
                if (actions.Check(uid, i) != "") continue;
                var sp = actions.Spec(uid, i);
                int cost = actions.Cost(uid, i);
                List<UnitState> targets;
                if (sp.target == TargetKind.Ally)
                    targets = units.Values.Where(o => o.alive && o.team == c.team && o.hp < o.maxHp * 0.7f)
                        .OrderBy(o => (float)o.hp / o.maxHp).ToList();
                else if (c.ai == "ranged") targets = Foes(c).OrderBy(o => o.hp).ToList();
                else targets = Foes(c).OrderBy(o => GridBoard.Cheb(o.cell, c.cell)).ToList();

                int steps = c.rootedNow
                    ? 0
                    : Mathf.Max(0, Mathf.Min((c.ap - cost) / board.moveCost, c.moveRange - c.movedThisTurn));
                var reach = board.Reachable(uid, steps);
                var enemiesOf = Foes(c);
                foreach (var t in targets)
                {
                    Vector2Int? best = null;
                    int bestScore = 0;
                    foreach (var kv in reach)
                    {
                        if (board.ReasonFrom(c, sp, kv.Key, t.cell) != "") continue;
                        int score = kv.Value;
                        if (c.ai == "ranged")
                        {
                            int near = enemiesOf.Count == 0 ? 99 : enemiesOf.Min(h => GridBoard.Cheb(kv.Key, h.cell));
                            score = kv.Value - Mathf.Min(near, 4) * 2;
                        }
                        if (best == null || score < bestScore)
                        {
                            best = kv.Key;
                            bestScore = score;
                        }
                    }
                    if (best != null) return new Plan { i = i, move = best.Value, target = t.cell };
                }
            }
            return null;
        }

        bool Approach(int uid)
        {
            var c = units[uid];
            var targets = Foes(c);
            if (targets.Count == 0) return false;
            var reach = board.Reachable(uid);
            int bestD = targets.Min(t => GridBoard.Cheb(c.cell, t.cell));
            Vector2Int? best = null;
            foreach (var k in reach.Keys)
                foreach (var t in targets)
                {
                    int d = GridBoard.Cheb(k, t.cell);
                    if (d < bestD)
                    {
                        best = k;
                        bestD = d;
                    }
                }
            return best != null && session.TryMove(uid, best.Value).ok;
        }

        IEnumerator WaitActions()
        {
            while (session.IsBusy) yield return null;
        }

        public IEnumerator TakeTurn(int uid)
        {
            var c = units[uid];
            if (actions.HasTelegraph(uid))
            {
                session.ResolveTelegraph(uid);
                yield return new WaitForSeconds(0.6f);
                if (session.CheckEnd()) yield break;
            }
            if (c.stunnedNow)
            {
                session.Log($"{c.displayName} is stunned and loses its turn.");
                yield return new WaitForSeconds(0.4f);
                yield break;
            }
            bool moved = false, acted = false;
            for (int n = 0; n < 4; n++)
            {
                if (!c.alive || c.ap <= 0 || session.Over) break;
                var p = MakePlan(uid);
                if (p == null) break;
                if (p.move != c.cell)
                {
                    session.TryMove(uid, p.move);
                    yield return WaitActions();
                    moved = true;
                }
                if (!session.TryAbility(uid, p.i, p.target).ok) break;
                acted = true;
                yield return WaitActions();
                yield return new WaitForSeconds(session.EnemyStepDelay);
                if (session.CheckEnd()) break;
            }
            if (!acted && !moved && c.alive && !session.Over)
            {
                if (Approach(uid)) yield return WaitActions();
                else session.Log($"{c.displayName} holds position.");
            }
        }
    }
}
