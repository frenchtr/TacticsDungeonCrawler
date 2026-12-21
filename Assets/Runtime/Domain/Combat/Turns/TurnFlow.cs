using System.Collections.Generic;
using System.Linq;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Conditions;

namespace Tactics.Runtime.Domain.Combat.Turns
{
    public class TurnFlow
    {
        private readonly IEncounterTemplate enc;
        private readonly Dictionary<int, Character> characters;
        private readonly List<int> uids = new List<int>();
        private readonly ConditionRuntime conditionRuntime = new ConditionRuntime();
        private List<TurnEntry> order = new List<TurnEntry>();
        private int entryIndex = -1;
        private bool isRunning;

        public int Round { get; private set; }
        public int ActingUid { get; set; }
        public System.Action<string> log;
        public System.Action<int> onDefeated;

        public TurnFlow(IEncounterTemplate enc, Dictionary<int, Character> characters)
        {
            this.enc = enc;
            this.characters = characters;
        }

        public void Register(Character c)
        {
            this.uids.Add(c.Uid);
        }

        private IEnumerable<int> Alive(TurnEntry e)
        {
            return e.characters.Where(u => this.characters[u].IsAlive);
        }

        private int Compare(int a, int b)
        {
            var ca = this.characters[a];
            var cb = this.characters[b];
            if (ca.Initiative != cb.Initiative)
            {
                return cb.Initiative.CompareTo(ca.Initiative);
            }

            if (ca.Side != cb.Side)
            {
                return ca.IsPartyMember ? -1 : 1;
            }

            return a.CompareTo(b);
        }

        public void BuildOrder()
        {
            var sorted = new List<int>(this.uids);
            sorted.Sort(this.Compare);
            this.order = new List<TurnEntry>();
            foreach (var u in sorted)
            {
                var c = this.characters[u];
                string side = c.IsPartyMember ? "party" : "enemy";
                var last = this.order.Count > 0 ? this.order[this.order.Count - 1] : null;
                if (last != null && last.side == side)
                {
                    last.characters.Add(u);
                }
                else
                {
                    this.order.Add(new TurnEntry { side = side, characters = { u } });
                }
            }

            this.log?.Invoke("<color=#B8B0A0>Initiative: " +
                        string.Join(", ", sorted.Select(u => this.characters[u].DisplayName + " " + this.characters[u].Initiative)) +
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
            var c = this.characters[uid];
            bool isOk = c.BeginTurn(this.enc.Conditions);
            if (!isOk && !c.IsAlive)
            {
                this.onDefeated?.Invoke(uid);
            }

            return isOk && c.IsAlive;
        }

        public ConditionTickResult BeginCharacterTurn(
            Character character,
            Character source,
            EffectResolver resolver,
            System.Action<Condition, int> applyCompatibilityTickDamage)
        {
            if (character == null)
            {
                throw new System.ArgumentNullException(nameof(character));
            }

            return character.TickConditions(source, resolver, applyCompatibilityTickDamage);
        }

        public ConditionControlFlags ReadCharacterConditionFlags(Character character)
        {
            if (character == null)
            {
                throw new System.ArgumentNullException(nameof(character));
            }

            return this.conditionRuntime.ReadFlags(character.Conditions);
        }

        public string CurrentSide =>
            this.isRunning && this.entryIndex >= 0 && this.entryIndex < this.order.Count ? this.order[this.entryIndex].side : "";

        public TurnEntry Current =>
            this.isRunning && this.entryIndex >= 0 && this.entryIndex < this.order.Count ? this.order[this.entryIndex] : null;

        public bool CanAct(int uid)
        {
            if (this.CurrentSide != "party")
            {
                return false;
            }

            if (!this.characters.TryGetValue(uid, out var c) || !c.IsAlive || c.IsDone)
            {
                return false;
            }

            return this.order[this.entryIndex].characters.Contains(uid);
        }

        public List<int> CanActNow()
        {
            return this.CurrentSide != "party" ? new List<int>() : this.order[this.entryIndex].characters.Where(this.CanAct).ToList();
        }

        public bool EndTurn(int uid)
        {
            if (!this.CanAct(uid))
            {
                return false;
            }

            this.characters[uid].IsDone = true;
            return true;
        }

        public List<int> AliveCharacters(TurnEntry e)
        {
            return this.Alive(e).ToList();
        }
    }
}
