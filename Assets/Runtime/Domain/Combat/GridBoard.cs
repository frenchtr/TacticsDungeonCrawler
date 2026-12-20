using System.Collections.Generic;
using System.Linq;
using Tactics.Runtime.Domain.Abilities;

namespace Tactics.Runtime.Domain.Combat
{
    public class GridBoard
    {
        public readonly int radius;
        public readonly int moveCost;
        private readonly HashSet<HexCoord> rocks = new HashSet<HexCoord>();
        private readonly Dictionary<HexCoord, int> occ = new Dictionary<HexCoord, int>();
        private readonly Dictionary<int, UnitState> units;
        private readonly CombatRules rules;

        public GridBoard(int radius, CombatRules rules, Dictionary<int, UnitState> units)
        {
            this.radius = radius;
            this.rules = rules;
            this.moveCost = CombatMath.Max(1, rules.moveApPerTile);
            this.units = units;
        }

        public void AddRock(HexCoord c)
        {
            this.rocks.Add(c);
        }

        public void Register(UnitState c)
        {
            this.occ[c.cell] = c.uid;
        }

        public void Remove(int uid)
        {
            if (this.units.TryGetValue(uid, out var c) && this.occ.TryGetValue(c.cell, out var o) && o == uid)
            {
                this.occ.Remove(c.cell);
            }
        }

        public bool InBounds(HexCoord c)
        {
            return Hex.InRadius(c, this.radius);
        }

        public bool IsRock(HexCoord c)
        {
            return this.rocks.Contains(c);
        }

        public int Occupant(HexCoord c)
        {
            return this.occ.TryGetValue(c, out var u) ? u : 0;
        }

        public bool IsFree(HexCoord c)
        {
            return this.InBounds(c) && !this.rocks.Contains(c) && !this.occ.ContainsKey(c);
        }

        public int MaxSteps(int uid)
        {
            if (!this.units.TryGetValue(uid, out var c) || !c.isAlive || c.isRootedNow)
            {
                return 0;
            }

            return CombatMath.Max(0, CombatMath.Min(c.ap / this.moveCost, c.moveRange - c.movedThisTurn));
        }

        private Dictionary<HexCoord, int> Bfs(HexCoord s, int steps, out Dictionary<HexCoord, HexCoord> prev)
        {
            var dist = new Dictionary<HexCoord, int> { [s] = 0 };
            prev = new Dictionary<HexCoord, HexCoord>();
            var q = new Queue<HexCoord>();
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

        public Dictionary<HexCoord, int> Reachable(int uid, int steps = -1)
        {
            if (!this.units.TryGetValue(uid, out var c))
            {
                return new Dictionary<HexCoord, int>();
            }

            if (steps < 0)
            {
                steps = this.MaxSteps(uid);
            }

            return this.Bfs(c.cell, steps, out _);
        }

        public int PathLength(int uid, HexCoord t)
        {
            if (!this.units.TryGetValue(uid, out var c) || !this.IsFree(t))
            {
                return -1;
            }

            var d = this.Bfs(c.cell, this.MaxSteps(uid), out _);
            return d.TryGetValue(t, out var v) ? v : -1;
        }

        public List<HexCoord> PathCells(int uid, HexCoord t)
        {
            var path = new List<HexCoord>();
            if (!this.units.TryGetValue(uid, out _))
            {
                return path;
            }

            var d = this.Bfs(this.units[uid].cell, this.MaxSteps(uid), out var prev);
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

        public List<HexCoord> Relocate(int uid, HexCoord t)
        {
            var path = this.PathCells(uid, t);
            if (path.Count == 0)
            {
                return path;
            }

            var c = this.units[uid];
            this.occ.Remove(c.cell);
            c.cell = t;
            this.occ[t] = uid;
            return path;
        }

        public bool Teleport(int uid, HexCoord t)
        {
            if (!this.units.TryGetValue(uid, out var c) || !this.IsFree(t))
            {
                return false;
            }

            this.occ.Remove(c.cell);
            c.cell = t;
            this.occ[t] = uid;
            return true;
        }

        public bool LineOfSight(HexCoord a, HexCoord b)
        {
            foreach (var p in Hex.Line(a, b))
            {
                if (p != a && p != b && this.IsRock(p))
                {
                    return false;
                }
            }

            return true;
        }

        public string ReasonFrom(UnitState c, AbilityDef sp, HexCoord from, HexCoord t)
        {
            if (c == null || sp == null)
            {
                return "No such action";
            }

            if (sp.target == TargetKind.Self)
            {
                return "";
            }

            if (!this.InBounds(t))
            {
                return "Off the board";
            }

            if (Hex.Distance(from, t) > sp.range)
            {
                return "Out of range";
            }

            int o = this.Occupant(t);
            this.units.TryGetValue(o, out var tc);
            if (sp.target == TargetKind.Enemy && (tc == null || !tc.isAlive || tc.team == c.team))
            {
                return "Pick an enemy";
            }

            if (sp.target == TargetKind.Ally && (tc == null || !tc.isAlive || tc.team != c.team))
            {
                return "Pick an ally";
            }

            if (sp.target == TargetKind.Tile && (this.IsRock(t) || (o > 0 && o != c.uid)))
            {
                return "Tile is blocked";
            }

            if (this.rules.rangedNeedsLineOfSight && sp.HasTag("ranged") && !this.LineOfSight(from, t))
            {
                return "No line of sight";
            }

            return "";
        }

        public void Cells(UnitState c, AbilityDef sp, HashSet<HexCoord> range, HashSet<HexCoord> valid)
        {
            if (c == null || sp == null)
            {
                return;
            }

            if (sp.target == TargetKind.Self)
            {
                if (sp.aoe > 0)
                {
                    foreach (var p in Hex.MapCells(this.radius))
                    {
                        if (Hex.Distance(c.cell, p) <= sp.aoe)
                        {
                            range.Add(p);
                            valid.Add(p);
                        }
                    }
                }

                return;
            }

            foreach (var p in Hex.MapCells(this.radius))
            {
                if (Hex.Distance(c.cell, p) > sp.range)
                {
                    continue;
                }

                range.Add(p);
                if (this.ReasonFrom(c, sp, c.cell, p) == "")
                {
                    valid.Add(p);
                }
            }
        }

        public List<int> Affected(UnitState c, AbilityDef sp, HexCoord t)
        {
            if (c == null)
            {
                return new List<int>();
            }

            return this.AffectedFrom(c, sp, c.cell, t);
        }

        /// <summary>
        /// Resolves ability hits from a hypothetical origin without writing the live actor cell.
        /// </summary>
        public List<int> AffectedFrom(UnitState c, AbilityDef sp, HexCoord origin, HexCoord t)
        {
            var list = new List<int>();
            if (c == null || sp == null)
            {
                return list;
            }

            if (sp.areaShape == AreaShape.Line)
            {
                var line = Hex.Line(origin, t);
                foreach (var o in this.units.Values.OrderBy(o => o.uid))
                {
                    if (!o.isAlive || o.cell == origin || !line.Contains(o.cell))
                    {
                        continue;
                    }

                    bool isHostile = o.team != c.team;
                    if ((sp.affects == AffectsKind.Enemy && isHostile) || (sp.affects == AffectsKind.Ally && !isHostile) || sp.affects == AffectsKind.None)
                    {
                        list.Add(o.uid);
                    }
                }

                return list;
            }

            if (sp.aoe > 0)
            {
                var center = sp.target == TargetKind.Self ? origin : t;
                foreach (var o in this.units.Values.OrderBy(o => o.uid))
                {
                    if (!o.isAlive || Hex.Distance(o.cell, center) > sp.aoe)
                    {
                        continue;
                    }

                    bool isHostile = o.team != c.team;
                    if ((sp.affects == AffectsKind.Enemy && isHostile) || (sp.affects == AffectsKind.Ally && !isHostile))
                    {
                        list.Add(o.uid);
                    }
                }

                return list;
            }

            if (sp.target == TargetKind.Self)
            {
                list.Add(c.uid);
                return list;
            }

            int first = this.Occupant(t);
            if (first == 0)
            {
                return list;
            }

            list.Add(first);
            var tgt = this.units[first];
            if (sp.projectiles > 1)
            {
                var others = this.units.Values
                    .Where(o => o.isAlive && o.uid != first && o.team == tgt.team && Hex.Distance(o.cell, tgt.cell) <= 3)
                    .OrderBy(o => Hex.Distance(o.cell, tgt.cell)).Select(o => o.uid).ToList();
                for (int n = 0; n < sp.projectiles - 1; n++)
                {
                    list.Add(n < others.Count ? others[n] : first);
                }
            }

            return list;
        }
    }
}
