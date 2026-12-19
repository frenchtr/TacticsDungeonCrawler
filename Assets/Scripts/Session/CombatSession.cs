using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Tactics.AI;
using Tactics.Combat;
using Tactics.Data;
using Tactics.Turns;
using UnityEngine;

namespace Tactics.Session
{
    public class CombatSession
    {
        public string EncounterId { get; }
        public EncounterDef Encounter { get; }
        public CombatRules Rules { get; }
        public float EnemyStepDelay { get; }
        public GridBoard Board { get; private set; }
        public ActionSystem Actions { get; private set; }
        public TurnFlow Turns { get; private set; }
        public EnemyAI Ai { get; private set; }
        public readonly Dictionary<int, UnitState> Units = new Dictionary<int, UnitState>();
        public readonly List<int> HeroUids = new List<int>();
        public readonly List<int> EnemyUids = new List<int>();

        public int Selected;
        public int Pending = -1;
        public int HoverAction = -1;
        public Vector2Int Hover = new Vector2Int(-1, -1);
        public bool Over;
        public bool Ready;
        public bool Walking;
        public bool Resolving;
        public bool IsBusy => Walking || Resolving;
        public bool PlayerLocked => IsBusy;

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

        bool playerPhaseOpen;

        public CombatSession(string encounterId, CombatRules rules, float enemyStepDelay)
        {
            EncounterId = encounterId;
            if (!GameCatalog.Encounters.TryGetValue(encounterId, out var enc))
                throw new ArgumentException("Unknown encounter: " + encounterId);
            Encounter = enc;
            Rules = rules ?? new CombatRules();
            EnemyStepDelay = enemyStepDelay;
        }

        public void Build()
        {
            Board = new GridBoard(Encounter.w, Encounter.h, Rules, Units);
            foreach (var r in Encounter.rocks) Board.AddRock(r);

            Actions = new ActionSystem(Board, Rules, Encounter, Units);
            Actions.busyCheck = () => IsBusy;
            Actions.onDefeated = OnDefeated;
            Turns = new TurnFlow(Encounter, Units);
            Turns.log = Log;
            Turns.onDefeated = OnDefeated;
            Ai = new EnemyAI(this, Board, Actions, Units);

            int uid = 0;
            foreach (var h in Encounter.heroes)
            {
                uid++;
                var unit = Spawn("hero", h.id, new Vector2Int(h.x, h.z), uid);
                HeroUids.Add(uid);
                Units[uid] = unit;
            }
            foreach (var e in Encounter.enemies)
            {
                uid++;
                var unit = Spawn("enemy", e.id, new Vector2Int(e.x, e.z), uid);
                EnemyUids.Add(uid);
                Units[uid] = unit;
            }

            var counts = EnemyUids.GroupBy(u => Units[u].displayName).ToDictionary(g => g.Key, g => g.Count());
            var seen = new Dictionary<string, int>();
            foreach (var u in EnemyUids)
            {
                var n = Units[u].displayName;
                if (counts[n] < 2) continue;
                seen.TryGetValue(n, out int s);
                seen[n] = ++s;
                Units[u].displayName = n + " " + (char)('A' + s - 1);
            }

            foreach (var c in Units.Values.OrderBy(c => c.uid))
            {
                Board.Register(c);
                Turns.Register(c);
            }
        }

        UnitState Spawn(string team, string defId, Vector2Int cell, int uid)
        {
            var unit = new UnitState();
            unit.Init(uid, team, defId, cell, Rules, Encounter);
            return unit;
        }

        public IEnumerator RunFight()
        {
            yield return new WaitForSeconds(0.15f);
            Log($"<b>{Encounter.type}: {Encounter.name}</b>  ({HeroUids.Count} vs {EnemyUids.Count})");
            Ready = true;
            Turns.Begin();
            int lastRound = Turns.Round;
            while (!Over && Turns.Running)
            {
                var entry = Turns.Advance();
                if (entry == null) yield break;
                if (Turns.Round != lastRound)
                {
                    lastRound = Turns.Round;
                    Log($"<color=#B8B0A0>--- Round {Turns.Round} ---</color>");
                }
                if (entry.side == "hero")
                {
                    StartPlayerTurn(entry);
                    if (Over) yield break;
                    if (!playerPhaseOpen) continue;
                    while (playerPhaseOpen && !Over) yield return null;
                }
                else yield return EnemyPhase(entry);
            }
        }

        void StartPlayerTurn(TurnEntry e)
        {
            foreach (var u in Turns.AliveUnits(e))
            {
                if (Turns.BeginTurnOf(u))
                {
                    DrainFloats(u);
                    if (Units[u].stunnedNow)
                    {
                        Units[u].done = true;
                        Log($"{Units[u].displayName} is stunned and loses the turn.");
                    }
                }
                else DrainFloats(u);
            }
            if (CheckEnd()) return;
            if (Turns.CanActNow().Count == 0)
            {
                playerPhaseOpen = false;
                return;
            }
            playerPhaseOpen = true;
            OnPlayerTurn();
        }

        IEnumerator EnemyPhase(TurnEntry e)
        {
            var alive = Turns.AliveUnits(e);
            OnEnemyTurnStarted(alive.Count);
            yield return new WaitForSeconds(0.35f);
            foreach (var u in alive)
            {
                if (!Turns.Running) yield break;
                if (!Units[u].alive) continue;
                Turns.ActingUid = u;
                if (Turns.BeginTurnOf(u))
                {
                    DrainFloats(u);
                    yield return Ai.TakeTurn(u);
                }
                else DrainFloats(u);
                if (CheckEnd())
                {
                    Turns.ActingUid = 0;
                    yield break;
                }
                yield return new WaitForSeconds(0.15f);
            }
            Turns.ActingUid = 0;
        }

        public void Log(string s)
        {
            LogLines.Add(s);
            if (LogLines.Count > 16) LogLines.RemoveAt(0);
        }

        public void SetBanner(string s) => Banner = s;

        public void Flash(string s)
        {
            FlashText = s;
            FlashUntil = Time.time + 2f;
        }

        void DrainFloats(int uid)
        {
            if (!Units.TryGetValue(uid, out var c)) return;
            foreach (var cue in c.DrainFloats()) Floated?.Invoke(cue);
        }

        void DrainAllFloats()
        {
            foreach (var uid in Units.Keys.ToList()) DrainFloats(uid);
        }

        public void OnDefeated(int uid)
        {
            Board.Remove(uid);
            Actions.ClearTelegraphs(uid);
            if (Selected == uid)
            {
                Selected = 0;
                Pending = -1;
            }
            UnitDefeated?.Invoke(uid);
        }

        public bool CheckEnd()
        {
            if (Over) return true;
            int h = HeroUids.Count(u => Units[u].alive);
            int e = EnemyUids.Count(u => Units[u].alive);
            if (h > 0 && e > 0) return false;
            Over = true;
            playerPhaseOpen = false;
            Turns.Stop();
            Selected = 0;
            Pending = -1;
            if (e == 0)
            {
                ResultTitle = "Victory";
                ResultBody = $"The {Encounter.name} are defeated in {Turns.Round} rounds.\nSurvivors: " +
                             string.Join(", ", HeroUids.Where(u => Units[u].alive).Select(u => Units[u].displayName));
            }
            else
            {
                ResultTitle = "Defeat";
                ResultBody = $"Your party fell to the {Encounter.name} in round {Turns.Round}.";
            }
            return true;
        }

        public void Select(int uid)
        {
            if (!Turns.CanAct(uid)) return;
            Selected = uid;
            Pending = -1;
            var c = Units[uid];
            var others = Turns.CanActNow().Where(u => u != uid).Select(u => Units[u].displayName).ToList();
            var msg = $"<color=#5CC8E8>Player phase</color>   {c.Tag} - {c.ap} AP";
            if (c.rootedNow) msg += "  <color=#7FD3F2>(rooted)</color>";
            if (others.Count > 0)
                msg += $"   <size=13><color=#B8B0A0>{string.Join(", ", others)} can also act (Tab or click)</color></size>";
            if (c.ap <= 0) msg += "   <color=#FFD54A>Out of AP - End Turn (Space)</color>";
            SetBanner(msg);
        }

        public void OnPlayerTurn()
        {
            var list = Turns.CanActNow();
            if (list.Count == 0) return;
            Select(Turns.CanAct(Selected) ? Selected : list[0]);
        }

        public void OnEnemyTurnStarted(int n)
        {
            Selected = 0;
            Pending = -1;
            SetBanner("<color=#E57A6A>Enemy phase</color>" + (n > 1 ? $"  -  {n} enemies act in initiative order" : ""));
        }

        public void FinishWalk() => Walking = false;
        public void FinishResolve() => Resolving = false;

        public void AfterPlayerAction(int uid)
        {
            if (CheckEnd()) return;
            if (Turns.CanAct(uid)) Select(uid);
            else OnPlayerTurn();
        }

        public MoveResult TryMove(int uid, Vector2Int t)
        {
            var result = Actions.PerformMove(uid, t);
            if (!result.ok) return result;
            Walking = true;
            Log($"{Units[uid].Tag} moves.");
            Moved?.Invoke(result);
            return result;
        }

        public AbilityResult TryAbility(int uid, int i, Vector2Int t)
        {
            var result = Actions.Perform(uid, i, t);
            if (!result.ok) return result;
            foreach (var line in result.logs) Log(line);
            if (!string.IsNullOrEmpty(result.banner)) SetBanner(result.banner);
            DrainAllFloats();
            Resolving = true;
            AbilityUsed?.Invoke(result);
            return result;
        }

        public AbilityResult ResolveTelegraph(int uid)
        {
            var result = Actions.ResolveTelegraph(uid);
            if (!result.ok) return result;
            foreach (var line in result.logs) Log(line);
            if (!string.IsNullOrEmpty(result.banner)) SetBanner(result.banner);
            DrainAllFloats();
            Resolving = true;
            AbilityUsed?.Invoke(result);
            return result;
        }

        public void ChooseAbility(int i)
        {
            if (Over || PlayerLocked || !Turns.CanAct(Selected)) return;
            var sp = Actions.Spec(Selected, i);
            if (sp == null) return;
            var r = Actions.Check(Selected, i);
            if (r != "")
            {
                Flash(r);
                return;
            }
            if (sp.target == TargetKind.Self)
            {
                int uid = Selected;
                if (TryAbility(uid, i, Units[uid].cell).ok) pendingPlayerUid = uid;
                return;
            }
            Pending = Pending == i ? -1 : i;
        }

        int pendingPlayerUid;

        public int ConsumePendingPlayerUid()
        {
            int uid = pendingPlayerUid;
            pendingPlayerUid = 0;
            return uid;
        }

        public void PartyClicked(int index)
        {
            if (index < 0 || index >= HeroUids.Count || Over || PlayerLocked) return;
            int uid = HeroUids[index];
            if (Turns.CanAct(uid)) Select(uid);
            else if (Turns.CurrentSide != "hero") Flash("Wait for the player phase");
            else if (!Units[uid].alive) Flash($"{Units[uid].displayName} has fallen");
            else Flash($"{Units[uid].displayName} has already ended the turn");
        }

        public void EndTurn()
        {
            if (Over || PlayerLocked || !Turns.CanAct(Selected)) return;
            var c = Units[Selected];
            Log($"{c.Tag} ends the turn" + (c.ap > 0 ? $" ({c.ap} AP unused)" : "") + ".");
            Pending = -1;
            Turns.EndTurn(Selected);
            if (Turns.CanActNow().Count == 0) playerPhaseOpen = false;
            else if (Turns.CurrentSide == "hero" && !Over) OnPlayerTurn();
        }

        public void Cancel()
        {
            if (Pending >= 0) Pending = -1;
        }

        public void NextHero()
        {
            var list = Turns.CanActNow();
            if (list.Count > 1) Select(list[(list.IndexOf(Selected) + 1) % list.Count]);
        }

        public int ConfirmWorld()
        {
            if (!Board.InBounds(Hover)) return 0;
            int uid = Selected;
            if (Pending >= 0)
            {
                var r = Actions.CheckTarget(uid, Pending, Hover);
                if (r != "")
                {
                    Flash(r);
                    return 0;
                }
                int i = Pending;
                Pending = -1;
                if (TryAbility(uid, i, Hover).ok) return uid;
                return 0;
            }
            int o = Board.Occupant(Hover);
            if (o > 0)
            {
                if (o != uid && Turns.CanAct(o)) Select(o);
                else if (Units.TryGetValue(uid, out var sel) && Units[o].team != sel.team)
                    Flash($"Choose an attack first (1-{Actions.Count(uid)})");
                return 0;
            }
            var m = Actions.CanMove(uid, Hover);
            if (m != "")
            {
                Flash(m);
                return 0;
            }
            if (TryMove(uid, Hover).ok) return uid;
            return 0;
        }
    }
}
