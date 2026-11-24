using UnityEngine;
using TacticsDungeonCrawler.Domain.Run;
using TacticsDungeonCrawler.Presentation.Commerce;

namespace TacticsDungeonCrawler.Presentation.Run
{
    /// <summary>IMGUI shell: Home → Path/Rooms → Victory/Fail → Home.</summary>
    public sealed class RunFlowPresenter
    {
        readonly RunSession _session;
        readonly RestScreen _restScreen;
        readonly ShopScreen _shopScreen;
        readonly StashPanel _stashPanel;
        Vector2 _eventScroll;

        public RunFlowPresenter(RunSession session)
        {
            _session = session;
            _restScreen = new RestScreen(session);
            _shopScreen = new ShopScreen(session);
            _stashPanel = new StashPanel(session);
        }

        public void Draw()
        {
            var area = new Rect(12, 12, Mathf.Min(920, Screen.width - 24), Screen.height - 24);
            GUILayout.BeginArea(area, GUI.skin.box);

            GUILayout.Label("TacticsDungeonCrawler — Run Shell MVP", TitleStyle());
            GUILayout.Label(_session.StatusMessage ?? string.Empty);
            GUILayout.Space(6);

            if (_session.Run == null || _session.Run.IsAtHome)
            {
                DrawHome();
            }
            else if (_session.LastLoot != null)
            {
                // Show loot before Victory so Boss drops are visible.
                DrawLootPopup();
            }
            else if (_session.Run.State == RunState.Won)
            {
                DrawVictory();
            }
            else if (_session.Run.State == RunState.Failed)
            {
                DrawDefeat();
            }
            else
            {
                DrawActiveRoom();
            }

            GUILayout.FlexibleSpace();
            DrawEventLog();
            GUILayout.EndArea();
        }

        void DrawHome()
        {
            GUILayout.Label("HOME", HeaderStyle());
            GUILayout.Label("Title stub — no meta unlocks.");
            GUILayout.Space(12);
            if (GUILayout.Button("Start Run", GUILayout.Height(40), GUILayout.Width(220)))
                _session.StartRun();
        }

        void DrawVictory()
        {
            GUILayout.Label("VICTORY", HeaderStyle());
            GUILayout.Label("Boss defeated. Run Won.");
            _stashPanel.DrawCompact();
            if (GUILayout.Button("Return Home", GUILayout.Height(36), GUILayout.Width(200)))
                _session.ReturnHome();
        }

        void DrawDefeat()
        {
            GUILayout.Label("RUN FAILED", HeaderStyle());
            GUILayout.Label("The party wiped.");
            if (GUILayout.Button("Return Home", GUILayout.Height(36), GUILayout.Width(200)))
                _session.ReturnHome();
        }

        void DrawLootPopup()
        {
            var loot = _session.LastLoot;
            GUILayout.Label(loot.IsBoss ? "BOSS LOOT" : "LOOT GRANTED", HeaderStyle());
            GUILayout.Label($"Auto-added to Stash from {loot.SourceRoomId}");
            GUILayout.Label($"Gold +{loot.Gold}");
            foreach (var name in loot.ItemNames)
                GUILayout.Label("• Item: " + name);
            foreach (var name in loot.OrbNames)
                GUILayout.Label("• Orb: " + name);

            GUILayout.Space(8);
            if (GUILayout.Button("Continue", GUILayout.Height(36), GUILayout.Width(180)))
            {
                _session.DismissLoot();
                if (_session.Run != null && _session.Run.State == RunState.InProgress)
                {
                    var next = _session.Run.GetSelectableNextRooms();
                    if (next.Count == 1)
                        _session.SelectRoom(next[0].Id);
                    // if count > 1, Path branch UI will show
                }
            }
        }

        void DrawActiveRoom()
        {
            var room = _session.Run.CurrentRoom;
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(560));

            GUILayout.Label($"ROOM: {room.DisplayName} ({room.Kind})", HeaderStyle());
            GUILayout.Label($"Run state: {_session.Run.State} | Gold: {_session.Party.Stash.Gold}");

            if (room.IsResolved)
            {
                DrawPathChoice();
            }
            else
            {
                switch (room.Kind)
                {
                    case RoomKind.Combat:
                    case RoomKind.Boss:
                        DrawCombatStub(room);
                        break;
                    case RoomKind.Rest:
                        _restScreen.Draw();
                        if (GUILayout.Button("Leave Rest →", GUILayout.Height(32), GUILayout.Width(180)))
                            _session.CompleteRest();
                        break;
                    case RoomKind.Shop:
                        _shopScreen.Draw();
                        if (GUILayout.Button("Leave Shop →", GUILayout.Height(32), GUILayout.Width(180)))
                            _session.LeaveShop();
                        break;
                }
            }

            GUILayout.EndVertical();
            GUILayout.Space(8);
            GUILayout.BeginVertical(GUILayout.Width(320));
            _stashPanel.Draw();
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
        }

        void DrawCombatStub(Room room)
        {
            GUILayout.Label("Encounter (STUB via IEncounterLauncher)");
            GUILayout.Label("Replace StubEncounterLauncher with real Encounter presentation when that branch merges.");
            GUILayout.Space(8);

            if (_session.IsAwaitingEncounter)
            {
                if (GUILayout.Button("Win encounter", GUILayout.Height(40), GUILayout.Width(220)))
                    _session.StubWinEncounter();
                if (GUILayout.Button("Lose encounter (Wipe)", GUILayout.Height(32), GUILayout.Width(220)))
                    _session.StubLoseEncounter();
            }
            else
            {
                GUILayout.Label("No active Encounter launch — unexpected.");
            }

            if (room.Kind == RoomKind.Boss)
                GUILayout.Label("Boss room — victory ends the Run.");
        }

        void DrawPathChoice()
        {
            var next = _session.Run.GetSelectableNextRooms();
            GUILayout.Label("PATH — choose the next Room", HeaderStyle());

            if (next.Count == 0)
            {
                GUILayout.Label("No further rooms (should be Boss resolved → Won).");
                return;
            }

            if (next.Count > 1)
                GUILayout.Label("Branch ahead:");

            foreach (var room in next)
            {
                if (GUILayout.Button($"{room.DisplayName} [{room.Kind}]", GUILayout.Height(34), GUILayout.Width(280)))
                    _session.SelectRoom(room.Id);
            }
        }

        void DrawEventLog()
        {
            GUILayout.Space(8);
            GUILayout.Label("Domain events (latest)", HeaderStyle());
            _eventScroll = GUILayout.BeginScrollView(_eventScroll, GUILayout.Height(120));
            var events = _session.RecentEvents;
            for (var i = events.Count - 1; i >= 0 && i >= events.Count - 25; i--)
                GUILayout.Label(events[i].GetType().Name);
            GUILayout.EndScrollView();
        }

        static GUIStyle TitleStyle()
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
            return s;
        }

        static GUIStyle HeaderStyle()
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
            return s;
        }
    }
}
