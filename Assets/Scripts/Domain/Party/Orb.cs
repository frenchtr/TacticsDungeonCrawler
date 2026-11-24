using System;

namespace TacticsDungeonCrawler.Domain.Party
{
    public sealed class Orb
    {
        public string Id { get; }
        public OrbKind Kind { get; }
        public string Name { get; }
        public int ShopPrice { get; }

        public Orb(string id, OrbKind kind, int shopPrice = 40)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Kind = kind;
            Name = kind.ToString();
            ShopPrice = shopPrice;
        }

        public Orb CloneWithNewId(string newId) => new Orb(newId, Kind, ShopPrice);
    }
}
