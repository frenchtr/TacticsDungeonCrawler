using System;
using System.Collections.Generic;
using TacticsDungeonCrawler.Domain.Party;
using TacticsDungeonCrawler.Domain.Run;

namespace TacticsDungeonCrawler.Domain.Commerce
{
    /// <summary>Run Shop: buy gear / orb / potion with Gold.</summary>
    public sealed class Shop
    {
        readonly List<ShopOffer> _offers;
        readonly IDomainEventSink _events;
        int _instanceCounter;

        public IReadOnlyList<ShopOffer> Offers => _offers;

        public Shop(IEnumerable<ShopOffer> offers, IDomainEventSink events)
        {
            _offers = new List<ShopOffer>(offers ?? throw new ArgumentNullException(nameof(offers)));
            _events = events ?? throw new ArgumentNullException(nameof(events));
        }

        public PurchaseResult TryPurchase(string offerId, Stash stash)
        {
            if (stash == null) throw new ArgumentNullException(nameof(stash));

            ShopOffer offer = null;
            foreach (var candidate in _offers)
            {
                if (candidate.OfferId == offerId)
                {
                    offer = candidate;
                    break;
                }
            }

            if (offer == null)
                return PurchaseResult.Rejected(offerId, "Unknown offer.");
            if (offer.Sold)
                return PurchaseResult.Rejected(offerId, "Already sold.");
            if (!stash.TrySpendGold(offer.Price))
            {
                _events.Publish(new PurchaseRejected(offerId, offer.DisplayName, offer.Price, stash.Gold));
                return PurchaseResult.Rejected(offerId, "Not enough Gold.");
            }

            offer.MarkSold();
            _instanceCounter++;

            switch (offer.Kind)
            {
                case ShopOfferKind.Orb:
                    var orb = offer.OrbTemplate.CloneWithNewId(offer.OrbTemplate.Id + "_bought_" + _instanceCounter);
                    stash.AddOrb(orb);
                    _events.Publish(new PurchaseCompleted(offerId, offer.DisplayName, offer.Price, offer.Kind));
                    return PurchaseResult.Ok(offerId, offer.DisplayName);
                default:
                    var item = offer.ItemTemplate.CloneWithNewId(offer.ItemTemplate.Id + "_bought_" + _instanceCounter);
                    stash.AddItem(item);
                    _events.Publish(new PurchaseCompleted(offerId, offer.DisplayName, offer.Price, offer.Kind));
                    return PurchaseResult.Ok(offerId, offer.DisplayName);
            }
        }

        public static Shop CreateMvpStock(IDomainEventSink events)
        {
            var offers = new[]
            {
                ShopOffer.ForItem("offer_sword", new Item("tpl_sword", "Iron Sword", ItemKind.Weapon, Rarity.Common, 4, 35)),
                ShopOffer.ForItem("offer_mail", new Item("tpl_mail", "Ring Mail", ItemKind.Armor, Rarity.Common, 3, 30)),
                ShopOffer.ForItem("offer_magic_blade", new Item("tpl_mblade", "Spark Blade", ItemKind.Weapon, Rarity.Magic, 7, 55)),
                ShopOffer.ForItem("offer_potion", new Item("tpl_potion", "Heal Potion", ItemKind.Potion, Rarity.Common, 20, 20)),
                ShopOffer.ForOrb("offer_chain", new Orb("tpl_chain", OrbKind.Chain, 45)),
                ShopOffer.ForOrb("offer_blood", new Orb("tpl_blood", OrbKind.Bloodprice, 50))
            };
            return new Shop(offers, events);
        }
    }

    public sealed class PurchaseResult
    {
        public bool Success { get; }
        public string OfferId { get; }
        public string Message { get; }

        PurchaseResult(bool success, string offerId, string message)
        {
            Success = success;
            OfferId = offerId;
            Message = message;
        }

        public static PurchaseResult Ok(string offerId, string name) =>
            new PurchaseResult(true, offerId, "Purchased " + name);

        public static PurchaseResult Rejected(string offerId, string reason) =>
            new PurchaseResult(false, offerId, reason);
    }

    public sealed class PurchaseCompleted : DomainEvent
    {
        public string OfferId { get; }
        public string DisplayName { get; }
        public int Price { get; }
        public ShopOfferKind Kind { get; }

        public PurchaseCompleted(string offerId, string displayName, int price, ShopOfferKind kind)
        {
            OfferId = offerId;
            DisplayName = displayName;
            Price = price;
            Kind = kind;
        }
    }

    public sealed class PurchaseRejected : DomainEvent
    {
        public string OfferId { get; }
        public string DisplayName { get; }
        public int Price { get; }
        public int AvailableGold { get; }

        public PurchaseRejected(string offerId, string displayName, int price, int availableGold)
        {
            OfferId = offerId;
            DisplayName = displayName;
            Price = price;
            AvailableGold = availableGold;
        }
    }
}
