using System.Collections.Generic;
using System.Linq;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Grid
{
    public class Grid
    {
        public readonly int width;
        public readonly int height;
        public readonly int moveCost;
        private readonly HashSet<CellCoord> rocks = new HashSet<CellCoord>();
        private readonly Dictionary<CellCoord, int> occ = new Dictionary<CellCoord, int>();
        private readonly Dictionary<int, IGridOccupant> occupants = new Dictionary<int, IGridOccupant>();
        private readonly CombatRules rules;

        public Grid(int width, int height, CombatRules rules)
        {
            this.width = width;
            this.height = height;
            this.rules = rules;
            this.moveCost = CombatMath.Max(1, rules.moveApPerCell);
        }

        public void AddRock(CellCoord c)
        {
            this.rocks.Add(c);
        }

        public void Register(IGridOccupant occupant)
        {
            if (occupant == null)
            {
                return;
            }

            this.occupants[occupant.Uid] = occupant;
            this.occ[occupant.Cell] = occupant.Uid;
        }

        public void Remove(int uid)
        {
            if (this.occupants.TryGetValue(uid, out IGridOccupant occupant)
                && this.occ.TryGetValue(occupant.Cell, out int occupiedUid)
                && occupiedUid == uid)
            {
                this.occ.Remove(occupant.Cell);
            }

            this.occupants.Remove(uid);
        }

        public bool InBounds(CellCoord c)
        {
            return Square.InBounds(c, this.width, this.height);
        }

        public bool IsRock(CellCoord c)
        {
            return this.rocks.Contains(c);
        }

        public int Occupant(CellCoord c)
        {
            return this.occ.TryGetValue(c, out int uid) ? uid : 0;
        }

        public bool IsFree(CellCoord c)
        {
            return this.InBounds(c) && !this.rocks.Contains(c) && !this.occ.ContainsKey(c);
        }

        public int MaxSteps(int uid)
        {
            if (!this.occupants.TryGetValue(uid, out IGridOccupant occupant) || !occupant.IsAlive || occupant.IsRootedNow)
            {
                return 0;
            }

            return CombatMath.Max(0, CombatMath.Min(occupant.Ap / this.moveCost, occupant.MoveRange - occupant.MovedThisTurn));
        }

        private Dictionary<CellCoord, int> Bfs(CellCoord s, int steps, out Dictionary<CellCoord, CellCoord> prev)
        {
            var dist = new Dictionary<CellCoord, int> { [s] = 0 };
            prev = new Dictionary<CellCoord, CellCoord>();
            var q = new Queue<CellCoord>();
            q.Enqueue(s);
            while (q.Count > 0)
            {
                CellCoord cur = q.Dequeue();
                int d = dist[cur];
                if (d >= steps)
                {
                    continue;
                }

                foreach (CellCoord dir in Square.Neighbors)
                {
                    CellCoord n = cur + dir;
                    if (!dist.ContainsKey(n) && this.CanStep(cur, n))
                    {
                        dist[n] = d + 1;
                        prev[n] = cur;
                        q.Enqueue(n);
                    }
                }
            }

            return dist;
        }

        private bool CanStep(CellCoord from, CellCoord to)
        {
            if (!this.IsFree(to))
            {
                return false;
            }

            int dx = to.x - from.x;
            int dz = to.z - from.z;
            if (dx == 0 || dz == 0)
            {
                return true;
            }

            CellCoord sideX = new CellCoord(from.x + dx, from.z);
            CellCoord sideZ = new CellCoord(from.x, from.z + dz);
            return !(this.IsCornerBlocked(sideX) && this.IsCornerBlocked(sideZ));
        }

        private bool IsCornerBlocked(CellCoord cell)
        {
            return !this.InBounds(cell) || this.IsRock(cell) || this.Occupant(cell) != 0;
        }

        public Dictionary<CellCoord, int> Reachable(int uid, int steps = -1)
        {
            if (!this.occupants.TryGetValue(uid, out IGridOccupant occupant))
            {
                return new Dictionary<CellCoord, int>();
            }

            if (steps < 0)
            {
                steps = this.MaxSteps(uid);
            }

            return this.Bfs(occupant.Cell, steps, out _);
        }

        public int PathLength(int uid, CellCoord t)
        {
            if (!this.occupants.TryGetValue(uid, out IGridOccupant occupant) || !this.IsFree(t))
            {
                return -1;
            }

            Dictionary<CellCoord, int> d = this.Bfs(occupant.Cell, this.MaxSteps(uid), out _);
            return d.TryGetValue(t, out int v) ? v : -1;
        }

        public List<CellCoord> PathCells(int uid, CellCoord t)
        {
            var path = new List<CellCoord>();
            if (!this.occupants.TryGetValue(uid, out IGridOccupant occupant))
            {
                return path;
            }

            Dictionary<CellCoord, int> d = this.Bfs(occupant.Cell, this.MaxSteps(uid), out Dictionary<CellCoord, CellCoord> prev);
            if (!d.ContainsKey(t))
            {
                return path;
            }

            CellCoord k = t;
            while (prev.TryGetValue(k, out CellCoord p))
            {
                path.Insert(0, k);
                k = p;
            }

            return path;
        }

        public List<CellCoord> Relocate(int uid, CellCoord t)
        {
            List<CellCoord> path = this.PathCells(uid, t);
            if (path.Count == 0)
            {
                return path;
            }

            IGridOccupant occupant = this.occupants[uid];
            this.occ.Remove(occupant.Cell);
            occupant.SetCell(t);
            this.occ[t] = uid;
            return path;
        }

        public bool Teleport(int uid, CellCoord t)
        {
            if (!this.occupants.TryGetValue(uid, out IGridOccupant occupant) || !this.IsFree(t))
            {
                return false;
            }

            this.occ.Remove(occupant.Cell);
            occupant.SetCell(t);
            this.occ[t] = uid;
            return true;
        }

        public bool LineOfSight(CellCoord a, CellCoord b)
        {
            foreach (CellCoord p in Square.Line(a, b))
            {
                if (p != a && p != b && this.IsRock(p))
                {
                    return false;
                }
            }

            return true;
        }

        public string ReasonFrom(IGridOccupant occupant, Ability sp, CellCoord from, CellCoord t)
        {
            if (occupant == null || sp == null)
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

            if (Square.Distance(from, t) > sp.Range)
            {
                return "Out of range";
            }

            int occupiedUid = this.Occupant(t);
            this.occupants.TryGetValue(occupiedUid, out IGridOccupant target);
            if (sp.Target == TargetKind.Enemy && (target == null || !target.IsAlive || target.Side == occupant.Side))
            {
                return "Pick an enemy";
            }

            if (sp.Target == TargetKind.Ally && (target == null || !target.IsAlive || target.Side != occupant.Side))
            {
                return "Pick an ally";
            }

            if (sp.Target == TargetKind.Cell && (this.IsRock(t) || (occupiedUid > 0 && occupiedUid != occupant.Uid)))
            {
                return "Cell is blocked";
            }

            if (this.rules.rangedNeedsLineOfSight && sp.HasTag("ranged") && !this.LineOfSight(from, t))
            {
                return "No line of sight";
            }

            return "";
        }

        public void Cells(IGridOccupant occupant, Ability sp, HashSet<CellCoord> range, HashSet<CellCoord> valid)
        {
            if (occupant == null || sp == null)
            {
                return;
            }

            if (sp.Target == TargetKind.Self)
            {
                if (sp.AreaRadius > 0)
                {
                    foreach (CellCoord p in Square.MapCells(this.width, this.height))
                    {
                        if (Square.Distance(occupant.Cell, p) <= sp.AreaRadius)
                        {
                            range.Add(p);
                            valid.Add(p);
                        }
                    }
                }

                return;
            }

            foreach (CellCoord p in Square.MapCells(this.width, this.height))
            {
                if (Square.Distance(occupant.Cell, p) > sp.Range)
                {
                    continue;
                }

                range.Add(p);
                if (this.ReasonFrom(occupant, sp, occupant.Cell, p) == "")
                {
                    valid.Add(p);
                }
            }
        }

        public List<int> Affected(IGridOccupant occupant, Ability sp, CellCoord t)
        {
            if (occupant == null)
            {
                return new List<int>();
            }

            return this.AffectedFrom(occupant, sp, occupant.Cell, t);
        }

        public List<int> AffectedFrom(IGridOccupant occupant, Ability sp, CellCoord origin, CellCoord t)
        {
            var list = new List<int>();
            if (occupant == null || sp == null)
            {
                return list;
            }

            if (sp.AreaShape == AreaShape.Line)
            {
                List<CellCoord> line = Square.Line(origin, t);
                foreach (IGridOccupant other in this.occupants.Values.OrderBy(o => o.Uid))
                {
                    if (!other.IsAlive || other.Cell == origin || !line.Contains(other.Cell))
                    {
                        continue;
                    }

                    bool isHostile = other.Side != occupant.Side;
                    if ((sp.Affects == AffectsKind.Enemy && isHostile) || (sp.Affects == AffectsKind.Ally && !isHostile) || sp.Affects == AffectsKind.None)
                    {
                        list.Add(other.Uid);
                    }
                }

                return list;
            }

            if (sp.AreaRadius > 0)
            {
                CellCoord center = sp.Target == TargetKind.Self ? origin : t;
                foreach (IGridOccupant other in this.occupants.Values.OrderBy(o => o.Uid))
                {
                    if (!other.IsAlive || Square.Distance(other.Cell, center) > sp.AreaRadius)
                    {
                        continue;
                    }

                    bool isHostile = other.Side != occupant.Side;
                    if ((sp.Affects == AffectsKind.Enemy && isHostile) || (sp.Affects == AffectsKind.Ally && !isHostile))
                    {
                        list.Add(other.Uid);
                    }
                }

                return list;
            }

            if (sp.Target == TargetKind.Self)
            {
                list.Add(occupant.Uid);
                return list;
            }

            int first = this.Occupant(t);
            if (first == 0)
            {
                return list;
            }

            list.Add(first);
            IGridOccupant tgt = this.occupants[first];
            if (sp.Projectiles > 1)
            {
                List<int> others = this.occupants.Values
                    .Where(o => o.IsAlive && o.Uid != first && o.Side == tgt.Side && Square.Distance(o.Cell, tgt.Cell) <= 3)
                    .OrderBy(o => Square.Distance(o.Cell, tgt.Cell)).Select(o => o.Uid).ToList();
                for (int n = 0; n < sp.Projectiles - 1; n++)
                {
                    list.Add(n < others.Count ? others[n] : first);
                }
            }

            return list;
        }
    }
}
