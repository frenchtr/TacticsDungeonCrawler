using System;
using System.Collections.Generic;
using System.Linq;
using TacticsDungeon.Domain.Catalog;
using TacticsDungeon.Domain.Party;
using TacticsDungeon.Domain.Shared;

namespace TacticsDungeon.Domain.Commerce
{
    public sealed class ShopOffer
    {
        public string ItemCatalogId { get; }
        public string DisplayName { get; }
        public Gold Price { get; }
        public bool IsSold { get; private set; }

        public ShopOffer(string itemCatalogId, string displayName, Gold price)
        {
            ItemCatalogId = itemCatalogId;
            DisplayName = displayName;
            Price = price;
        }

        public void MarkSold() => IsSold = true;
    }

    /// <summary>
    /// Domain-only Shop. UI is owned by the run-flow sibling.
    /// </summary>
    public sealed class Shop
    {
        readonly Party.Party _party;
        readonly List<ShopOffer> _offers = new List<ShopOffer>();

        public IReadOnlyList<ShopOffer> Offers => _offers;

        public Shop(Party.Party party, IEnumerable<ShopOffer> offers)
        {
            _party = party ?? throw new ArgumentNullException(nameof(party));
            _offers.AddRange(offers ?? throw new ArgumentNullException(nameof(offers)));
        }

        public static Shop CreateMvpDefault(Party.Party party)
        {
            var offers = new[]
            {
                new ShopOffer(CatalogIds.Items.MinorTonic, "Minor Tonic", new Gold(20)),
                new ShopOffer(CatalogIds.Items.IronCharm, "Iron Charm", new Gold(40))
            };
            return new Shop(party, offers);
        }

        public Item Purchase(string itemCatalogId)
        {
            var offer = _offers.FirstOrDefault(o => o.ItemCatalogId == itemCatalogId && !o.IsSold)
                ?? throw new InvalidOperationException($"Offer '{itemCatalogId}' is unavailable.");

            if (!_party.Gold.CanAfford(offer.Price))
                throw new InvalidOperationException("Insufficient Gold.");

            _party.SpendGold(offer.Price);
            offer.MarkSold();
            return Item.FromId(offer.ItemCatalogId);
        }
    }
}
