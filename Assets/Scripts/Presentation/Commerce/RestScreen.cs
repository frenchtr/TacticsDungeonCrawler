using UnityEngine;
using TacticsDungeonCrawler.Domain.Run;

namespace TacticsDungeonCrawler.Presentation.Commerce
{
    /// <summary>Rest room UI: heal, revive Downed, SocketOrb / UnsocketOrb.</summary>
    public sealed class RestScreen
    {
        readonly RunSession _session;
        string _heroId = "vanguard";
        string _abilityId = "strike";
        string _orbId = "";

        public RestScreen(RunSession session)
        {
            _session = session;
        }

        public void Draw()
        {
            GUILayout.Label("REST", Bold());
            GUILayout.Label("Heal living heroes, revive Downed, socket Orbs into Abilities.");

            GUILayout.BeginHorizontal();
            GUI.enabled = !_session.Rest.HealUsed;
            if (GUILayout.Button(_session.Rest.HealUsed ? "Heal (used)" : "Heal Party", GUILayout.Width(140)))
                _session.RestHeal();
            GUI.enabled = !_session.Rest.ReviveUsed;
            if (GUILayout.Button(_session.Rest.ReviveUsed ? "Revive (used)" : "Revive Downed", GUILayout.Width(140)))
                _session.RestRevive();
            GUI.enabled = true;
            if (GUILayout.Button("Stub: Down Vanguard", GUILayout.Width(160)))
                _session.Party.GetHero("vanguard").MarkDownedForStub();
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("Socket Orb (debug fields)", Bold());
            GUILayout.BeginHorizontal();
            GUILayout.Label("HeroId", GUILayout.Width(60));
            _heroId = GUILayout.TextField(_heroId, GUILayout.Width(100));
            GUILayout.Label("AbilityId", GUILayout.Width(70));
            _abilityId = GUILayout.TextField(_abilityId, GUILayout.Width(100));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("OrbId", GUILayout.Width(60));
            _orbId = GUILayout.TextField(_orbId, GUILayout.Width(180));
            if (GUILayout.Button("SocketOrb", GUILayout.Width(100)))
            {
                try { _session.SocketOrb(_heroId, _abilityId, _orbId); }
                catch (System.Exception ex) { Debug.LogWarning(ex.Message); }
            }
            if (GUILayout.Button("UnsocketOrb", GUILayout.Width(110)))
            {
                try { _session.UnsocketOrb(_heroId, _abilityId); }
                catch (System.Exception ex) { Debug.LogWarning(ex.Message); }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            GUILayout.Label("Party HP:");
            foreach (var hero in _session.Party.Heroes)
            {
                var socketInfo = "";
                foreach (var abilityId in hero.AbilityIds)
                {
                    if (hero.TryGetSocketedOrb(abilityId, out var orb))
                        socketInfo += $" [{abilityId}←{orb.Name}]";
                }

                GUILayout.Label(
                    $"  {hero.Name}: {hero.Hp}/{hero.MaxHp}" +
                    (hero.IsDowned ? " DOWNED" : "") +
                    socketInfo);
            }

            if (_session.Party.Stash.Orbs.Count > 0)
            {
                GUILayout.Label("Stash Orbs (click id to fill OrbId):");
                foreach (var orb in _session.Party.Stash.Orbs)
                {
                    if (GUILayout.Button($"{orb.Id} — {orb.Name}", GUILayout.Width(280)))
                        _orbId = orb.Id;
                }
            }
        }

        static GUIStyle Bold()
        {
            return new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
        }
    }
}
