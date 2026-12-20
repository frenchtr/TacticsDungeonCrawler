using System;
using System.Collections.Generic;
using System.Linq;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;

namespace Tactics.Runtime.Domain.Combat
{
    public class Grid
    {
        public readonly int radius;
        public readonly int moveCost;
        private readonly HashSet<CellCoord> cells = new HashSet<CellCoord>();
        private readonly HashSet<CellCoord> obstacles = new HashSet<CellCoord>();
        private readonly Dictionary<CellCoord, int> occ = new Dictionary<CellCoord, int>();
        private readonly Dictionary<int, Character> characters;
        private readonly CombatRules rules;

        public Grid(int radius, CombatRules rules, Dictionary<int, Character> characters)
            : this(Hex.MapCells(radius), radius, rules, characters)
        {
        }

        public Grid(IEnumerable<CellCoord> authoredCells, int radius, CombatRules rules, Dictionary<int, Character> characters)
        {
            if (authoredCells == null)
            {
                throw new ArgumentNullException(nameof(authoredCells));
            }

            this.radius = radius;
            this.rules = rules;
            this.moveCost = CombatMath.Max(1, rules.moveApPerCell);
            this.characters = characters;
            foreach (var cell in authoredCells)
            {
                this.cells.Add(cell);
            }

            if (this.cells.Count == 0)
            {
                throw new ArgumentException("Grid requires at least one authored Cell.");
            }
        }

        public IEnumerable<CellCoord> AllCells => this.cells;

        public IEnumerable<CellCoord> AllObstacles => this.obstacles;

        public void AddObstacle(CellCoord c)
        {
            this.obstacles.Add(c);
        }

        public void Register(Character c)
        {
            this.occ[c.Cell] = c.Uid;
        }

        public void Remove(int uid)
        {
            if (this.characters.TryGetValue(uid, out var c) && this.occ.TryGetValue(c.Cell, out var o) && o == uid)
            {
                this.occ.Remove(c.Cell);
            }
        }

        public bool InBounds(CellCoord c)
        {
            return this.cells.Contains(c);
        }

        public bool IsObstacle(CellCoord c)
        {
            return this.obstacles.Contains(c);
        }

        public int Occupant(CellCoord c)
        {
            return this.occ.TryGetValue(c, out var u) ? u : 0;
        }

        public bool IsFree(CellCoord c)
        {
            return this.InBounds(c) && !this.obstacles.Contains(c) && !this.occ.ContainsKey(c);
        }

        public int MaxSteps(int uid)
        {
            if (!this.characters.TryGetValue(uid, out var c) || !c.IsAlive || c.IsRootedNow)
            {
                return 0;
            }

            return CombatMath.Max(0, CombatMath.Min(c.Ap / this.moveCost, c.MoveRange - c.MovedThisTurn));
        }

        private Dictionary<CellCoord, int> Bfs(CellCoord s, int steps, out Dictionary<CellCoord, CellCoord> prev)
        {
            var dist = new Dictionary<CellCoord, int> { [s] = 0 };
            prev = new Dictionary<CellCoord, CellCoord>();
            var q = new Queue<CellCoord>();
            q.Enqueue(s);
            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                int d = dist[cur];
                if (d >= steps)
                {
                    continue;
                }

                foreach (var dir in Hex.Neighbors)
                {
                    var n = cur + dir;
                    if (!dist.ContainsKey(n) && this.IsFree(n))
                    {
                        dist[n] = d + 1;
                        prev[n] = cur;
                        q.Enqueue(n);
                    }
                }
            }

            return dist;
        }

        public Dictionary<CellCoord, int> Reachable(int uid, int steps = -1)
        {
            if (!this.characters.TryGetValue(uid, out var c))
            {
                return new Dictionary<CellCoord, int>();
            }

            if (steps < 0)
            {
                steps = this.MaxSteps(uid);
            }

            return this.Bfs(c.Cell, steps, out _);
        }

        public int PathLength(int uid, CellCoord t)
        {
            if (!this.characters.TryGetValue(uid, out var c) || !this.IsFree(t))
            {
                return -1;
            }

            var d = this.Bfs(c.Cell, this.MaxSteps(uid), out _);
            return d.TryGetValue(t, out var v) ? v : -1;
        }

        public List<CellCoord> PathCells(int uid, CellCoord t)
        {
            var path = new List<CellCoord>();
            if (!this.characters.TryGetValue(uid, out _))
            {
                return path;
            }

            var d = this.Bfs(this.characters[uid].Cell, this.MaxSteps(uid), out var prev);
            if (!d.ContainsKey(t))
            {
                return path;
            }

            var k = t;
            while (prev.TryGetValue(k, out var p))
            {
                path.Insert(0, k);
                k = p;
            }

            return path;
        }

        public List<CellCoord> Relocate(int uid, CellCoord t)
        {
            var path = this.PathCells(uid, t);
            if (path.Count == 0)
            {
                return path;
            }

            var c = this.characters[uid];
            this.occ.Remove(c.Cell);
            c.SetCell(t);
            this.occ[t] = uid;
            return path;
        }

        public bool Teleport(int uid, CellCoord t)
        {
            if (!this.characters.TryGetValue(uid, out var c) || !this.IsFree(t))
            {
                return false;
            }

            this.occ.Remove(c.Cell);
            c.SetCell(t);
            this.occ[t] = uid;
            return true;
        }

        public bool LineOfSight(CellCoord a, CellCoord b)
        {
            foreach (var p in Hex.Line(a, b))
            {
                if (p != a && p != b && this.IsObstacle(p))
                {
                    return false;
                }
            }

            return true;
        }

        public string ReasonFrom(Character c, Ability sp, CellCoord from, CellCoord t)
        {
            if (c == null || sp == null)
            {
                return "No such action";
            }

            if (sp.Target == TargetKind.Self)
            {
                return "";
            }

            if (!this.InBounds(t))
            {
                return "Off the Grid";
            }

            if (Hex.Distance(from, t) > sp.Range)
            {
                return "Out of range";
            }

            int o = this.Occupant(t);
            this.characters.TryGetValue(o, out var tc);
            if (sp.Target == TargetKind.Enemy && (tc == null || !tc.IsAlive || tc.Side == c.Side))
            {
                return "Pick an enemy";
            }

            if (sp.Target == TargetKind.Ally && (tc == null || !tc.IsAlive || tc.Side != c.Side))
            {
                return "Pick an ally";
            }

            if (sp.Target == TargetKind.Cell && (this.IsObstacle(t) || (o > 0 && o != c.Uid)))
            {
                return "Cell is blocked";
            }

            if (this.rules.rangedNeedsLineOfSight && sp.HasTag("ranged") && !this.LineOfSight(from, t))
            {
                return "No line of sight";
            }

            return "";
        }

        public void Cells(Character c, Ability sp, HashSet<CellCoord> range, HashSet<CellCoord> valid)
        {
            if (c == null || sp == null)
            {
                return;
            }

            if (sp.Target == TargetKind.Self)
            {
                if (sp.AreaRadius > 0)
                {
                    foreach (var p in this.cells)
                    {
                        if (Hex.Distance(c.Cell, p) <= sp.AreaRadius)
                        {
                            range.Add(p);
                            valid.Add(p);
                        }
                    }
                }

                return;
            }

            foreach (var p in this.cells)
            {
                if (Hex.Distance(c.Cell, p) > sp.Range)
                {
                    continue;
                }

                range.Add(p);
                if (this.ReasonFrom(c, sp, c.Cell, p) == "")
                {
                    valid.Add(p);
                }
            }
        }

        public List<int> Affected(Character c, Ability sp, CellCoord t)
        {
            if (c == null)
            {
                return new List<int>();
            }

            return this.AffectedFrom(c, sp, c.Cell, t);
        }

        public List<int> AffectedFrom(Character c, Ability sp, CellCoord origin, CellCoord t)
        {
            var list = new List<int>();
            if (c == null || sp == null)
            {
                return list;
            }

            if (sp.AreaShape == AreaShape.Line)
            {
                var line = Hex.Line(origin, t);
                foreach (var o in this.characters.Values.OrderBy(o => o.Uid))
                {
                    if (!o.IsAlive || o.Cell == origin || !line.Contains(o.Cell))
                    {
                        continue;
                    }

                    bool isHostile = o.Side != c.Side;
                    if ((sp.Affects == AffectsKind.Enemy && isHostile) || (sp.Affects == AffectsKind.Ally && !isHostile) || sp.Affects == AffectsKind.None)
                    {
                        list.Add(o.Uid);
                    }
                }

                return list;
            }

            if (sp.AreaRadius > 0)
            {
                var center = sp.Target == TargetKind.Self ? origin : t;
                foreach (var o in this.characters.Values.OrderBy(o => o.Uid))
                {
                    if (!o.IsAlive || Hex.Distance(o.Cell, center) > sp.AreaRadius)
                    {
                        continue;
                    }

                    bool isHostile = o.Side != c.Side;
                    if ((sp.Affects == AffectsKind.Enemy && isHostile) || (sp.Affects == AffectsKind.Ally && !isHostile))
                    {
                        list.Add(o.Uid);
                    }
                }

                return list;
            }

            if (sp.Target == TargetKind.Self)
            {
                list.Add(c.Uid);
                return list;
            }

            int first = this.Occupant(t);
            if (first == 0)
            {
                return list;
            }

            list.Add(first);
            var tgt = this.characters[first];
            if (sp.Projectiles > 1)
            {
                var others = this.characters.Values
                    .Where(o => o.IsAlive && o.Uid != first && o.Side == tgt.Side && Hex.Distance(o.Cell, tgt.Cell) <= 3)
                    .OrderBy(o => Hex.Distance(o.Cell, tgt.Cell)).Select(o => o.Uid).ToList();
                for (int n = 0; n < sp.Projectiles - 1; n++)
                {
                    list.Add(n < others.Count ? others[n] : first);
                }
            }

            return list;
        }
    }
}
