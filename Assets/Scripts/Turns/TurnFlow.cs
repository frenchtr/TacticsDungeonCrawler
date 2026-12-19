using System.Collections.Generic;
using System.Linq;
using Tactics.Combat;
using Tactics.Data;

namespace Tactics.Turns
{
    public class TurnEntry
    {
        public string side;
        public List<int> units = new List<int>();
    }

    public class TurnFlow
    {
        readonly EncounterDef enc;
        readonly Dictionary<int, UnitState> units;
        readonly List<int> uids = new List<int>();
        List<TurnEntry> order = new List<TurnEntry>();
        int entryIndex = -1;
        bool running;

        public int Round { get; private set; }
        public int ActingUid { get; set; }
        public System.Action<string> log;
        public System.Action<int> onDefeated;

        public TurnFlow(EncounterDef enc, Dictionary<int, UnitState> units)
        {
            this.enc = enc;
            this.units = units;
        }

        public void Register(UnitState c) => uids.Add(c.uid);

        IEnumerable<int> Alive(TurnEntry e) => e.units.Where(u => units[u].alive);

        int Compare(int a, int b)
        {
            var ca = units[a];
            var cb = units[b];
            if (ca.initiative != cb.initiative) return cb.initiative.CompareTo(ca.initiative);
            if (ca.team != cb.team) return ca.IsHero ? -1 : 1;
            return a.CompareTo(b);
        }

        public void BuildOrder()
        {
            var sorted = new List<int>(uids);
            sorted.Sort(Compare);
            order = new List<TurnEntry>();
            if (!enc.blocks)
            {
                var heroes = new TurnEntry { side = "hero" };
                var enemies = new TurnEntry { side = "enemy" };
                foreach (var u in sorted) (units[u].IsHero ? heroes : enemies).units.Add(u);
                order = units[sorted[0]].IsHero
                    ? new List<TurnEntry> { heroes, enemies }
                    : new List<TurnEntry> { enemies, heroes };
            }
            else
            {
                foreach (var u in sorted)
                {
                    var c = units[u];
                    var last = order.Count > 0 ? order[order.Count - 1] : null;
                    if (last != null && last.side == c.team && (c.IsHero || units[last.units[0]].defId == c.defId))
                        last.units.Add(u);
                    else order.Add(new TurnEntry { side = c.team, units = { u } });
                }
            }
            log?.Invoke("<color=#B8B0A0>Initiative: " +
                        string.Join(", ", sorted.Select(u => units[u].displayName + " " + units[u].initiative)) +
                        "</color>");
        }

        public void Begin()
        {
            BuildOrder();
            running = true;
            Round = 0;
            entryIndex = -1;
        }

        public void Stop() => running = false;
        public bool Running => running;

        public TurnEntry Advance()
        {
            if (!running) return null;
            for (int n = 0; n <= order.Count; n++)
            {
                entryIndex++;
                if (entryIndex >= order.Count)
                {
                    entryIndex = 0;
                    Round++;
                }
                var e = order[entryIndex];
                if (!Alive(e).Any()) continue;
                return e;
            }
            return null;
        }

        public bool WrappedThisAdvance => entryIndex == 0 && Round > 0;

        public bool BeginTurnOf(int uid)
        {
            var c = units[uid];
            bool ok = c.BeginTurn(enc.statuses);
            if (!ok && !c.alive) onDefeated?.Invoke(uid);
            return ok && c.alive;
        }

        public string CurrentSide =>
            running && entryIndex >= 0 && entryIndex < order.Count ? order[entryIndex].side : "";

        public TurnEntry Current =>
            running && entryIndex >= 0 && entryIndex < order.Count ? order[entryIndex] : null;

        public bool CanAct(int uid)
        {
            if (CurrentSide != "hero") return false;
            if (!units.TryGetValue(uid, out var c) || !c.alive || c.done) return false;
            return order[entryIndex].units.Contains(uid);
        }

        public List<int> CanActNow() =>
            CurrentSide != "hero" ? new List<int>() : order[entryIndex].units.Where(CanAct).ToList();

        public bool EndTurn(int uid)
        {
            if (!CanAct(uid)) return false;
            units[uid].done = true;
            return true;
        }

        public List<int> AliveUnits(TurnEntry e) => Alive(e).ToList();
    }
}
