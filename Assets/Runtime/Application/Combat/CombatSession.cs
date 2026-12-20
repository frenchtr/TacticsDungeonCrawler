using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Tactics.Runtime.Domain.AI;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Builds;
using Tactics.Runtime.Domain.Entities;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Snapshots;
using Tactics.Runtime.Domain.Templates;
using Tactics.Runtime.Domain.Turns;
using UnityEngine;

namespace Tactics.Runtime.Application.Combat
{
    public class CombatSession
    {
        public string EncounterId { get; }
        public EncounterDef Encounter { get; }
        public CombatRules Rules { get; }
        public float EnemyStepDelay { get; }
        public GameCatalog Catalog { get; }
        public PartyOrbLoadout OrbLoadout { get; }
        public PartyLoadout PartyLoadout { get; }
        public GridBoard Board { get; private set; }
        public ActionSystem Actions { get; private set; }
        public TurnFlow Turns { get; private set; }
        public EnemyTurn Ai { get; private set; }
        public readonly Dictionary<int, UnitState> Units = new Dictionary<int, UnitState>();
        public readonly Dictionary<int, Actor> Actors = new Dictionary<int, Actor>();
        public readonly List<int> HeroUids = new List<int>();
        public readonly List<int> EnemyUids = new List<int>();

        public int Selected;
        public int Pending = -1;
        public int HoverAction = -1;
        public HexCoord Hover = HexCoord.None;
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
        public event Action<int> UnitDefeated;

        private bool isPlayerPhaseOpen;
        private readonly CombatRandom random;

        public CombatSession(string encounterId, CombatRules rules, float enemyStepDelay)
            : this(encounterId, rules, enemyStepDelay, new GameCatalog(), new CombatRandom(UnityEngine.Random.Range), null)
        {
        }

        public CombatSession(string encounterId, CombatRules rules, float enemyStepDelay, GameCatalog catalog, CombatRandom random)
            : this(encounterId, rules, enemyStepDelay, catalog, random, null)
        {
        }

        public CombatSession(string encounterId, CombatRules rules, float enemyStepDelay, GameCatalog catalog, CombatRandom random, PartyOrbLoadout orbLoadout)
            : this(encounterId, rules, enemyStepDelay, catalog, random, orbLoadout, null)
        {
        }

        public CombatSession(string encounterId, CombatRules rules, float enemyStepDelay, GameCatalog catalog, CombatRandom random, PartyOrbLoadout orbLoadout, PartyLoadout partyLoadout)
        {
            this.EncounterId = encounterId;
            this.Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            if (!this.Catalog.Encounters.TryGetValue(encounterId, out var enc))
            {
                throw new ArgumentException("Unknown encounter: " + encounterId);
            }

            this.Encounter = enc;
            this.Rules = rules ?? new CombatRules();
            this.EnemyStepDelay = enemyStepDelay;
            this.PartyLoadout = partyLoadout;
            if (enc.builds)
            {
                this.PartyLoadout = partyLoadout ?? PartyLoadout.CreateSandbox(this.Catalog);
                this.OrbLoadout = this.PartyLoadout.Orbs;
            }
            else if (enc.orbs)
            {
                this.OrbLoadout = orbLoadout ?? PartyOrbLoadout.CreateSandbox(this.Catalog);
            }
        }

        public void Build()
        {
            this.Board = new GridBoard(this.Encounter.radius, this.Rules, this.Units);
            foreach (var r in this.Encounter.rocks)
            {
                this.Board.AddRock(r);
            }

            this.Actions = new ActionSystem(this.Board, this.Rules, this.Encounter, this.Units, this.Catalog, this.random);
            this.Actions.busyCheck = () => this.IsBusy;
            this.Actions.onDefeated = this.OnDefeated;
            this.Turns = new TurnFlow(this.Encounter, this.Units);
            this.Turns.log = this.Log;
            this.Turns.onDefeated = this.OnDefeated;
            var planner = new EnemyPlanner(this.Board, this.Actions, this.Units);
            this.Ai = new EnemyTurn(this, planner, this.Actions, this.Units);

            EncounterDefinition encounterDefinition = this.ResolveEncounterDefinition();
            int uid = 0;
            foreach (var h in encounterDefinition.Heroes)
            {
                uid++;
                var unit = this.Spawn("hero", h.ActorId, new HexCoord(h.X, h.Z), uid);
                if (this.PartyLoadout != null)
                {
                    unit.ApplyBuild(this.PartyLoadout.Evaluate(h.ActorId), this.Rules);
                    unit.ReplaceAbilities(this.PartyLoadout.BuildAbilities(h.ActorId));
                }
                else if (this.OrbLoadout != null)
                {
                    unit.AppendAbilities(this.OrbLoadout.BuildAbilities(h.ActorId));
                }

                this.HeroUids.Add(uid);
                this.Units[uid] = unit;
                this.Actors[uid] = unit.Runtime;
            }

            foreach (var e in encounterDefinition.Enemies)
            {
                uid++;
                var unit = this.Spawn("enemy", e.ActorId, new HexCoord(e.X, e.Z), uid);
                this.EnemyUids.Add(uid);
                this.Units[uid] = unit;
                this.Actors[uid] = unit.Runtime;
            }

            var counts = this.EnemyUids.GroupBy(u => this.Units[u].displayName).ToDictionary(g => g.Key, g => g.Count());
            var seen = new Dictionary<string, int>();
            foreach (var u in this.EnemyUids)
            {
                var n = this.Units[u].displayName;
                if (counts[n] < 2)
                {
                    continue;
                }

                seen.TryGetValue(n, out int s);
                seen[n] = ++s;
                this.Units[u].displayName = n + " " + (char)('A' + s - 1);
            }

            foreach (var c in this.Units.Values.OrderBy(c => c.uid))
            {
                this.Board.Register(c);
                this.Turns.Register(c);
            }
        }

        private EncounterDefinition ResolveEncounterDefinition()
        {
            if (this.Catalog.EncounterTemplates.TryGetValue(this.EncounterId, out IEncounterTemplate template))
            {
                return template.Definition;
            }

            return EncounterDefinition.FromDef(this.EncounterId, this.Encounter);
        }

        private UnitState Spawn(string team, string defId, HexCoord cell, int uid)
        {
            var unit = new UnitState();
            unit.Init(uid, team, defId, cell, this.Rules, this.Encounter, this.Catalog, this.random);
            return unit;
        }

        public ActorSnapshot Snapshot(int uid)
        {
            if (!this.Units.TryGetValue(uid, out var unit) || unit == null)
            {
                return null;
            }

            return unit.CreateSnapshot();
        }

        public IEnumerator RunFight()
        {
            yield return new WaitForSeconds(0.15f);
            this.Log($"<b>{this.Encounter.type}: {this.Encounter.name}</b>  ({this.HeroUids.Count} vs {this.EnemyUids.Count})");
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

                if (entry.side == "hero")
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
            foreach (var u in this.Turns.AliveUnits(e))
            {
                if (this.Turns.BeginTurnOf(u))
                {
                    this.DrainFloats(u);
                    if (this.Units[u].isStunnedNow)
                    {
                        this.Units[u].isDone = true;
                        this.Log($"{this.Units[u].displayName} is stunned and loses the turn.");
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
            var alive = this.Turns.AliveUnits(e);
            this.OnEnemyTurnStarted(alive.Count);
            yield return new WaitForSeconds(0.35f);
            foreach (var u in alive)
            {
                if (!this.Turns.IsRunning)
                {
                    yield break;
                }

                if (!this.Units[u].isAlive)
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
            if (!this.Units.TryGetValue(uid, out var c))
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
            foreach (var uid in this.Units.Keys.ToList())
            {
                this.DrainFloats(uid);
            }
        }

        public void OnDefeated(int uid)
        {
            this.Board.Remove(uid);
            this.Actions.ClearTelegraphs(uid);
            if (this.Selected == uid)
            {
                this.Selected = 0;
                this.Pending = -1;
            }

            this.UnitDefeated?.Invoke(uid);
        }

        public bool CheckEnd()
        {
            if (this.isOver)
            {
                return true;
            }

            int h = this.HeroUids.Count(u => this.Units[u].isAlive);
            int e = this.EnemyUids.Count(u => this.Units[u].isAlive);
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
            foreach (int heroUid in this.HeroUids)
            {
                passives.OnEncounterEnd(this.Units[heroUid], effects);
                this.DrainFloats(heroUid);
            }
            if (e == 0)
            {
                this.ResultTitle = "Victory";
                this.ResultBody = $"The {this.Encounter.name} are defeated in {this.Turns.Round} rounds.\nSurvivors: " +
                             string.Join(", ", this.HeroUids.Where(u => this.Units[u].isAlive).Select(u => this.Units[u].displayName));
            }
            else
            {
                this.ResultTitle = "Defeat";
                this.ResultBody = $"Your party fell to the {this.Encounter.name} in round {this.Turns.Round}.";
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
            var c = this.Units[uid];
            var others = this.Turns.CanActNow().Where(u => u != uid).Select(u => this.Units[u].displayName).ToList();
            var msg = $"<color=#5CC8E8>Player phase</color>   {c.Tag} - {c.ap} AP";
            if (c.isRootedNow)
            {
                msg += "  <color=#7FD3F2>(rooted)</color>";
            }

            if (others.Count > 0)
            {
                msg += $"   <size=13><color=#B8B0A0>{string.Join(", ", others)} can also act (Tab or click)</color></size>";
            }

            if (c.ap <= 0)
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
            this.SetBanner("<color=#E57A6A>Enemy phase</color>" + (n > 1 ? $"  -  {n} enemies act in initiative order" : ""));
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

        public MoveResult TryMove(int uid, HexCoord t)
        {
            var result = this.Actions.PerformMove(uid, t);
            if (!result.isOk)
            {
                return result;
            }

            this.isWalking = true;
            this.Log($"{this.Units[uid].Tag} moves.");
            this.Moved?.Invoke(result);
            return result;
        }

        public AbilityResult TryAbility(int uid, int i, HexCoord t)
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

            if (sp.target == TargetKind.Self)
            {
                int uid = this.Selected;
                if (this.TryAbility(uid, i, this.Units[uid].cell).isOk)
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
            if (index < 0 || index >= this.HeroUids.Count || this.isOver || this.IsPlayerLocked)
            {
                return;
            }

            int uid = this.HeroUids[index];
            if (this.Turns.CanAct(uid))
            {
                this.Select(uid);
            }
            else if (this.Turns.CurrentSide != "hero")
            {
                this.Flash("Wait for the player phase");
            }
            else if (!this.Units[uid].isAlive)
            {
                this.Flash($"{this.Units[uid].displayName} has fallen");
            }
            else
            {
                this.Flash($"{this.Units[uid].displayName} has already ended the turn");
            }
        }

        public void EndTurn()
        {
            if (this.isOver || this.IsPlayerLocked || !this.Turns.CanAct(this.Selected))
            {
                return;
            }

            var c = this.Units[this.Selected];
            this.Log($"{c.Tag} ends the turn" + (c.ap > 0 ? $" ({c.ap} AP unused)" : "") + ".");
            this.Pending = -1;
            this.Turns.EndTurn(this.Selected);
            if (this.Turns.CanActNow().Count == 0)
            {
                this.isPlayerPhaseOpen = false;
            }
            else if (this.Turns.CurrentSide == "hero" && !this.isOver)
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

        public void NextHero()
        {
            var list = this.Turns.CanActNow();
            if (list.Count > 1)
            {
                this.Select(list[(list.IndexOf(this.Selected) + 1) % list.Count]);
            }
        }

        public int ConfirmWorld()
        {
            if (!this.Board.InBounds(this.Hover))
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

            int o = this.Board.Occupant(this.Hover);
            if (o > 0)
            {
                if (o != uid && this.Turns.CanAct(o))
                {
                    this.Select(o);
                }
                else if (this.Units.TryGetValue(uid, out var sel) && this.Units[o].team != sel.team)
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
