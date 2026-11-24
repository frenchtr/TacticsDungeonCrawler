using System;

namespace TacticsDungeonCrawler.Domain.Party
{
    public sealed class Item
    {
        public string Id { get; }
        public string Name { get; }
        public ItemKind Kind { get; }
        public Rarity Rarity { get; }
        public int Power { get; }
        public int ShopPrice { get; }

        public Item(string id, string name, ItemKind kind, Rarity rarity, int power, int shopPrice)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Kind = kind;
            Rarity = rarity;
            Power = power;
            ShopPrice = shopPrice;
        }

        public Item CloneWithNewId(string newId) =>
            new Item(newId, Name, Kind, Rarity, Power, ShopPrice);
    }
}
