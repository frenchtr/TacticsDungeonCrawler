using System.Collections.Generic;
using System.Linq;
using Tactics.Data;
using UnityEngine;

namespace Tactics.Combat
{
    public class GridBoard
    {
        public readonly int W, H, moveCost;
        readonly HashSet<Vector2Int> rocks = new HashSet<Vector2Int>();
        readonly Dictionary<Vector2Int, int> occ = new Dictionary<Vector2Int, int>();
        readonly Dictionary<int, UnitState> units;
        readonly CombatRules rules;
        static readonly Vector2Int[] Dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        public GridBoard(int w, int h, CombatRules rules, Dictionary<int, UnitState> units)
        {
            W = w;
            H = h;
            this.rules = rules;
            moveCost = Mathf.Max(1, rules.moveApPerTile);
            this.units = units;
        }

        public static int Cheb(Vector2Int a, Vector2Int b) =>
            Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));

        public void AddRock(Vector2Int c) => rocks.Add(c);

        public void Register(UnitState c) => occ[c.cell] = c.uid;

        public void Remove(int uid)
        {
            if (units.TryGetValue(uid, out var c) && occ.TryGetValue(c.cell, out var o) && o == uid)
                occ.Remove(c.cell);
        }

        public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < W && c.y < H;
        public bool IsRock(Vector2Int c) => rocks.Contains(c);
        public int Occupant(Vector2Int c) => occ.TryGetValue(c, out var u) ? u : 0;
        public bool IsFree(Vector2Int c) => InBounds(c) && !rocks.Contains(c) && !occ.ContainsKey(c);

        public int MaxSteps(int uid)
        {
            if (!units.TryGetValue(uid, out var c) || !c.alive || c.rootedNow) return 0;
            return Mathf.Max(0, Mathf.Min(c.ap / moveCost, c.moveRange - c.movedThisTurn));
        }

        Dictionary<Vector2Int, int> Bfs(Vector2Int s, int steps, out Dictionary<Vector2Int, Vector2Int> prev)
        {
            var dist = new Dictionary<Vector2Int, int> { [s] = 0 };
            prev = new Dictionary<Vector2Int, Vector2Int>();
            var q = new Queue<Vector2Int>();
            q.Enqueue(s);
            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                int d = dist[cur];
                if (d >= steps) continue;
                foreach (var dir in Dirs)
                {
                    var n = cur + dir;
                    if (!dist.ContainsKey(n) && IsFree(n))
                    {
                        dist[n] = d + 1;
                        prev[n] = cur;
                        q.Enqueue(n);
                    }
                }
            }
            return dist;
        }

        public Dictionary<Vector2Int, int> Reachable(int uid, int steps = -1)
        {
            if (!units.TryGetValue(uid, out var c)) return new Dictionary<Vector2Int, int>();
            if (steps < 0) steps = MaxSteps(uid);
            return Bfs(c.cell, steps, out _);
        }

        public int PathLength(int uid, Vector2Int t)
        {
            if (!units.TryGetValue(uid, out var c) || !IsFree(t)) return -1;
            var d = Bfs(c.cell, MaxSteps(uid), out _);
            return d.TryGetValue(t, out var v) ? v : -1;
        }

        public List<Vector2Int> PathCells(int uid, Vector2Int t)
        {
            var path = new List<Vector2Int>();
            if (!units.TryGetValue(uid, out _)) return path;
            var d = Bfs(units[uid].cell, MaxSteps(uid), out var prev);
            if (!d.ContainsKey(t)) return path;
            var k = t;
            while (prev.TryGetValue(k, out var p))
            {
                path.Insert(0, k);
                k = p;
            }
            return path;
        }

        public List<Vector2Int> Relocate(int uid, Vector2Int t)
        {
            var path = PathCells(uid, t);
            if (path.Count == 0) return path;
            var c = units[uid];
            occ.Remove(c.cell);
            c.cell = t;
            occ[t] = uid;
            return path;
        }

        public bool Teleport(int uid, Vector2Int t)
        {
            if (!units.TryGetValue(uid, out var c) || !IsFree(t)) return false;
            occ.Remove(c.cell);
            c.cell = t;
            occ[t] = uid;
            return true;
        }

        public bool LineOfSight(Vector2Int a, Vector2Int b)
        {
            int dx = b.x - a.x, dz = b.y - a.y;
            int n = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) * 3;
            if (n == 0) return true;
            for (int s = 1; s < n; s++)
            {
                float t = (float)s / n;
                var p = new Vector2Int(Mathf.FloorToInt(a.x + dx * t + 0.5f), Mathf.FloorToInt(a.y + dz * t + 0.5f));
                if (p != a && p != b && IsRock(p)) return false;
            }
            return true;
        }

        public string ReasonFrom(UnitState c, AbilityDef sp, Vector2Int from, Vector2Int t)
        {
            if (c == null || sp == null) return "No such action";
            if (sp.target == TargetKind.Self) return "";
            if (!InBounds(t)) return "Off the board";
            if (Cheb(from, t) > sp.range) return "Out of range";
            int o = Occupant(t);
            units.TryGetValue(o, out var tc);
            if (sp.target == TargetKind.Enemy && (tc == null || !tc.alive || tc.team == c.team)) return "Pick an enemy";
            if (sp.target == TargetKind.Ally && (tc == null || !tc.alive || tc.team != c.team)) return "Pick an ally";
            if (sp.target == TargetKind.Tile && (IsRock(t) || (o > 0 && o != c.uid))) return "Tile is blocked";
            if (rules.rangedNeedsLineOfSight && sp.HasTag("ranged") && !LineOfSight(from, t)) return "No line of sight";
            return "";
        }

        public void Cells(UnitState c, AbilityDef sp, HashSet<Vector2Int> range, HashSet<Vector2Int> valid)
        {
            if (c == null || sp == null || sp.target == TargetKind.Self) return;
            for (int x = 0; x < W; x++)
                for (int z = 0; z < H; z++)
                {
                    var p = new Vector2Int(x, z);
                    if (Cheb(c.cell, p) > sp.range) continue;
                    range.Add(p);
                    if (ReasonFrom(c, sp, c.cell, p) == "") valid.Add(p);
                }
        }

        public List<int> Affected(UnitState c, AbilityDef sp, Vector2Int t)
        {
            var list = new List<int>();
            if (c == null || sp == null) return list;
            if (sp.aoe > 0)
            {
                var center = sp.target == TargetKind.Self ? c.cell : t;
                foreach (var o in units.Values.OrderBy(o => o.uid))
                {
                    if (!o.alive || Cheb(o.cell, center) > sp.aoe) continue;
                    bool hostile = o.team != c.team;
                    if ((sp.affects == AffectsKind.Enemy && hostile) || (sp.affects == AffectsKind.Ally && !hostile))
                        list.Add(o.uid);
                }
                return list;
            }
            if (sp.target == TargetKind.Self)
            {
                list.Add(c.uid);
                return list;
            }
            int first = Occupant(t);
            if (first == 0) return list;
            list.Add(first);
            var tgt = units[first];
            if (sp.projectiles > 1)
            {
                var others = units.Values
                    .Where(o => o.alive && o.uid != first && o.team == tgt.team && Cheb(o.cell, tgt.cell) <= 3)
                    .OrderBy(o => Cheb(o.cell, tgt.cell)).Select(o => o.uid).ToList();
                for (int n = 0; n < sp.projectiles - 1; n++)
                    list.Add(n < others.Count ? others[n] : first);
            }
            return list;
        }
    }
}
