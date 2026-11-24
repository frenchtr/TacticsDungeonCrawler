using TacticsDungeonCrawler.Domain.Party;

namespace TacticsDungeonCrawler.Domain.Commerce
{
    public enum ShopOfferKind
    {
        Gear = 0,
        Orb = 1,
        Potion = 2
    }

    public sealed class ShopOffer
    {
        public string OfferId { get; }
        public ShopOfferKind Kind { get; }
        public string DisplayName { get; }
        public int Price { get; }
        public Item ItemTemplate { get; }
        public Orb OrbTemplate { get; }
        public bool Sold { get; private set; }

        ShopOffer(string offerId, ShopOfferKind kind, string displayName, int price, Item item, Orb orb)
        {
            OfferId = offerId;
            Kind = kind;
            DisplayName = displayName;
            Price = price;
            ItemTemplate = item;
            OrbTemplate = orb;
        }

        public static ShopOffer ForItem(string offerId, Item item) =>
            new ShopOffer(offerId, item.Kind == ItemKind.Potion ? ShopOfferKind.Potion : ShopOfferKind.Gear,
                item.Name, item.ShopPrice, item, null);

        public static ShopOffer ForOrb(string offerId, Orb orb) =>
            new ShopOffer(offerId, ShopOfferKind.Orb, orb.Name + " Orb", orb.ShopPrice, null, orb);

        public void MarkSold() => Sold = true;
    }
}
