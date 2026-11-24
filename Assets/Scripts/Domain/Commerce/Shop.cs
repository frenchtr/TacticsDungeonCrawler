using System;
using System.Collections.Generic;
using System.Linq;
using TacticsDungeonCrawler.Domain.Catalog;
using TacticsDungeonCrawler.Domain.Party;
using TacticsDungeonCrawler.Domain.Shared;

namespace TacticsDungeonCrawler.Domain.Commerce
{
    public enum ShopStockKind
    {
        Item,
        Orb,
        Potion
    }

    public sealed class ShopStockLine
    {
        public string StockId { get; }
        public ShopStockKind Kind { get; }
        public string ItemDefId { get; }
        public OrbKind? Orb { get; }
        public int Price { get; }
        public bool Sold { get; set; }

        public ShopStockLine(string stockId, ShopStockKind kind, int price, string itemDefId = null, OrbKind? orb = null)
        {
            StockId = stockId;
            Kind = kind;
            Price = price;
            ItemDefId = itemDefId;
            Orb = orb;
        }
    }

    public sealed class Shop
    {
        readonly List<ShopStockLine> _stock;

        public IReadOnlyList<ShopStockLine> Stock => _stock;
        public bool IsOpen { get; private set; }

        public Shop(IEnumerable<ShopStockLine> stock)
        {
            _stock = stock.ToList();
        }

        public static Shop CreateMvpDefault()
        {
            return new Shop(new[]
            {
                new ShopStockLine("s_oak", ShopStockKind.Item, MvpCatalog.GetItem("oak_mail").ShopPrice, "oak_mail"),
                new ShopStockLine("s_seeker", ShopStockKind.Item, MvpCatalog.GetItem("seeker_wand").ShopPrice, "seeker_wand"),
                new ShopStockLine("s_silk", ShopStockKind.Item, MvpCatalog.GetItem("silk_wraps").ShopPrice, "silk_wraps"),
                new ShopStockLine("s_chain", ShopStockKind.Orb, 30, orb: OrbKind.Chain),
                new ShopStockLine("s_potion", ShopStockKind.Potion, MvpCatalog.Potion.ShopPrice)
            });
        }

        public IReadOnlyList<DomainEvent> Open()
        {
            IsOpen = true;
            return new DomainEvent[] { new ShopOpened() };
        }

        public IReadOnlyList<DomainEvent> Buy(string stockId, Stash stash)
        {
            var line = _stock.FirstOrDefault(s => s.StockId == stockId)
                       ?? throw new InvalidOperationException($"Unknown stock {stockId}.");
            if (!IsOpen)
                return new DomainEvent[] { new PurchaseRejected(stockId, "Shop is closed.") };
            if (line.Sold)
                return new DomainEvent[] { new PurchaseRejected(stockId, "Already sold.") };
            if (!stash.TrySpendGold(line.Price))
                return new DomainEvent[] { new PurchaseRejected(stockId, "Not enough Gold.") };

            line.Sold = true;
            var events = new List<DomainEvent> { new ItemPurchased(stockId, line.Price) };
            switch (line.Kind)
            {
                case ShopStockKind.Item:
                    events.AddRange(stash.AddItem(line.ItemDefId));
                    break;
                case ShopStockKind.Orb:
                    events.AddRange(stash.AddOrb(line.Orb!.Value));
                    break;
                case ShopStockKind.Potion:
                    stash.AddPotion(1);
                    break;
            }
            return events;
        }

        public IReadOnlyList<DomainEvent> Close()
        {
            IsOpen = false;
            return new DomainEvent[] { new ShopClosed() };
        }
    }
}
