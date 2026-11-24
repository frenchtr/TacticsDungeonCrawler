using System.Collections.Generic;
using System.Linq;
using System.Text;
using TacticsDungeonCrawler.Domain.Catalog;
using TacticsDungeonCrawler.Domain.Encounter;
using TacticsDungeonCrawler.Domain.Run;
using TacticsDungeonCrawler.Domain.Shared;
using UnityEngine;
using CombatEncounter = TacticsDungeonCrawler.Domain.Encounter.Encounter;

namespace TacticsDungeonCrawler.Presentation
{
    /// <summary>
    /// Greybox Play Mode driver: Home stub → run spine → combat Debug UI.
    /// Attach to any GameObject in the scene and press Play.
    /// </summary>
    public sealed class GameSession : MonoBehaviour
    {
        [SerializeField] bool autoSmokeTestOnStart;

        Run _run;
        readonly StringBuilder _hud = new StringBuilder();
        string _status = "Home — press [Enter] to Start Run";
        Vector2 _scroll;
        CellCoord? _selectedCell;
        string _selectedAbilityId;

        public Run Run => _run;

        void Start()
        {
            if (autoSmokeTestOnStart)
                RunAutomatedSmoke();
        }

        void Update()
        {
            if (_run == null || _run.Status == RunStatus.NotStarted ||
                _run.Status == RunStatus.Won || _run.Status == RunStatus.Failed)
            {
                if (Input.GetKeyDown(KeyCode.Return))
                    BeginRun();
                return;
            }

            if (_run.ActiveEncounter != null && _run.ActiveEncounter.Status == EncounterStatus.Active)
                HandleCombatInput();
            else if (_run.ActiveRest != null)
                HandleRestInput();
            else if (_run.ActiveShop != null)
                HandleShopInput();
            else
                HandlePathInput();
        }

        void BeginRun()
        {
            _run = new Run();
            Publish(_run.StartRun());
            _status = "Run started. Choose a room.";
        }

        void HandlePathInput()
        {
            var offered = _run.Path.GetOfferedRooms();
            for (var i = 0; i < offered.Count && i < 9; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    Publish(_run.SelectRoom(offered[i].Id));
                    _status = $"Entered {offered[i].Label}";
                    _selectedCell = null;
                    _selectedAbilityId = null;
                }
            }
        }

        void HandleRestInput()
        {
            if (Input.GetKeyDown(KeyCode.B))
            {
                // Demo orb socket: Bloodprice on Vanguard Strike if available
                try
                {
                    if (!_run.Party.Stash.Orbs.Contains(OrbKind.Bloodprice))
                        _run.Party.Stash.AddOrb(OrbKind.Bloodprice);
                    Publish(_run.SocketOrbAtRest("vanguard", "strike", OrbKind.Bloodprice));
                    _status = "Socketed Bloodprice on Vanguard Strike";
                }
                catch (System.Exception ex)
                {
                    _status = ex.Message;
                }
            }

            if (Input.GetKeyDown(KeyCode.L) && !_run.LevelOfferingDone)
            {
                Publish(_run.AcceptLevelChoice("hp_bump_vanguard"));
                _status = "Level Offering: Vanguard +5 Max HP";
            }

            if (Input.GetKeyDown(KeyCode.Return))
            {
                Publish(_run.LeaveRest());
                _status = "Left Rest";
            }
        }

        void HandleShopInput()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                Publish(_run.BuyFromShop("s_oak"));
                _status = "Tried buy Oak Mail";
            }
            if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                Publish(_run.BuyFromShop("s_chain"));
                _status = "Tried buy Chain orb";
            }
            if (Input.GetKeyDown(KeyCode.Alpha3))
            {
                Publish(_run.BuyFromShop("s_potion"));
                _status = "Tried buy Potion";
            }
            if (Input.GetKeyDown(KeyCode.Return))
            {
                Publish(_run.LeaveShop());
                _status = "Left Shop";
            }
        }

        void HandleCombatInput()
        {
            var encounter = _run.ActiveEncounter;
            var hero = encounter.ActiveHeroOrNull();
            if (hero == null) return;

            if (Input.GetKeyDown(KeyCode.W)) TryMove(encounter, 0, 1);
            if (Input.GetKeyDown(KeyCode.S)) TryMove(encounter, 0, -1);
            if (Input.GetKeyDown(KeyCode.A)) TryMove(encounter, -1, 0);
            if (Input.GetKeyDown(KeyCode.D)) TryMove(encounter, 1, 0);

            if (Input.GetKeyDown(KeyCode.Alpha1)) _selectedAbilityId = hero.Hero.Abilities[0].AbilityId;
            if (Input.GetKeyDown(KeyCode.Alpha2) && hero.Hero.Abilities.Count > 1)
                _selectedAbilityId = hero.Hero.Abilities[1].AbilityId;
            if (Input.GetKeyDown(KeyCode.Alpha3) && hero.Hero.Abilities.Count > 2)
                _selectedAbilityId = hero.Hero.Abilities[2].AbilityId;

            if (Input.GetKeyDown(KeyCode.Space))
            {
                try
                {
                    Publish(_run.ForwardEncounterEvents(encounter.EndTurn()));
                    _status = "Ended Turn";
                }
                catch (System.Exception ex) { _status = ex.Message; }
            }

            if (Input.GetKeyDown(KeyCode.F))
            {
                // Basic attack nearest adjacent enemy
                try
                {
                    var from = encounter.Board.Find(hero.Id);
                    string target = null;
                    foreach (var n in encounter.Board.Neighbors(from))
                    {
                        if (encounter.Board.TryGetOccupant(n, out var id) &&
                            encounter.Units[id].Side == UnitSide.Enemy &&
                            !encounter.Units[id].IsDownedOrDefeated)
                        {
                            target = id;
                            break;
                        }
                    }
                    if (target == null) { _status = "No adjacent Enemy"; return; }
                    Publish(_run.ForwardEncounterEvents(encounter.BasicAttack(target)));
                    _status = $"Basic Attack → {target}";
                }
                catch (System.Exception ex) { _status = ex.Message; }
            }

            if (Input.GetKeyDown(KeyCode.Q) && !string.IsNullOrEmpty(_selectedAbilityId))
            {
                try
                {
                    CellCoord? target = _selectedCell;
                    if (!target.HasValue)
                    {
                        // Auto-pick nearest enemy for damage abilities
                        target = FindNearestEnemyCell(encounter, hero.Id);
                    }
                    Publish(_run.ForwardEncounterEvents(encounter.UseAbility(_selectedAbilityId, target)));
                    _status = $"Used {_selectedAbilityId}";
                    _selectedCell = null;
                }
                catch (System.Exception ex) { _status = ex.Message; }
            }
        }

        void TryMove(CombatEncounter encounter, int dx, int dy)
        {
            try
            {
                var from = encounter.Board.Find(encounter.ActiveUnitId);
                var to = new CellCoord(from.X + dx, from.Y + dy);
                Publish(_run.ForwardEncounterEvents(encounter.MoveActive(to)));
                _selectedCell = to;
                _status = $"Moved to {to}";
            }
            catch (System.Exception ex) { _status = ex.Message; }
        }

        static CellCoord? FindNearestEnemyCell(CombatEncounter encounter, string heroId)
        {
            var from = encounter.Board.Find(heroId);
            CellCoord? best = null;
            var bestDist = int.MaxValue;
            foreach (var unit in encounter.Units.Values)
            {
                if (unit.Side != UnitSide.Enemy || unit.IsDownedOrDefeated) continue;
                if (!encounter.Board.TryFind(unit.Id, out var cell)) continue;
                var d = from.ManhattanTo(cell);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = cell;
                }
            }
            return best;
        }

        void Publish(IReadOnlyList<DomainEvent> events)
        {
            // Events already published via Run bus; refresh status on terminal outcomes
            if (_run.Status == RunStatus.Won)
                _status = "RUN WON — returned Home. Press [Enter] for another run.";
            else if (_run.Status == RunStatus.Failed)
                _status = "RUN FAILED — wipe. Press [Enter] for another run.";
        }

        void OnGUI()
        {
            const int pad = 8;
            GUILayout.BeginArea(new Rect(pad, pad, Screen.width - pad * 2, Screen.height - pad * 2));
            GUILayout.Label("<b>TacticsDungeonCrawler — MVP Greybox</b>", Rich());
            GUILayout.Label(_status);

            if (_run == null)
            {
                GUILayout.Label("Controls: [Enter] Start Run");
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label($"Run: {_run.Status} | Gold: {_run.Party?.Stash.Gold ?? 0} | Potions: {_run.Party?.Stash.PotionCount ?? 0}");
            DrawPartyLine();

            if (_run.ActiveEncounter != null)
                DrawCombat();
            else if (_run.ActiveRest != null)
                DrawRest();
            else if (_run.ActiveShop != null)
                DrawShop();
            else if (_run.Status == RunStatus.InProgress)
                DrawPath();

            GUILayout.Space(8);
            GUILayout.Label("Event log");
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(140));
            for (var i = _run.Log.Count - 1; i >= 0 && i >= _run.Log.Count - 40; i--)
                GUILayout.Label(_run.Log[i]);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void DrawPartyLine()
        {
            if (_run.Party == null) return;
            _hud.Clear();
            foreach (var h in _run.Party.Heroes)
            {
                _hud.Append(h.DisplayName)
                    .Append(h.IsDowned ? " DOWN" : $" {h.Hp}/{h.MaxHp}")
                    .Append(" | ");
            }
            GUILayout.Label(_hud.ToString());
            if (_run.Party.Stash.Orbs.Count > 0)
                GUILayout.Label("Stash Orbs: " + string.Join(", ", _run.Party.Stash.Orbs));
        }

        void DrawPath()
        {
            GUILayout.Label("<b>Path — choose next Room</b>", Rich());
            var offered = _run.Path.GetOfferedRooms();
            for (var i = 0; i < offered.Count; i++)
                GUILayout.Label($"[{i + 1}] {offered[i].Label} ({offered[i].Kind})");
        }

        void DrawRest()
        {
            GUILayout.Label("<b>Rest</b> — [B] socket Bloodprice on Vanguard Strike | [L] Level Offering | [Enter] leave (heal+revive)", Rich());
        }

        void DrawShop()
        {
            GUILayout.Label("<b>Shop</b> — [1] Oak Mail [2] Chain Orb [3] Potion | [Enter] leave", Rich());
            if (_run.ActiveShop != null)
            {
                foreach (var line in _run.ActiveShop.Stock)
                    GUILayout.Label($"{line.StockId}: {line.Kind} {line.Price}g {(line.Sold ? "SOLD" : "")}");
            }
        }

        void DrawCombat()
        {
            var e = _run.ActiveEncounter;
            GUILayout.Label($"<b>Encounter</b> {e.Id} [{e.Status}] AP:{e.RemainingAp} Active:{e.ActiveUnitId} Ability:{_selectedAbilityId ?? "-"}", Rich());
            GUILayout.Label("WASD move | F basic attack | 1-3 select ability | Q use ability | Space end turn");
            GUILayout.Label("Initiative: " + string.Join(" > ", e.InitiativeOrder));
            DrawBoard(e);
        }

        void DrawBoard(CombatEncounter e)
        {
            var style = new GUIStyle(GUI.skin.box) { fontSize = 11, alignment = TextAnchor.MiddleCenter };
            for (var y = e.Board.Height - 1; y >= 0; y--)
            {
                GUILayout.BeginHorizontal();
                for (var x = 0; x < e.Board.Width; x++)
                {
                    var cell = new CellCoord(x, y);
                    var label = "·";
                    if (e.Board.TryGetOccupant(cell, out var id))
                    {
                        var unit = e.Units[id];
                        label = unit.Side == UnitSide.Hero
                            ? unit.DisplayName.Substring(0, 1)
                            : unit.DisplayName.Substring(0, 1).ToLowerInvariant();
                        if (unit.IsDownedOrDefeated) label = "x";
                        if (id == e.ActiveUnitId) label = $"[{label}]";
                    }
                    if (GUILayout.Button(label, style, GUILayout.Width(36), GUILayout.Height(28)))
                        _selectedCell = cell;
                }
                GUILayout.EndHorizontal();
            }
        }

        static GUIStyle Rich()
        {
            var s = new GUIStyle(GUI.skin.label) { richText = true };
            return s;
        }

        void RunAutomatedSmoke()
        {
            BeginRun();
            // Combat1
            Publish(_run.SelectRoom("combat1"));
            AutoWinCurrentEncounter();
            // Prefer hard branch
            Publish(_run.SelectRoom("combat2b"));
            AutoWinCurrentEncounter();
            // Rest + socket
            Publish(_run.SelectRoom("rest"));
            if (!_run.Party.Stash.Orbs.Contains(OrbKind.Bloodprice))
                _run.Party.Stash.AddOrb(OrbKind.Bloodprice);
            try { Publish(_run.SocketOrbAtRest("vanguard", "strike", OrbKind.Bloodprice)); } catch { /* already socketed */ }
            Publish(_run.LeaveRest());
            // Shop
            Publish(_run.SelectRoom("shop"));
            Publish(_run.LeaveShop());
            // Boss
            Publish(_run.SelectRoom("boss"));
            AutoWinCurrentEncounter();
            _status = $"Smoke finished: {_run.Status}";
            Debug.Log($"[TDC] Smoke test → {_run.Status}; events={_run.Log.Count}");
        }

        void AutoWinCurrentEncounter()
        {
            var safety = 200;
            while (_run.ActiveEncounter != null &&
                   _run.ActiveEncounter.Status == EncounterStatus.Active &&
                   safety-- > 0)
            {
                var encounter = _run.ActiveEncounter;
                var hero = encounter.ActiveHeroOrNull();
                if (hero == null)
                {
                    // Enemy turn should auto-resolve inside domain; if stuck, end turn
                    Publish(_run.ForwardEncounterEvents(encounter.EndTurn()));
                    continue;
                }

                // Nuke nearest enemy with first damage ability or basic attack
                try
                {
                    var targetCell = FindNearestEnemyCell(encounter, hero.Id);
                    if (targetCell.HasValue)
                    {
                        var ability = hero.Hero.Abilities[0].AbilityId;
                        Publish(_run.ForwardEncounterEvents(encounter.UseAbility(ability, targetCell)));
                    }
                    else
                    {
                        Publish(_run.ForwardEncounterEvents(encounter.EndTurn()));
                    }
                }
                catch
                {
                    try { Publish(_run.ForwardEncounterEvents(encounter.EndTurn())); }
                    catch { break; }
                }
            }
        }
    }
}
