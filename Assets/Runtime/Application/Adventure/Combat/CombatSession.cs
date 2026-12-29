using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Linq;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat.AI;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Combat.Turns;
using UnityEngine;
using Grid = Tactics.Runtime.Domain.Grid.Grid;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Domain.Party.Inventory;
using Inventory = Tactics.Runtime.Domain.Party.Inventory.Inventory;

[assembly: InternalsVisibleTo("Tactics.Tests.EditMode")]
[assembly: InternalsVisibleTo("Tactics.Tests.PlayMode")]
[assembly: InternalsVisibleTo("Tactics.Editor")]

namespace Tactics.Runtime.Application.Adventure.Combat
{
    public class CombatSession
    {
        public IEncounterTemplate Encounter { get; }
        public CombatRules Rules { get; }
        public float EnemyStepDelay { get; }
        public GameCatalog Catalog { get; }
        public Party Party { get; }
        internal Grid Grid { get; private set; }
        internal EffectResolver Effects => this.effects;
        internal ActionSystem Actions { get; private set; }
        internal TurnFlow Turns { get; private set; }
        internal EnemyTurn Ai { get; private set; }
        internal readonly Dictionary<int, Character> Characters = new Dictionary<int, Character>();
        public readonly List<int> PartyMemberUids = new List<int>();
        internal readonly List<int> EnemyUids = new List<int>();

        public int Selected { get; private set; }
        public int Pending { get; private set; } = -1;
        public int HoverAction { get; private set; } = -1;
        public CellCoord Hover { get; private set; } = CellCoord.None;
        public bool isOver { get; private set; }
        public bool isReady { get; private set; }
        internal bool isWalking;
        internal bool isResolving;
        public bool IsBusy => this.isWalking || this.isResolving;
        public bool IsPlayerLocked => this.IsBusy;
        public const string WaitForCurrentAction = "Wait for the current action";
        private int busyUid;

        public string Banner { get; private set; } = "";
        public string FlashText { get; private set; } = "";
        public float FlashUntil { get; private set; }
        public CombatRejectedMark RejectedMark { get; private set; } = CombatRejectedMark.None;
        public string ResultTitle { get; private set; }
        public string ResultBody { get; private set; }
        public IReadOnlyList<string> LogLines => this.logLines;
        private readonly List<string> logLines = new List<string>();

        public event Action<MoveResult> Moved;
        public event Action<AbilityResult> AbilityUsed;
        public event Action<FloatCue> Floated;
        public event Action<int> CharacterDefeated;
        public event Action PlayerTurnStarted;
        public event Action EnemyTurnStarted;
        public event Action BusyRejected;
        public event Action PresentationSettled;

        private bool isPlayerPhaseOpen;
        private readonly CombatRandom random;
        private GrantedConditionResolver grantedConditions;
        private EffectResolver effects;

        public CombatSession(IEncounterTemplate encounter, CombatRules rules, float enemyStepDelay, GameCatalog catalog, CombatRandom random)
            : this(encounter, rules, enemyStepDelay, catalog, random, null)
        {
        }

        public CombatSession(IEncounterTemplate encounter, CombatRules rules, float enemyStepDelay, GameCatalog catalog, CombatRandom random, Party partyLoadout)
        {
            this.Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            if (encounter == null)
            {
                throw new ArgumentNullException(nameof(encounter));
            }

            this.Encounter = encounter;
            this.Rules = rules ?? new CombatRules();
            this.EnemyStepDelay = enemyStepDelay;
            this.Party = partyLoadout ?? Party.CreateStartingParty(this.Catalog);
        }

        public void Build()
        {
            this.Grid = new Grid(this.Encounter.Width, this.Encounter.Height, this.Rules);
            foreach (var r in this.Encounter.Rocks)
            {
                this.Grid.AddRock(r);
            }

            this.grantedConditions = new GrantedConditionResolver();
            this.effects = new EffectResolver(this.Encounter, this.Catalog, this.random, this.grantedConditions, this.Grid);
            this.Actions = new ActionSystem(
                this.Grid,
                this.Rules,
                this.Encounter,
                this.Characters,
                this.Catalog,
                this.random,
                this.effects,
                this.grantedConditions);
            this.Actions.busyCheck = () => this.IsBusy;
            this.Actions.onDefeated = this.OnDefeated;
            this.Turns = new TurnFlow(this.Encounter, this.Characters);
            this.Turns.log = this.Log;
            this.Turns.onDefeated = this.OnDefeated;
            var planner = new EnemyPlanner(this.Grid, this.Actions, this.Characters);
            this.Ai = new EnemyTurn(this, planner, this.Actions);

            int uid = 0;
            int partySpawnCount = this.Encounter.PartyMembers.Length;
            if (this.Party.PartyMembers.Count < partySpawnCount)
            {
                partySpawnCount = this.Party.PartyMembers.Count;
            }

            for (int i = 0; i < partySpawnCount; i++)
            {
                uid++;
                IEncounterSpawn spawn = this.Encounter.PartyMembers[i];
                ICharacterTemplate partyMember = this.Party.PartyMembers[i] ?? spawn.Character;
                var character = this.Spawn("party", partyMember, new CellCoord(spawn.X, spawn.Z), uid);
                character.ApplyLoadout(this.Party.Evaluate(partyMember), this.Rules);
                character.ReplaceAbilities(this.Party.LoadoutAbilities(partyMember));
                this.ApplyCarriedHealth(character, partyMember);
                this.ApplyCarriedMana(character, partyMember);

                this.PartyMemberUids.Add(uid);
                this.Characters[uid] = character;
            }

            foreach (var e in this.Encounter.Enemies)
            {
                uid++;
                var character = this.Spawn("enemy", e.Character, new CellCoord(e.X, e.Z), uid);
                this.EnemyUids.Add(uid);
                this.Characters[uid] = character;
            }

            var counts = this.EnemyUids.GroupBy(u => this.Characters[u].DisplayName).ToDictionary(g => g.Key, g => g.Count());
            var seen = new Dictionary<string, int>();
            foreach (var u in this.EnemyUids)
            {
                var n = this.Characters[u].DisplayName;
                if (counts[n] < 2)
                {
                    continue;
                }

                seen.TryGetValue(n, out int s);
                seen[n] = ++s;
                this.Characters[u].DisplayName = n + " " + (char)('A' + s - 1);
            }

            foreach (var c in this.Characters.Values.OrderBy(c => c.Uid))
            {
                this.Turns.Register(c);
                if (!c.IsAlive)
                {
                    continue;
                }

                this.Grid.Register(c);
            }
        }

        private void ApplyCarriedHealth(Character character, ICharacterTemplate partyMember)
        {
            if (!this.Party.TryGetCarriedHealth(partyMember, out int carriedHealth))
            {
                return;
            }

            int nextHealth = carriedHealth;
            if (nextHealth > character.MaxHealth)
            {
                nextHealth = character.MaxHealth;
            }

            character.SetHealth(nextHealth);
        }

        private void ApplyCarriedMana(Character character, ICharacterTemplate partyMember)
        {
            if (!this.Party.TryGetCarriedMana(partyMember, out int carriedMana))
            {
                return;
            }

            int nextMana = carriedMana;
            if (nextMana > character.MaxMana)
            {
                nextMana = character.MaxMana;
            }

            character.SetMana(nextMana);
        }

        private Character Spawn(string side, ICharacterTemplate template, CellCoord cell, int uid)
        {
            if (template == null)
            {
                throw new ArgumentException("Encounter spawn is missing a Character template.");
            }

            Character character = template.Create(new CharacterSpawn(uid, side, cell, this.Rules, this.Encounter, this.random, this.Catalog));
            character.BindEncounterEffects(this.effects);
            return character;
        }

        public CharacterSnapshot Snapshot(int uid)
        {
            if (!this.Characters.TryGetValue(uid, out var character) || character == null)
            {
                return null;
            }

            return character.CreateSnapshot();
        }

        /// <summary>
        /// EditMode start seam. Sets the Encounter ready, begins Turns, advances to the
        /// first Initiative Group, and opens a Party player phase when that group is Party.
        /// Play still starts Turns through <see cref="RunFight"/>.
        /// </summary>
        internal void StartTurns()
        {
            if (this.Grid == null || this.Turns == null)
            {
                throw new InvalidOperationException("Combat Encounter must be Built before Turns start.");
            }

            if (this.isReady)
            {
                throw new InvalidOperationException("Combat Encounter Turns have already started.");
            }

            this.isReady = true;
            this.Turns.Begin();
            this.AdvanceToNextGroup();
        }

        /// <summary>
        /// Advances one Initiative Group. Used by EditMode setup to skip a leading enemy group.
        /// </summary>
        internal TurnEntry AdvanceToNextGroup()
        {
            if (this.Turns == null || !this.Turns.IsRunning)
            {
                throw new InvalidOperationException("Combat Encounter Turns must be started before advancing.");
            }

            TurnEntry entry = this.Turns.Advance();
            if (entry == null)
            {
                return null;
            }

            if (entry.side == "party")
            {
                this.StartPlayerTurn(entry);
            }
            else
            {
                IReadOnlyList<int> alive = this.Turns.AliveCharacters(entry);
                for (int i = 0; i < alive.Count; i++)
                {
                    this.Turns.BeginTurnOf(alive[i]);
                    this.DrainFloats(alive[i]);
                }

                this.OnEnemyTurnStarted(alive.Count);
            }

            return entry;
        }

        internal IReadOnlyList<int> AliveInCurrentGroup()
        {
            if (this.Turns == null || this.Turns.Current == null)
            {
                return System.Array.Empty<int>();
            }

            return this.Turns.AliveCharacters(this.Turns.Current);
        }

        /// <summary>
        /// EditMode settle seam. Completes a walk or resolve without a Unity coroutine.
        /// </summary>
        internal void SettlePresentation()
        {
            if (this.isWalking)
            {
                this.FinishWalk();
            }

            if (this.isResolving)
            {
                this.FinishResolve();
            }
        }

        /// <summary>
        /// EditMode continuation seam. After presentation settles, runs enemy Turns with
        /// immediate settle until a Party member can act or the Encounter ends.
        /// Play still continues enemy Turns through <see cref="RunFight"/>.
        /// </summary>
        internal void ContinueSettledUntilPartyCanAct()
        {
            const int continuationGuard = 64;
            for (int step = 0; step < continuationGuard; step++)
            {
                if (this.isOver)
                {
                    return;
                }

                this.SettlePresentation();
                if (this.CurrentSide == "party" && this.Turns.CanActNow().Count > 0)
                {
                    return;
                }

                if (this.CurrentSide == "enemy")
                {
                    this.RunAndSettleCurrentEnemyGroup();
                    if (this.isOver)
                    {
                        return;
                    }
                }

                this.AdvanceToNextGroup();
            }

            throw new InvalidOperationException("Combat Encounter could not reach a playable Party Turn.");
        }

        private void RunAndSettleCurrentEnemyGroup()
        {
            IReadOnlyList<int> alive = this.AliveInCurrentGroup();
            for (int i = 0; i < alive.Count; i++)
            {
                int uid = alive[i];
                if (!this.Characters.TryGetValue(uid, out Character character) || character == null || !character.IsAlive)
                {
                    continue;
                }

                this.Turns.ActingUid = uid;
                this.PumpEnemyTurnSettlingBusy(uid);
                if (this.CheckEnd())
                {
                    this.Turns.ActingUid = 0;
                    return;
                }
            }

            this.Turns.ActingUid = 0;
        }

        private void PumpEnemyTurnSettlingBusy(int uid)
        {
            const int enemyTurnPumpGuard = 256;
            List<IEnumerator> turn = new List<IEnumerator> { this.Ai.TakeTurn(uid) };
            for (int step = 0; step < enemyTurnPumpGuard; step++)
            {
                if (this.IsBusy)
                {
                    this.SettlePresentation();
                }

                if (!this.StepEnemyTurn(turn))
                {
                    this.SettlePresentation();
                    return;
                }
            }

            throw new InvalidOperationException("Enemy Turn did not finish.");
        }

        private bool StepEnemyTurn(List<IEnumerator> stack)
        {
            while (stack.Count > 0)
            {
                IEnumerator current = stack[stack.Count - 1];
                if (!current.MoveNext())
                {
                    stack.RemoveAt(stack.Count - 1);
                    continue;
                }

                object yielded = current.Current;
                if (yielded is IEnumerator nested)
                {
                    stack.Add(nested);
                    continue;
                }

                if (yielded is UnityEngine.YieldInstruction)
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        public IEnumerator RunFight()
        {
            yield return new WaitForSeconds(0.15f);
            this.Log($"<b>{this.Encounter.Type}: {this.Encounter.Name}</b>  ({this.PartyMemberUids.Count} vs {this.EnemyUids.Count})");
            this.isReady = true;
            this.Turns.Begin();
            int lastRound = this.Turns.Round;
            while (!this.isOver && this.Turns.IsRunning)
            {
                var entry = this.Turns.Advance();
                if (entry == null)
                {
                    yield break;
                }

                if (this.Turns.Round != lastRound)
                {
                    lastRound = this.Turns.Round;
                    this.Log($"<color=#B8B0A0>--- Round {this.Turns.Round} ---</color>");
                }

                if (entry.side == "party")
                {
                    this.StartPlayerTurn(entry);
                    if (this.isOver)
                    {
                        yield break;
                    }

                    if (!this.isPlayerPhaseOpen)
                    {
                        continue;
                    }

                    while (this.isPlayerPhaseOpen && !this.isOver)
                    {
                        yield return null;
                    }
                }
                else
                {
                    yield return this.EnemyPhase(entry);
                }
            }
        }

        private void StartPlayerTurn(TurnEntry e)
        {
            foreach (var u in this.Turns.AliveCharacters(e))
            {
                if (this.Turns.BeginTurnOf(u))
                {
                    this.DrainFloats(u);
                    if (this.Characters[u].IsStunnedNow)
                    {
                        this.Characters[u].IsDone = true;
                        this.Log($"{this.Characters[u].DisplayName} is stunned and loses the turn.");
                    }
                }
                else
                {
                    this.DrainFloats(u);
                }
            }

            if (this.CheckEnd())
            {
                return;
            }

            if (this.Turns.CanActNow().Count == 0)
            {
                this.isPlayerPhaseOpen = false;
                return;
            }

            this.isPlayerPhaseOpen = true;
            this.OnPlayerTurn();
        }

        private IEnumerator EnemyPhase(TurnEntry e)
        {
            var alive = this.Turns.AliveCharacters(e);
            this.OnEnemyTurnStarted(alive.Count);
            yield return new WaitForSeconds(0.35f);
            foreach (var u in alive)
            {
                if (!this.Turns.IsRunning)
                {
                    yield break;
                }

                if (!this.Characters[u].IsAlive)
                {
                    continue;
                }

                this.Turns.ActingUid = u;
                if (this.Turns.BeginTurnOf(u))
                {
                    this.DrainFloats(u);
                    yield return this.Ai.TakeTurn(u);
                }
                else
                {
                    this.DrainFloats(u);
                }

                if (this.CheckEnd())
                {
                    this.Turns.ActingUid = 0;
                    yield break;
                }

                yield return new WaitForSeconds(0.15f);
            }

            this.Turns.ActingUid = 0;
        }

        public void Log(string s)
        {
            this.logLines.Add(s);
            if (this.logLines.Count > 16)
            {
                this.logLines.RemoveAt(0);
            }
        }

        public void SetBanner(string s)
        {
            this.Banner = s;
        }

        public void Flash(string s)
        {
            this.FlashText = s;
            this.FlashUntil = Time.time + 2f;
        }

        /// <summary>
        /// Records a rejection Flash, one combat log entry, and an optional rejected mark.
        /// Flash-only rejections leave any existing mark unchanged.
        /// </summary>
        private void RecordRejection(string reason, CombatRejectedMark mark)
        {
            this.Flash(reason);
            this.Log(reason);
            if (mark != null && mark.HasMark)
            {
                this.RejectedMark = mark;
            }
        }

        private void ClearRejectedMark()
        {
            this.RejectedMark = CombatRejectedMark.None;
        }

        private CombatRejectedMark MarkForAbilityRejection(int abilityIndex, int slotIndex)
        {
            if (slotIndex >= 0)
            {
                return CombatRejectedMark.ForActionSlot(slotIndex);
            }

            Ability spec = this.Actions != null ? this.Actions.Spec(this.Selected, abilityIndex) : null;
            string abilityId = spec != null ? spec.TemplateId : string.Empty;
            IReadOnlyList<ActionBarShortcut> slots = this.SelectedActionBarSlots();
            for (int i = 0; i < slots.Count; i++)
            {
                ActionBarShortcut slot = slots[i];
                if (slot != null && slot.Ability != null && slot.Ability.Id == abilityId)
                {
                    return CombatRejectedMark.ForActionSlot(i);
                }
            }

            return CombatRejectedMark.ForActionBar();
        }

        private CombatRejectedMark MarkForConsumableRejection(IItemTemplate item, int slotIndex)
        {
            if (slotIndex >= 0)
            {
                return CombatRejectedMark.ForActionSlot(slotIndex);
            }

            IReadOnlyList<ActionBarShortcut> slots = this.SelectedActionBarSlots();
            for (int i = 0; i < slots.Count; i++)
            {
                ActionBarShortcut slot = slots[i];
                if (slot != null && slot.Consumable != null && item != null && slot.Consumable.Id == item.Id)
                {
                    return CombatRejectedMark.ForActionSlot(i);
                }
            }

            return CombatRejectedMark.None;
        }

        private void DrainFloats(int uid)
        {
            if (!this.Characters.TryGetValue(uid, out var c))
            {
                return;
            }

            foreach (var cue in c.DrainFloats())
            {
                this.Floated?.Invoke(cue);
            }
        }

        private void DrainAllFloats()
        {
            foreach (var uid in this.Characters.Keys.ToList())
            {
                this.DrainFloats(uid);
            }
        }

        public void OnDefeated(int uid)
        {
            this.Grid.Remove(uid);
            this.Actions.ClearTelegraphs(uid);
            if (this.Selected == uid)
            {
                this.Selected = 0;
                this.Pending = -1;
                this.HoverAction = -1;
                this.ClearRejectedMark();
            }

            this.CharacterDefeated?.Invoke(uid);
        }

        public bool CheckEnd()
        {
            if (this.isOver)
            {
                return true;
            }

            int h = this.PartyMemberUids.Count(u => this.Characters[u].IsAlive);
            int e = this.EnemyUids.Count(u => this.Characters[u].IsAlive);
            if (h > 0 && e > 0)
            {
                return false;
            }

            this.isOver = true;
            this.isPlayerPhaseOpen = false;
            this.Turns.Stop();
            this.Selected = 0;
            this.Pending = -1;
            this.HoverAction = -1;
            this.ClearRejectedMark();
            foreach (int heroUid in this.PartyMemberUids)
            {
                this.grantedConditions.OnEncounterEnd(this.Characters[heroUid], this.effects);
                this.DrainFloats(heroUid);
            }
            if (e == 0)
            {
                this.ResultTitle = "Victory";
                this.ResultBody = $"The {this.Encounter.Name} are defeated in {this.Turns.Round} rounds.\nSurvivors: " +
                             string.Join(", ", this.PartyMemberUids.Where(u => this.Characters[u].IsAlive).Select(u => this.Characters[u].DisplayName));
            }
            else
            {
                this.ResultTitle = "Defeat";
                this.ResultBody = $"Your Party fell to the {this.Encounter.Name} in round {this.Turns.Round}.";
            }

            return true;
        }

        public void Select(int uid)
        {
            if (!this.Turns.CanAct(uid))
            {
                return;
            }

            if (this.Selected != uid)
            {
                this.ClearRejectedMark();
            }

            this.Selected = uid;
            this.Pending = -1;
            this.HoverAction = -1;
            var c = this.Characters[uid];
            var others = this.Turns.CanActNow().Where(u => u != uid).Select(u => this.Characters[u].DisplayName).ToList();
            var msg = $"<color=#5CC8E8>Party Initiative Group</color>   {c.Tag} Turn - {c.Ap} AP";
            if (c.IsRootedNow)
            {
                msg += "  <color=#7FD3F2>(rooted)</color>";
            }

            if (others.Count > 0)
            {
                msg += $"   <size=13><color=#B8B0A0>{string.Join(", ", others)} can also act (Tab or click)</color></size>";
            }

            if (c.Ap <= 0)
            {
                msg += "   <color=#FFD54A>Out of AP - End Turn (Space)</color>";
            }

            this.SetBanner(msg);
        }

        public void OnPlayerTurn()
        {
            var list = this.Turns.CanActNow();
            if (list.Count == 0)
            {
                return;
            }

            this.Select(this.Turns.CanAct(this.Selected) ? this.Selected : list[0]);
            this.PlayerTurnStarted?.Invoke();
        }

        public void OnEnemyTurnStarted(int n)
        {
            if (this.Selected != 0)
            {
                this.ClearRejectedMark();
            }

            this.Selected = 0;
            this.Pending = -1;
            this.SetBanner("<color=#E57A6A>Enemy Initiative Group</color>" + (n > 1 ? $"  -  {n} Characters act in Initiative order" : ""));
            this.EnemyTurnStarted?.Invoke();
        }

        public void FinishWalk()
        {
            if (!this.isWalking)
            {
                return;
            }

            this.isWalking = false;
            this.RaiseSettledIfIdle();
            this.ContinueAfterPresentationSettle();
        }

        public void FinishResolve()
        {
            if (!this.isResolving)
            {
                return;
            }

            this.isResolving = false;
            this.RaiseSettledIfIdle();
            this.ContinueAfterPresentationSettle();
        }

        private void RaiseSettledIfIdle()
        {
            if (!this.IsBusy)
            {
                this.PresentationSettled?.Invoke();
            }
        }

        private void ContinueAfterPresentationSettle()
        {
            if (this.IsBusy)
            {
                return;
            }

            int uid = this.busyUid;
            this.busyUid = 0;
            if (uid == 0 || this.isOver)
            {
                return;
            }

            if (!this.Characters.TryGetValue(uid, out Character actor) || actor.Side != "party")
            {
                return;
            }

            this.AfterPlayerAction(uid);
        }

        public void AfterPlayerAction(int uid)
        {
            if (this.CheckEnd())
            {
                return;
            }

            if (this.Turns.CanAct(uid))
            {
                this.Select(uid);
            }
            else
            {
                this.OnPlayerTurn();
            }
        }

        public MoveResult TryMove(int uid, CellCoord t)
        {
            var result = this.Actions.PerformMove(uid, t);
            if (!result.isOk)
            {
                return result;
            }

            this.isWalking = true;
            this.busyUid = uid;
            this.ClearRejectedMark();
            this.Log($"{this.Characters[uid].Tag} moves.");
            this.Moved?.Invoke(result);
            return result;
        }

        public CompatibilityResult CheckConsumable(int uid, IItemTemplate item)
        {
            if (this.isOver)
            {
                return CompatibilityResult.Incompatible("The Combat Encounter is over.");
            }

            if (!this.Turns.CanAct(uid))
            {
                return CompatibilityResult.Incompatible("Wait for this Character's Turn.");
            }

            if (this.Party == null)
            {
                return CompatibilityResult.Incompatible("No Party Inventory is available.");
            }

            if (item == null || !item.IsConsumable)
            {
                return CompatibilityResult.Incompatible("That Item cannot be used.");
            }

            if (this.Party.AvailableCount(item) <= 0)
            {
                return CompatibilityResult.Incompatible(item.Name + " is not in the Inventory.");
            }

            Character character = this.Characters[uid];
            if (character.Ap < item.UseActionPoints)
            {
                return CompatibilityResult.Incompatible(character.DisplayName + " needs " + item.UseActionPoints + " Action Point" + (item.UseActionPoints == 1 ? "" : "s") + ".");
            }

            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUseConsumable(int uid, IItemTemplate item)
        {
            return this.TryUseConsumable(uid, item, -1);
        }

        public CompatibilityResult TryUseConsumable(int uid, IItemTemplate item, int slotIndex)
        {
            return this.ApplyConsumable(uid, item, CellCoord.None, false, slotIndex);
        }

        /// <summary>
        /// Test seam for a Combat Consumable Effect that needs a destination Cell.
        /// Player-facing Combat Consumable use stays self-targeted.
        /// </summary>
        internal CompatibilityResult TryUseConsumable(int uid, IItemTemplate item, CellCoord destination)
        {
            return this.ApplyConsumable(uid, item, destination, true, -1);
        }

        private CompatibilityResult ApplyConsumable(int uid, IItemTemplate item, CellCoord destination, bool hasDestination, int slotIndex)
        {
            CompatibilityResult check = this.CheckConsumable(uid, item);
            if (!check.IsCompatible)
            {
                this.RecordRejection(check.Reason, this.MarkForConsumableRejection(item, slotIndex));
                return check;
            }

            Character character = this.Characters[uid];
            if (!character.SpendAP(item.UseActionPoints))
            {
                CompatibilityResult rejected = CompatibilityResult.Incompatible(character.DisplayName + " needs " + item.UseActionPoints + " Action Points.");
                this.RecordRejection(rejected.Reason, this.MarkForConsumableRejection(item, slotIndex));
                return rejected;
            }

            int manaBefore = character.Mana;
            EffectContext context = EffectContext.ForCharacter(
                character,
                character,
                item,
                EffectTrigger.OnItemUse,
                1f,
                null,
                hasDestination ? destination : character.Cell,
                hasDestination,
                this.Grid,
                0,
                item.Name,
                null);
            this.effects.ApplyEffects(item.UseEffects, context);
            int restoredMana = character.Mana - manaBefore;
            CompatibilityResult spent = this.Party.TryUseItem(item);
            this.DrainAllFloats();
            this.ClearRejectedMark();
            this.Log($"{character.Tag} uses {item.Name}.");
            if (restoredMana > 0)
            {
                this.Log($"{character.Tag} restores {restoredMana} Mana.");
            }

            this.AfterPlayerAction(uid);
            return spent;
        }

        /// <summary>
        /// Rejection reason for an Ability, or empty when the Character may attempt it.
        /// </summary>
        public string CheckAbility(int uid, int abilityIndex)
        {
            if (this.Actions == null)
            {
                return "No such action";
            }

            return this.Actions.Check(uid, abilityIndex);
        }

        /// <summary>
        /// Enemy plan for the given Character. Planning stays inside the Combat Encounter.
        /// </summary>
        public EnemyPlan PlanEnemy(int uid)
        {
            var planner = new EnemyPlanner(this.Grid, this.Actions, this.Characters);
            return planner.MakePlan(uid);
        }

        /// <summary>
        /// Uids the given Character currently treats as foes while planning.
        /// </summary>
        public IReadOnlyList<int> PlannedFoeUids(int uid)
        {
            var planner = new EnemyPlanner(this.Grid, this.Actions, this.Characters);
            if (!this.Characters.TryGetValue(uid, out Character character) || character == null)
            {
                return Array.Empty<int>();
            }

            var foes = planner.Foes(character);
            var uids = new List<int>(foes.Count);
            for (int i = 0; i < foes.Count; i++)
            {
                uids.Add(foes[i].Uid);
            }

            return uids;
        }

        public AbilityResult TryAbility(int uid, int i, CellCoord t)
        {
            var result = this.Actions.Perform(uid, i, t);
            if (!result.isOk)
            {
                return result;
            }

            foreach (var line in result.logs)
            {
                this.Log(line);
            }

            if (!string.IsNullOrEmpty(result.banner))
            {
                this.SetBanner(result.banner);
            }

            this.DrainAllFloats();
            this.ClearRejectedMark();
            this.isResolving = true;
            this.busyUid = uid;
            this.AbilityUsed?.Invoke(result);
            return result;
        }

        public AbilityResult ResolveTelegraph(int uid)
        {
            var result = this.Actions.ResolveTelegraph(uid);
            if (!result.isOk)
            {
                return result;
            }

            foreach (var line in result.logs)
            {
                this.Log(line);
            }

            if (!string.IsNullOrEmpty(result.banner))
            {
                this.SetBanner(result.banner);
            }

            this.DrainAllFloats();
            this.isResolving = true;
            this.busyUid = uid;
            this.AbilityUsed?.Invoke(result);
            return result;
        }

        public void ChooseAbility(int i)
        {
            this.ChooseAbility(i, -1);
        }

        public void ChooseAbility(int i, int slotIndex)
        {
            if (this.isOver || this.IsPlayerLocked || !this.Turns.CanAct(this.Selected))
            {
                if (this.IsPlayerLocked)
                {
                    this.RecordRejection(WaitForCurrentAction, CombatRejectedMark.None);
                }

                return;
            }

            var sp = this.Actions.Spec(this.Selected, i);
            if (sp == null)
            {
                return;
            }

            var r = this.Actions.Check(this.Selected, i);
            if (r != "")
            {
                this.RecordRejection(r, this.MarkForAbilityRejection(i, slotIndex));
                return;
            }

            if (this.RejectedMark.Kind == CombatRejectedMarkKind.ActionBar)
            {
                this.ClearRejectedMark();
            }

            if (sp.Target == TargetKind.Self)
            {
                int uid = this.Selected;
                this.TryAbility(uid, i, this.Characters[uid].Cell);
                return;
            }

            this.Pending = this.Pending == i ? -1 : i;
        }

        public void PartyClicked(int index)
        {
            if (index < 0 || index >= this.PartyMemberUids.Count || this.isOver || this.IsPlayerLocked)
            {
                return;
            }

            int uid = this.PartyMemberUids[index];
            if (this.Turns.CanAct(uid))
            {
                this.Select(uid);
            }
            else if (this.Turns.CurrentSide != "party")
            {
                this.RecordRejection("Wait for the Party Initiative Group", CombatRejectedMark.None);
            }
            else if (!this.Characters[uid].IsAlive)
            {
                this.RecordRejection($"{this.Characters[uid].DisplayName} is killed", CombatRejectedMark.None);
            }
            else
            {
                this.RecordRejection($"{this.Characters[uid].DisplayName} has already ended the turn", CombatRejectedMark.None);
            }
        }

        public void EndTurn()
        {
            if (this.IsPlayerLocked)
            {
                this.RecordRejection(WaitForCurrentAction, CombatRejectedMark.None);
                return;
            }

            if (this.isOver || !this.Turns.CanAct(this.Selected))
            {
                return;
            }

            var c = this.Characters[this.Selected];
            this.ClearRejectedMark();
            this.Log($"{c.Tag} ends the turn" + (c.Ap > 0 ? $" ({c.Ap} AP unused)" : "") + ".");
            this.Pending = -1;
            this.HoverAction = -1;
            this.Turns.EndTurn(this.Selected);
            if (this.Turns.CanActNow().Count == 0)
            {
                this.isPlayerPhaseOpen = false;
            }
            else if (this.Turns.CurrentSide == "party" && !this.isOver)
            {
                this.OnPlayerTurn();
            }
        }

        public void Cancel()
        {
            if (this.Pending >= 0)
            {
                this.Pending = -1;
            }
        }

        public void NextPartyMember()
        {
            var list = this.Turns.CanActNow();
            if (list.Count > 1)
            {
                this.Select(list[(list.IndexOf(this.Selected) + 1) % list.Count]);
            }
        }

        public int ConfirmWorld()
        {
            if (!this.Grid.InBounds(this.Hover))
            {
                return 0;
            }

            int uid = this.Selected;
            if (this.Pending >= 0)
            {
                var r = this.Actions.CheckTarget(uid, this.Pending, this.Hover);
                if (r != "")
                {
                    this.RecordRejection(r, CombatRejectedMark.ForCell(this.Hover));
                    return 0;
                }

                int i = this.Pending;
                this.Pending = -1;
                if (this.TryAbility(uid, i, this.Hover).isOk)
                {
                    return uid;
                }

                return 0;
            }

            int o = this.Grid.Occupant(this.Hover);
            if (o > 0)
            {
                if (o != uid && this.Turns.CanAct(o))
                {
                    this.Select(o);
                }
                else if (this.Characters.TryGetValue(uid, out var sel) && this.Characters[o].Side != sel.Side)
                {
                    this.RecordRejection(
                        $"Choose an attack first (1-{this.Actions.Count(uid)})",
                        CombatRejectedMark.ForActionBar());
                }

                return 0;
            }

            var m = this.Actions.CanMove(uid, this.Hover);
            if (m != "")
            {
                this.RecordRejection(m, CombatRejectedMark.ForCell(this.Hover));
                return 0;
            }

            if (this.TryMove(uid, this.Hover).isOk)
            {
                return uid;
            }

            return 0;
        }

        public CombatCommandResult Submit(CombatCommand command)
        {
            if (command == null)
            {
                return CombatCommandResult.Rejected("No Combat command was submitted.");
            }

            switch (command.Kind)
            {
                case CombatCommandKind.Select:
                    this.Select(command.Uid);
                    return CombatCommandResult.Ok(command.Uid);
                case CombatCommandKind.Confirm:
                    if (this.IsPlayerLocked)
                    {
                        this.RecordRejection(WaitForCurrentAction, CombatRejectedMark.None);
                        this.BusyRejected?.Invoke();
                        return CombatCommandResult.Rejected(WaitForCurrentAction);
                    }

                    int confirmed = this.ConfirmWorld();
                    return confirmed != 0 ? CombatCommandResult.Ok(confirmed) : CombatCommandResult.Rejected(this.FlashText);
                case CombatCommandKind.UseItem:
                    CompatibilityResult itemResult = this.TryUseConsumable(command.Uid, command.Item, command.SlotIndex);
                    return itemResult.IsCompatible
                        ? CombatCommandResult.Ok(command.Uid)
                        : CombatCommandResult.Rejected(itemResult.Reason);
                case CombatCommandKind.Cancel:
                    this.Cancel();
                    return CombatCommandResult.Ok();
                case CombatCommandKind.EndTurn:
                    if (this.IsPlayerLocked)
                    {
                        this.EndTurn();
                        this.BusyRejected?.Invoke();
                        return CombatCommandResult.Rejected(WaitForCurrentAction);
                    }

                    this.EndTurn();
                    return CombatCommandResult.Ok(this.Selected);
                case CombatCommandKind.ChooseAbility:
                    if (this.IsPlayerLocked)
                    {
                        this.ChooseAbility(command.Index, command.SlotIndex);
                        this.BusyRejected?.Invoke();
                        return CombatCommandResult.Rejected(WaitForCurrentAction);
                    }

                    this.ChooseAbility(command.Index, command.SlotIndex);
                    return CombatCommandResult.Ok(this.Selected);
                case CombatCommandKind.NextPartyMember:
                    this.NextPartyMember();
                    return CombatCommandResult.Ok(this.Selected);
                case CombatCommandKind.PartyClicked:
                    this.PartyClicked(command.Index);
                    return CombatCommandResult.Ok(this.Selected);
                case CombatCommandKind.Hover:
                    this.Hover = command.Cell;
                    return CombatCommandResult.Ok();
                case CombatCommandKind.HoverAction:
                    this.HoverAction = command.Index;
                    return CombatCommandResult.Ok();
                default:
                    return CombatCommandResult.Rejected("Unknown Combat command.");
            }
        }

        public CombatCommandResult Confirm()
        {
            return this.Submit(CombatCommand.Confirm());
        }

        public CombatCommandResult UseItem(int uid, IItemTemplate item)
        {
            return this.Submit(CombatCommand.UseItem(uid, item));
        }

        public CombatEncounterSnapshot EncounterSnapshot()
        {
            var present = new List<int>(this.Characters.Keys);
            present.Sort();
            var snapshots = new CharacterSnapshot[present.Count];
            for (int i = 0; i < present.Count; i++)
            {
                snapshots[i] = this.Snapshot(present[i]);
            }

            int hoverOccupant = this.InBounds(this.Hover) ? this.Occupant(this.Hover) : 0;
            int inspectUid = hoverOccupant > 0 ? hoverOccupant : this.Selected;
            var readyUids = new List<int>();
            var forecasts = new Dictionary<int, CombatForecast>();
            for (int i = 0; i < present.Count; i++)
            {
                int uid = present[i];
                if (this.CanAct(uid))
                {
                    readyUids.Add(uid);
                }

                forecasts[uid] = this.Forecast(uid);
            }

            return new CombatEncounterSnapshot(
                this.isReady,
                this.isOver,
                this.IsBusy,
                this.IsPlayerLocked,
                this.Selected,
                this.Pending,
                this.HoverAction,
                this.Hover,
                this.Turns != null ? this.Turns.ActingUid : 0,
                this.CurrentSide,
                this.Round,
                this.Banner,
                this.FlashText,
                this.FlashUntil,
                this.logLines,
                this.PartyMemberUids,
                present,
                snapshots,
                this.Outcome(),
                hoverOccupant,
                this.Selected > 0 && this.CanAct(this.Selected),
                readyUids,
                this.LegalActions(),
                this.LegalItems(),
                this.PreviewSpend(),
                forecasts,
                inspectUid > 0 ? this.InspectForecastLine(inspectUid) : string.Empty,
                this.SelectedActionBarSlots(),
                this.PreviewManaSpend(),
                this.RejectedMark);
        }

        public CombatOutcome Outcome()
        {
            return new CombatOutcome(
                this.isOver,
                this.ResultTitle == "Victory",
                this.ResultTitle,
                this.ResultBody);
        }

        public string CurrentSide => this.Turns != null ? this.Turns.CurrentSide ?? string.Empty : string.Empty;

        public int Round => this.Turns != null ? this.Turns.Round : 0;

        public int ActingUid => this.Turns != null ? this.Turns.ActingUid : 0;

        public bool CanAct(int uid)
        {
            return this.Turns != null && this.Turns.CanAct(uid);
        }

        public bool InBounds(CellCoord cell)
        {
            return this.Grid != null && this.Grid.InBounds(cell);
        }

        public int Occupant(CellCoord cell)
        {
            return this.Grid != null ? this.Grid.Occupant(cell) : 0;
        }

        public IReadOnlyList<int> PresentUids
        {
            get
            {
                var present = new List<int>(this.Characters.Keys);
                present.Sort();
                return present;
            }
        }

        public IReadOnlyList<CombatLegalAction> LegalActions()
        {
            var actions = new List<CombatLegalAction>();
            if (this.Selected <= 0 || this.Actions == null)
            {
                return actions;
            }

            int count = this.Actions.Count(this.Selected);
            CharacterSnapshot snapshot = this.Snapshot(this.Selected);
            for (int i = 0; i < count; i++)
            {
                Ability spec = this.Actions.Spec(this.Selected, i);
                int remaining = snapshot != null && i < snapshot.Abilities.Count ? snapshot.Abilities[i].RemainingCooldown : 0;
                actions.Add(new CombatLegalAction(
                    i,
                    spec != null ? spec.TemplateId : string.Empty,
                    spec != null ? spec.Name : string.Empty,
                    spec != null ? this.Actions.Cost(this.Selected, i) : 0,
                    spec != null ? spec.ManaCost : 0,
                    this.Actions.Check(this.Selected, i),
                    this.Pending == i,
                    remaining,
                    this.Actions.Describe(this.Selected, i),
                    spec != null ? spec.Target : TargetKind.Self));
            }

            return actions;
        }

        public IReadOnlyList<CombatLegalItem> LegalItems()
        {
            var items = new List<CombatLegalItem>();
            if (this.Party == null)
            {
                return items;
            }

            IReadOnlyList<ActionBarShortcut> slots = this.SelectedActionBarSlots();
            for (int i = 0; i < slots.Count; i++)
            {
                ActionBarShortcut slot = slots[i];
                if (slot == null || slot.Consumable == null)
                {
                    continue;
                }

                IItemTemplate item = slot.Consumable;
                CompatibilityResult check = this.Selected > 0
                    ? this.CheckConsumable(this.Selected, item)
                    : CompatibilityResult.Incompatible("Select a Character first.");
                items.Add(new CombatLegalItem(item, this.Party.AvailableCount(item), check.IsCompatible ? string.Empty : check.Reason));
            }

            return items;
        }

        private IReadOnlyList<ActionBarShortcut> SelectedActionBarSlots()
        {
            ICharacterTemplate partyMember = this.SelectedPartyMember();
            if (this.Party == null || partyMember == null)
            {
                return System.Array.Empty<ActionBarShortcut>();
            }

            return this.Party.ActionBarSlots(partyMember);
        }

        private ICharacterTemplate SelectedPartyMember()
        {
            if (this.Selected <= 0 || !this.Characters.TryGetValue(this.Selected, out Character character) || character == null)
            {
                return null;
            }

            return character.Template;
        }

        public string DescribeAbility(int index)
        {
            if (this.Selected <= 0 || this.Actions == null)
            {
                return string.Empty;
            }

            return this.Actions.Describe(this.Selected, index);
        }

        public int PreviewSpend()
        {
            if (this.Selected <= 0 || !this.CanAct(this.Selected) || this.Actions == null)
            {
                return 0;
            }

            int action = this.Pending >= 0 ? this.Pending : this.HoverAction;
            if (action >= 0 && this.Actions.Check(this.Selected, action) == "")
            {
                return this.Actions.Cost(this.Selected, action);
            }

            if (this.Pending < 0 && this.InBounds(this.Hover) && this.Actions.CanMove(this.Selected, this.Hover) == "")
            {
                return this.Actions.MoveCost(this.Selected, this.Hover);
            }

            return 0;
        }

        public int PreviewManaSpend()
        {
            if (this.Selected <= 0 || !this.CanAct(this.Selected) || this.Actions == null)
            {
                return 0;
            }

            if (!this.Characters.TryGetValue(this.Selected, out Character character) || character == null || character.MaxMana <= 0)
            {
                return 0;
            }

            int action = this.Pending >= 0 ? this.Pending : this.HoverAction;
            if (action < 0 || this.Actions.Check(this.Selected, action) != "")
            {
                return 0;
            }

            Ability spec = this.Actions.Spec(this.Selected, action);
            return spec != null ? spec.ManaCost : 0;
        }

        public CombatForecast Forecast(int targetUid)
        {
            int action = this.Pending >= 0 ? this.Pending : this.HoverAction;
            if (this.Selected <= 0 || action < 0 || this.Actions == null || this.Grid == null)
            {
                return CombatForecast.None;
            }

            if (!this.Characters.TryGetValue(targetUid, out Character target) || target == null || !target.IsAlive)
            {
                return CombatForecast.None;
            }

            if (!this.Grid.InBounds(this.Hover))
            {
                return CombatForecast.None;
            }

            if (this.Actions.CheckTarget(this.Selected, action, this.Hover) != "")
            {
                return CombatForecast.None;
            }

            Ability spec = this.Actions.Spec(this.Selected, action);
            var hit = this.Grid.Affected(this.Characters[this.Selected], spec, this.Hover);
            if (!hit.Contains(targetUid))
            {
                return CombatForecast.None;
            }

            var damage = this.Actions.Predict(this.Selected, action, targetUid);
            return new CombatForecast(damage.min, damage.max, this.PredictHeal(this.Selected, action, targetUid));
        }

        public string InspectForecastLine(int occupantUid)
        {
            int action = this.Pending >= 0 ? this.Pending : this.HoverAction;
            if (this.Selected <= 0 || action < 0 || this.Actions == null || this.Grid == null)
            {
                return string.Empty;
            }

            CharacterSnapshot snapshot = this.Snapshot(occupantUid);
            CellCoord inspectCell = this.Grid.InBounds(this.Hover) ? this.Hover : (snapshot != null ? snapshot.Cell : CellCoord.None);
            if (this.Actions.CheckTarget(this.Selected, action, inspectCell) != "")
            {
                return string.Empty;
            }

            var predicted = this.Actions.Predict(this.Selected, action, occupantUid);
            if (predicted.max <= 0)
            {
                return string.Empty;
            }

            Ability spec = this.Actions.Spec(this.Selected, action);
            return spec.Name + ": " + predicted.min + "-" + predicted.max + " damage";
        }

        public CombatBoardSnapshot Board()
        {
            var range = new HashSet<CellCoord>();
            var valid = new HashSet<CellCoord>();
            var area = new HashSet<CellCoord>();
            var path = new HashSet<CellCoord>();
            var telegraphs = new HashSet<CellCoord>();
            var reachable = new Dictionary<CellCoord, int>();
            bool isAbility = false;
            bool isValidAlly = false;
            CellCoord active = CellCoord.None;
            int selected = this.Selected;
            CharacterSnapshot selectedSnapshot = selected > 0 ? this.Snapshot(selected) : null;
            if (selectedSnapshot != null && this.Characters.TryGetValue(selected, out Character selectedCharacter) && !this.IsPlayerLocked)
            {
                active = selectedSnapshot.Cell;
                Ability spec = this.Actions.Spec(selected, this.Pending >= 0 ? this.Pending : this.HoverAction);
                if (spec != null)
                {
                    isAbility = true;
                    this.Grid.Cells(selectedCharacter, spec, range, valid);
                    isValidAlly = spec.Target == TargetKind.Ally || spec.Target == TargetKind.Cell;
                    if (spec.Target == TargetKind.Self && spec.AreaRadius > 0)
                    {
                        Square.Area(selectedSnapshot.Cell, spec.AreaRadius, area);
                    }
                    else if (spec.AreaShape == AreaShape.Line && valid.Contains(this.Hover))
                    {
                        foreach (CellCoord cell in Square.Line(selectedSnapshot.Cell, this.Hover))
                        {
                            area.Add(cell);
                        }
                    }
                    else if (spec.AreaRadius > 0 && valid.Contains(this.Hover))
                    {
                        Square.Area(this.Hover, spec.AreaRadius, area);
                    }
                }
                else
                {
                    reachable = this.Grid.Reachable(selected);
                    if (reachable.TryGetValue(this.Hover, out int steps) && steps > 0)
                    {
                        foreach (CellCoord cell in this.Grid.PathCells(selected, this.Hover))
                        {
                            path.Add(cell);
                        }
                    }
                }
            }
            else
            {
                CharacterSnapshot actingSnapshot = this.Snapshot(this.ActingUid);
                if (actingSnapshot != null)
                {
                    active = actingSnapshot.Cell;
                }
            }

            if (this.Actions != null)
            {
                foreach (Telegraph telegraph in this.Actions.telegraphs)
                {
                    Square.Area(telegraph.cell, telegraph.radius, telegraphs);
                }
            }

            var rocks = new List<CellCoord>();
            if (this.Encounter.Rocks != null)
            {
                rocks.AddRange(this.Encounter.Rocks);
            }

            return new CombatBoardSnapshot(
                this.Encounter.Width,
                this.Encounter.Height,
                rocks,
                this.Selected,
                this.Pending,
                this.HoverAction,
                this.Hover,
                this.ActingUid,
                this.CurrentSide,
                this.Round,
                this.IsPlayerLocked,
                active,
                isAbility,
                isValidAlly,
                reachable,
                path,
                range,
                valid,
                area,
                telegraphs);
        }

        public bool CanHoverGround(CellCoord hover)
        {
            if (!this.InBounds(hover) || this.Selected <= 0)
            {
                return false;
            }

            if (this.Pending >= 0)
            {
                Ability spec = this.Actions.Spec(this.Selected, this.Pending);
                if (spec == null)
                {
                    return false;
                }

                Character selected = this.Characters[this.Selected];
                return (spec.Target == TargetKind.Cell || spec.Target == TargetKind.Area)
                    && this.Grid.ReasonFrom(selected, spec, selected.Cell, hover) == "";
            }

            Dictionary<CellCoord, int> reach = this.CanAct(this.Selected) && !this.IsPlayerLocked
                ? this.Grid.Reachable(this.Selected)
                : new Dictionary<CellCoord, int>();
            return reach.TryGetValue(hover, out int steps) && steps > 0;
        }

        private int PredictHeal(int uid, int index, int targetUid)
        {
            Ability spec = this.Actions.Spec(uid, index);
            Character character = this.Characters[uid];
            int heal = 0;
            foreach (IEffectTemplate effect in spec.Effects)
            {
                if (effect.Kind != EffectKind.Heal)
                {
                    continue;
                }

                heal += effect.Max + character.StatOf(effect.Stat) / 2;
            }

            int casts = spec.Casts < 1 ? 1 : spec.Casts;
            heal *= casts;
            if (heal <= 0)
            {
                return 0;
            }

            Character target = this.Characters[targetUid];
            return CombatMath.Min(heal, target.MaxHealth - target.Health);
        }
    }
}
