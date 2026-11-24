using UnityEngine;
using TacticsDungeonCrawler.Domain.Run;

namespace TacticsDungeonCrawler.Presentation.Commerce
{
    /// <summary>Shop UI: buy gear/orb/potion; shows PurchaseRejected when broke.</summary>
    public sealed class ShopScreen
    {
        readonly RunSession _session;

        public ShopScreen(RunSession session)
        {
            _session = session;
        }

        public void Draw()
        {
            GUILayout.Label("SHOP", Bold());
            GUILayout.Label($"Gold: {_session.Party.Stash.Gold}");

            foreach (var offer in _session.Shop.Offers)
            {
                GUILayout.BeginHorizontal();
                var label = offer.Sold
                    ? $"[SOLD] {offer.DisplayName}"
                    : $"{offer.DisplayName} — {offer.Price}g ({offer.Kind})";
                GUI.enabled = !offer.Sold;
                if (GUILayout.Button(label, GUILayout.Width(360), GUILayout.Height(28)))
                {
                    var result = _session.Purchase(offer.OfferId);
                    if (!result.Success)
                        Debug.LogWarning($"PurchaseRejected: {result.Message}");
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
        }

        static GUIStyle Bold() => new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
    }
}
