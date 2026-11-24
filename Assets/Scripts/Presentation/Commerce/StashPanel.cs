using UnityEngine;
using TacticsDungeonCrawler.Domain.Party;
using TacticsDungeonCrawler.Domain.Run;

namespace TacticsDungeonCrawler.Presentation.Commerce
{
    /// <summary>Stash read-model + EquipItem actions.</summary>
    public sealed class StashPanel
    {
        readonly RunSession _session;
        string _equipHeroId = "vanguard";

        public StashPanel(RunSession session)
        {
            _session = session;
        }

        public void DrawCompact()
        {
            if (_session.Party == null) return;
            GUILayout.Label($"Stash Gold: {_session.Party.Stash.Gold}");
            GUILayout.Label($"Items: {_session.Party.Stash.Items.Count} | Orbs: {_session.Party.Stash.Orbs.Count}");
        }

        public void Draw()
        {
            if (_session.Party == null) return;

            GUILayout.Label("STASH", Bold());
            GUILayout.Label($"Gold: {_session.Party.Stash.Gold}");

            GUILayout.Label("Equip target hero:");
            _equipHeroId = GUILayout.TextField(_equipHeroId, GUILayout.Width(120));

            GUILayout.Label("Unequipped items:");
            foreach (var item in _session.Party.Stash.Items)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{item.Name} [{item.Kind}/{item.Rarity}]", GUILayout.Width(180));
                if (item.Kind == ItemKind.Weapon || item.Kind == ItemKind.Armor)
                {
                    if (GUILayout.Button("Equip", GUILayout.Width(60)))
                    {
                        try { _session.EquipItem(_equipHeroId, item.Id); }
                        catch (System.Exception ex) { Debug.LogWarning(ex.Message); }
                    }
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Label("Orbs:");
            foreach (var orb in _session.Party.Stash.Orbs)
                GUILayout.Label($"  {orb.Id} — {orb.Name}");

            GUILayout.Space(6);
            GUILayout.Label("Equipped:");
            foreach (var hero in _session.Party.Heroes)
            {
                var w = hero.EquippedWeapon != null ? hero.EquippedWeapon.Name : "-";
                var a = hero.EquippedArmor != null ? hero.EquippedArmor.Name : "-";
                GUILayout.Label($"  {hero.Name}: W={w} A={a}");
            }
        }

        static GUIStyle Bold() => new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
    }
}
