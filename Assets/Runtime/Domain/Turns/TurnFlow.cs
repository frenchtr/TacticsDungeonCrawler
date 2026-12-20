using System.Collections.Generic;
using System.Linq;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Statuses;

namespace Tactics.Runtime.Domain.Turns
{
    public class TurnFlow
    {
        private readonly EncounterDef enc;
        private readonly Dictionary<int, UnitState> units;
        private readonly List<int> uids = new List<int>();
        private readonly StatusRuntime statusRuntime = new StatusRuntime();
        private List<TurnEntry> order = new List<TurnEntry>();
        private int entryIndex = -1;
        private bool isRunning;

        public int Round { get; private set; }
        public int ActingUid { get; set; }
        public System.Action<string> log;
        public System.Action<int> onDefeated;

        public TurnFlow(EncounterDef enc, Dictionary<int, UnitState> units)
        {
            this.enc = enc;
            this.units = units;
        }

        public void Register(UnitState c)
        {
            this.uids.Add(c.uid);
        }

        private IEnumerable<int> Alive(TurnEntry e)
        {
            return e.units.Where(u => this.units[u].isAlive);
        }

        private int Compare(int a, int b)
        {
            var ca = this.units[a];
            var cb = this.units[b];
            if (ca.initiative != cb.initiative)
            {
                return cb.initiative.CompareTo(ca.initiative);
            }

            if (ca.team != cb.team)
            {
                return ca.IsHero ? -1 : 1;
            }

            return a.CompareTo(b);
        }

        public void BuildOrder()
        {
            var sorted = new List<int>(this.uids);
            sorted.Sort(this.Compare);
            this.order = new List<TurnEntry>();
            if (!this.enc.blocks)
            {
                var heroes = new TurnEntry { side = "hero" };
                var enemies = new TurnEntry { side = "enemy" };
                foreach (var u in sorted)
                {
                    (this.units[u].IsHero ? heroes : enemies).units.Add(u);
                }

                this.order = this.units[sorted[0]].IsHero
                    ? new List<TurnEntry> { heroes, enemies }
                    : new List<TurnEntry> { enemies, heroes };
            }
            else
            {
                foreach (var u in sorted)
                {
                    var c = this.units[u];
                    var last = this.order.Count > 0 ? this.order[this.order.Count - 1] : null;
                    if (last != null && last.side == c.team && (c.IsHero || this.units[last.units[0]].defId == c.defId))
                    {
                        last.units.Add(u);
                    }
                    else
                    {
                        this.order.Add(new TurnEntry { side = c.team, units = { u } });
                    }
                }
            }

            this.log?.Invoke("<color=#B8B0A0>Initiative: " +
                        string.Join(", ", sorted.Select(u => this.units[u].displayName + " " + this.units[u].initiative)) +
                        "</color>");
        }

        public void Begin()
        {
            this.BuildOrder();
            this.isRunning = true;
            this.Round = 0;
            this.entryIndex = -1;
        }

        public void Stop()
        {
            this.isRunning = false;
        }

        public bool IsRunning => this.isRunning;

        public TurnEntry Advance()
        {
            if (!this.isRunning)
            {
                return null;
            }

            for (int n = 0; n <= this.order.Count; n++)
            {
                this.entryIndex++;
                if (this.entryIndex >= this.order.Count)
                {
                    this.entryIndex = 0;
                    this.Round++;
                }

                var e = this.order[this.entryIndex];
                if (!this.Alive(e).Any())
                {
                    continue;
                }

                return e;
            }

            return null;
        }

        public bool HasWrappedThisAdvance => this.entryIndex == 0 && this.Round > 0;

        public bool BeginTurnOf(int uid)
        {
            var c = this.units[uid];
            bool isOk = c.BeginTurn(this.enc.statuses);
            if (!isOk && !c.isAlive)
            {
                this.onDefeated?.Invoke(uid);
            }

            return isOk && c.isAlive;
        }

        /// <summary>
        /// Ticks runtime Status entities at actor turn start. Play still uses UnitState until Phase 3.
        /// </summary>
        public StatusTickResult BeginActorTurn(
            Actor actor,
            Actor source,
            EffectResolver resolver,
            System.Action<Status, int> applyCompatibilityTickDamage)
        {
            if (actor == null)
            {
                throw new System.ArgumentNullException(nameof(actor));
            }

            return actor.TickStatuses(source, resolver, applyCompatibilityTickDamage);
        }

        public StatusControlFlags ReadActorStatusFlags(Actor actor)
        {
            if (actor == null)
            {
                throw new System.ArgumentNullException(nameof(actor));
            }

            return this.statusRuntime.ReadFlags(actor.Statuses);
        }

        public string CurrentSide =>
            this.isRunning && this.entryIndex >= 0 && this.entryIndex < this.order.Count ? this.order[this.entryIndex].side : "";

        public TurnEntry Current =>
            this.isRunning && this.entryIndex >= 0 && this.entryIndex < this.order.Count ? this.order[this.entryIndex] : null;

        public bool CanAct(int uid)
        {
            if (this.CurrentSide != "hero")
            {
                return false;
            }

            if (!this.units.TryGetValue(uid, out var c) || !c.isAlive || c.isDone)
            {
                return false;
            }

            return this.order[this.entryIndex].units.Contains(uid);
        }

        public List<int> CanActNow()
        {
            return this.CurrentSide != "hero" ? new List<int>() : this.order[this.entryIndex].units.Where(this.CanAct).ToList();
        }

        public bool EndTurn(int uid)
        {
            if (!this.CanAct(uid))
            {
                return false;
            }

            this.units[uid].isDone = true;
            return true;
        }

        public List<int> AliveUnits(TurnEntry e)
        {
            return this.Alive(e).ToList();
        }
    }
}
