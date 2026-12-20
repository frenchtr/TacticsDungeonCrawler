using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.AI;
using Tactics.Runtime.Domain.Loadouts;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Turns;
using UnityEngine;
using Grid = Tactics.Runtime.Domain.Combat.Grid;

namespace Tactics.Runtime.Application.Combat
{
    public class CombatSession
    {
        public IEncounterTemplate Encounter { get; }
        public CombatRules Rules { get; }
        public float EnemyStepDelay { get; }
        public GameCatalog Catalog { get; }
        public PartyOrbLoadout OrbLoadout { get; }
        public Party Party { get; }
        public Grid Grid { get; private set; }
        public ActionSystem Actions { get; private set; }
        public TurnFlow Turns { get; private set; }
        public EnemyTurn Ai { get; private set; }
        public readonly Dictionary<int, Character> Characters = new Dictionary<int, Character>();
        public readonly List<int> PartyMemberUids = new List<int>();
        public readonly List<int> EnemyUids = new List<int>();

        public int Selected;
        public int Pending = -1;
        public int HoverAction = -1;
        public CellCoord Hover = CellCoord.None;
        public bool isOver;
        public bool isReady;
        public bool isWalking;
        public bool isResolving;
        public bool IsBusy => this.isWalking || this.isResolving;
        public bool IsPlayerLocked => this.IsBusy;

        public string Banner = "";
        public string FlashText = "";
        public float FlashUntil;
        public string ResultTitle;
        public string ResultBody;
        public readonly List<string> LogLines = new List<string>();

        public event Action<MoveResult> Moved;
        public event Action<AbilityResult> AbilityUsed;
        public event Action<FloatCue> Floated;
        public event Action<int> CharacterDefeated;

        private bool isPlayerPhaseOpen;
        private readonly CombatRandom random;
        private readonly CellCoord[] bakedCells;
        private readonly CellCoord[] bakedObstacles;
        private readonly CellCoord[] bakedDifficultTerrainCells;

        public CombatSession(IEncounterTemplate encounter, CombatRules rules, float enemyStepDelay, GameCatalog catalog, CombatRandom random)
            : this(encounter, rules, enemyStepDelay, catalog, random, null)
        {
        }

        public CombatSession(IEncounterTemplate encounter, CombatRules rules, float enemyStepDelay, GameCatalog catalog, CombatRandom random, PartyOrbLoadout orbLoadout)
            : this(encounter, rules, enemyStepDelay, catalog, random, orbLoadout, null)
        {
        }

        public CombatSession(IEncounterTemplate encounter, CombatRules rules, float enemyStepDelay, GameCatalog catalog, CombatRandom random, PartyOrbLoadout orbLoadout, Party partyLoadout)
            : this(encounter, rules, enemyStepDelay, catalog, random, orbLoadout, partyLoadout, null)
        {
        }

        public CombatSession(IEncounterTemplate encounter, CombatRules rules, float enemyStepDelay, GameCatalog catalog, CombatRandom random, PartyOrbLoadout orbLoadout, Party partyLoadout, CellCoord[] bakedCells)
            : this(encounter, rules, enemyStepDelay, catalog, random, orbLoadout, partyLoadout, bakedCells, null, null)
        {
        }

        public CombatSession(IEncounterTemplate encounter, CombatRules rules, float enemyStepDelay, GameCatalog catalog, CombatRandom random, PartyOrbLoadout orbLoadout, Party partyLoadout, CellCoord[] bakedCells, CellCoord[] bakedObstacles)
            : this(encounter, rules, enemyStepDelay, catalog, random, orbLoadout, partyLoadout, bakedCells, bakedObstacles, null)
        {
        }

        public CombatSession(IEncounterTemplate encounter, CombatRules rules, float enemyStepDelay, GameCatalog catalog, CombatRandom random, PartyOrbLoadout orbLoadout, Party partyLoadout, CellCoord[] bakedCells, CellCoord[] bakedObstacles, CellCoord[] bakedDifficultTerrainCells)
        {
            this.Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            if (encounter == null)
            {
                throw new ArgumentNullException(nameof(encounter));
            }

            this.Encounter = encounter;
            IEncounterTemplate enc = encounter;
            this.Rules = rules ?? new CombatRules();
            this.EnemyStepDelay = enemyStepDelay;
            this.Party = partyLoadout;
            this.bakedCells = bakedCells;
            this.bakedObstacles = bakedObstacles;
            this.bakedDifficultTerrainCells = bakedDifficultTerrainCells;
            if (enc.Loadouts)
            {
                this.Party = partyLoadout ?? Party.CreateSandbox(this.Catalog);
                this.OrbLoadout = this.Party.Orbs;
            }
            else if (enc.Orbs)
            {
                this.OrbLoadout = orbLoadout ?? PartyOrbLoadout.CreateSandbox(this.Catalog);
            }
        }

        public void Build()
        {
            bool loadedSpaceGrid = this.bakedCells != null && this.bakedCells.Length > 0;
            if (loadedSpaceGrid)
            {
                this.Grid = new Grid(this.bakedCells, this.Encounter.Radius, this.Rules, this.Characters, this.bakedDifficultTerrainCells);
                if (this.bakedObstacles != null)
                {
                    foreach (var obstacle in this.bakedObstacles)
                    {
                        this.Grid.AddObstacle(obstacle);
                    }
                }
            }
            else
            {
                this.Grid = new Grid(this.Encounter.Radius, this.Rules, this.Characters);
                foreach (var obstacle in this.Encounter.Rocks)
                {
                    this.Grid.AddObstacle(obstacle);
                }
            }

            this.Actions = new ActionSystem(this.Grid, this.Rules, this.Encounter, this.Characters, this.Catalog, this.random);
            this.Actions.busyCheck = () => this.IsBusy;
            this.Actions.onDefeated = this.OnDefeated;
            this.Turns = new TurnFlow(this.Encounter, this.Characters);
            this.Turns.log = this.Log;
            this.Turns.onDefeated = this.OnDefeated;
            var planner = new EnemyPlanner(this.Grid, this.Actions, this.Characters);
            this.Ai = new EnemyTurn(this, planner, this.Actions, this.Characters);

            int uid = 0;
            foreach (var h in this.Encounter.PartyMembers)
            {
                uid++;
                var character = this.Spawn("party", h.Character, SpawnCell(h), uid);
                if (this.Party != null)
                {
                    character.ApplyLoadout(this.Party.Evaluate(h.Character), this.Rules);
                    character.ReplaceAbilities(this.Party.LoadoutAbilities(h.Character));
                }
                else if (this.OrbLoadout != null)
                {
                    character.AppendAbilities(this.OrbLoadout.LoadoutAbilities(h.Character));
                }

                this.PartyMemberUids.Add(uid);
                this.Characters[uid] = character;
            }

            foreach (var e in this.Encounter.Enemies)
            {
                uid++;
                var character = this.Spawn("enemy", e.Character, SpawnCell(e), uid);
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
                this.ValidateSpawnCell(c);
                this.Grid.Register(c);
                this.Turns.Register(c);
            }
        }

        private static CellCoord SpawnCell(IEncounterSpawn spawn)
        {
            return new CellCoord(spawn.X, spawn.Z, spawn.Layer);
        }

        private void ValidateSpawnCell(Character character)
        {
            if (!this.Grid.InBounds(character.Cell))
            {
                throw new InvalidOperationException($"Encounter start failed: Character '{character.DisplayName}' names missing Cell {character.Cell}.");
            }

            if (this.Grid.IsObstacle(character.Cell) || this.Grid.Occupant(character.Cell) > 0)
            {
                throw new InvalidOperationException($"Encounter start failed: Character '{character.DisplayName}' names occupied Cell {character.Cell}.");
            }
        }

        private Character Spawn(string side, ICharacterTemplate template, CellCoord cell, int uid)
        {
            if (template == null)
            {
                throw new ArgumentException("Encounter spawn is missing a Character template.");
            }

            return template.Create(new CharacterSpawn(uid, side, cell, this.Rules, this.Encounter, this.random, this.Catalog));
        }

        public CharacterSnapshot Snapshot(int uid)
        {
            if (!this.Characters.TryGetValue(uid, out var character) || character == null)
            {
                return null;
            }

            return character.CreateSnapshot();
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
            this.LogLines.Add(s);
            if (this.LogLines.Count > 16)
            {
                this.LogLines.RemoveAt(0);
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
            var passives = new PassiveResolver();
            var effects = new EffectResolver(this.Encounter, this.Catalog, this.random);
            foreach (int heroUid in this.PartyMemberUids)
            {
                passives.OnEncounterEnd(this.Characters[heroUid], effects);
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
                if (this.Party != null)
                {
                    this.Party.ClearInventory();
                }
            }

            return true;
        }

        public void Select(int uid)
        {
            if (!this.Turns.CanAct(uid))
            {
                return;
            }

            this.Selected = uid;
            this.Pending = -1;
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
        }

        public void OnEnemyTurnStarted(int n)
        {
            this.Selected = 0;
            this.Pending = -1;
            this.SetBanner("<color=#E57A6A>Enemy Initiative Group</color>" + (n > 1 ? $"  -  {n} Characters act in Initiative order" : ""));
        }

        public void FinishWalk()
        {
            this.isWalking = false;
        }

        public void FinishResolve()
        {
            this.isResolving = false;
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
            CompatibilityResult check = this.CheckConsumable(uid, item);
            if (!check.IsCompatible)
            {
                this.Flash(check.Reason);
                return check;
            }

            Character character = this.Characters[uid];
            if (!character.SpendAP(item.UseActionPoints))
            {
                CompatibilityResult rejected = CompatibilityResult.Incompatible(character.DisplayName + " needs " + item.UseActionPoints + " Action Points.");
                this.Flash(rejected.Reason);
                return rejected;
            }

            var resolver = new EffectResolver(this.Encounter, this.Catalog, this.random, new PassiveResolver(), this.Grid);
            EffectContext context = EffectContext.ForCharacter(
                character,
                character,
                item,
                EffectTrigger.OnItemUse,
                1f,
                null,
                character.Cell,
                false,
                this.Grid,
                0,
                item.Name,
                null);
            resolver.ApplyEffects(item.UseEffects, context);
            CompatibilityResult spent = this.Party.TryUseItem(item);
            this.DrainAllFloats();
            this.Log($"{character.Tag} uses {item.Name}.");
            this.AfterPlayerAction(uid);
            return spent;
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
            this.isResolving = true;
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
            this.AbilityUsed?.Invoke(result);
            return result;
        }

        public void ChooseAbility(int i)
        {
            if (this.isOver || this.IsPlayerLocked || !this.Turns.CanAct(this.Selected))
            {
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
                this.Flash(r);
                return;
            }

            if (sp.Target == TargetKind.Self)
            {
                int uid = this.Selected;
                if (this.TryAbility(uid, i, this.Characters[uid].Cell).isOk)
                {
                    this.pendingPlayerUid = uid;
                }

                return;
            }

            this.Pending = this.Pending == i ? -1 : i;
        }

        private int pendingPlayerUid;

        public int ConsumePendingPlayerUid()
        {
            int uid = this.pendingPlayerUid;
            this.pendingPlayerUid = 0;
            return uid;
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
                this.Flash("Wait for the Party Initiative Group");
            }
            else if (!this.Characters[uid].IsAlive)
            {
                this.Flash($"{this.Characters[uid].DisplayName} is killed");
            }
            else
            {
                this.Flash($"{this.Characters[uid].DisplayName} has already ended the turn");
            }
        }

        public void EndTurn()
        {
            if (this.isOver || this.IsPlayerLocked || !this.Turns.CanAct(this.Selected))
            {
                return;
            }

            var c = this.Characters[this.Selected];
            this.Log($"{c.Tag} ends the turn" + (c.Ap > 0 ? $" ({c.Ap} AP unused)" : "") + ".");
            this.Pending = -1;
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
                    this.Flash(r);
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
                    this.Flash($"Choose an attack first (1-{this.Actions.Count(uid)})");
                }

                return 0;
            }

            var m = this.Actions.CanMove(uid, this.Hover);
            if (m != "")
            {
                this.Flash(m);
                return 0;
            }

            if (this.TryMove(uid, this.Hover).isOk)
            {
                return uid;
            }

            return 0;
        }
    }
}
