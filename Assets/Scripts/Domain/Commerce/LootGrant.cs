using System;
using System.Collections.Generic;
using TacticsDungeonCrawler.Domain.Party;
using TacticsDungeonCrawler.Domain.Run;

namespace TacticsDungeonCrawler.Domain.Commerce
{
    /// <summary>Loot bundle granted after Combat/Boss — auto-applied into Stash.</summary>
    public sealed class LootBundle
    {
        public int Gold { get; }
        public IReadOnlyList<Item> Items { get; }
        public IReadOnlyList<Orb> Orbs { get; }
        public string SourceRoomId { get; }
        public bool IsBoss { get; }

        public LootBundle(string sourceRoomId, bool isBoss, int gold, IReadOnlyList<Item> items, IReadOnlyList<Orb> orbs)
        {
            SourceRoomId = sourceRoomId;
            IsBoss = isBoss;
            Gold = gold;
            Items = items ?? Array.Empty<Item>();
            Orbs = orbs ?? Array.Empty<Orb>();
        }
    }

    /// <summary>Simple read-model of the last loot grant for UI popup.</summary>
    public sealed class LootReadModel
    {
        public string SourceRoomId { get; }
        public bool IsBoss { get; }
        public int Gold { get; }
        public IReadOnlyList<string> ItemNames { get; }
        public IReadOnlyList<string> OrbNames { get; }

        public LootReadModel(LootBundle bundle)
        {
            SourceRoomId = bundle.SourceRoomId;
            IsBoss = bundle.IsBoss;
            Gold = bundle.Gold;
            var items = new List<string>();
            foreach (var item in bundle.Items)
                items.Add($"{item.Name} ({item.Rarity})");
            ItemNames = items;

            var orbs = new List<string>();
            foreach (var orb in bundle.Orbs)
                orbs.Add(orb.Name);
            OrbNames = orbs;
        }
    }

    public static class LootTable
    {
        static int _seq;

        public static LootBundle RollForRoom(RoomId roomId, RoomKind kind)
        {
            _seq++;
            var isBoss = kind == RoomKind.Boss;
            var gold = isBoss ? 80 : roomId.Value.Contains("2b") ? 45 : 25;

            var items = new List<Item>();
            var orbs = new List<Orb>();

            if (isBoss)
            {
                items.Add(new Item("loot_boss_armor_" + _seq, "Boss Plate", ItemKind.Armor, Rarity.Magic, 6, 0));
                orbs.Add(new Orb("loot_boss_orb_" + _seq, OrbKind.Bloodprice, 0));
            }
            else if (roomId.Value == "combat1")
            {
                items.Add(new Item("loot_c1_weapon_" + _seq, "Rusty Blade", ItemKind.Weapon, Rarity.Common, 2, 0));
            }
            else if (roomId.Value == "combat2a")
            {
                items.Add(new Item("loot_c2a_armor_" + _seq, "Leather Vest", ItemKind.Armor, Rarity.Common, 2, 0));
                gold += 10;
            }
            else // combat2b harder
            {
                items.Add(new Item("loot_c2b_weapon_" + _seq, "Jagged Axe", ItemKind.Weapon, Rarity.Magic, 5, 0));
                orbs.Add(new Orb("loot_c2b_orb_" + _seq, OrbKind.Chain, 0));
            }

            return new LootBundle(roomId.Value, isBoss, gold, items, orbs);
        }

        public static LootReadModel ApplyToStash(LootBundle bundle, Stash stash, IDomainEventSink events)
        {
            if (bundle == null) throw new ArgumentNullException(nameof(bundle));
            if (stash == null) throw new ArgumentNullException(nameof(stash));

            if (bundle.Gold > 0)
            {
                stash.AddGold(bundle.Gold);
                events.Publish(new GoldGained(bundle.Gold, bundle.SourceRoomId));
            }

            foreach (var item in bundle.Items)
            {
                stash.AddItem(item);
                events.Publish(new ItemLooted(item.Id, item.Name, item.Kind, item.Rarity));
            }

            foreach (var orb in bundle.Orbs)
            {
                stash.AddOrb(orb);
                events.Publish(new OrbLooted(orb.Id, orb.Kind));
            }

            var readModel = new LootReadModel(bundle);
            events.Publish(new LootGranted(bundle.SourceRoomId, bundle.IsBoss, bundle.Gold, readModel.ItemNames.Count, readModel.OrbNames.Count));
            return readModel;
        }
    }

    public sealed class GoldGained : DomainEvent
    {
        public int Amount { get; }
        public string SourceRoomId { get; }

        public GoldGained(int amount, string sourceRoomId)
        {
            Amount = amount;
            SourceRoomId = sourceRoomId;
        }
    }

    public sealed class ItemLooted : DomainEvent
    {
        public string ItemId { get; }
        public string Name { get; }
        public ItemKind Kind { get; }
        public Rarity Rarity { get; }

        public ItemLooted(string itemId, string name, ItemKind kind, Rarity rarity)
        {
            ItemId = itemId;
            Name = name;
            Kind = kind;
            Rarity = rarity;
        }
    }

    public sealed class LootGranted : DomainEvent
    {
        public string SourceRoomId { get; }
        public bool IsBoss { get; }
        public int Gold { get; }
        public int ItemCount { get; }
        public int OrbCount { get; }

        public LootGranted(string sourceRoomId, bool isBoss, int gold, int itemCount, int orbCount)
        {
            SourceRoomId = sourceRoomId;
            IsBoss = isBoss;
            Gold = gold;
            ItemCount = itemCount;
            OrbCount = orbCount;
        }
    }

    public sealed class OrbLooted : DomainEvent
    {
        public string OrbId { get; }
        public OrbKind Kind { get; }

        public OrbLooted(string orbId, OrbKind kind)
        {
            OrbId = orbId;
            Kind = kind;
        }
    }
}
