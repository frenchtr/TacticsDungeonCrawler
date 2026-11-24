using System;
using System.Collections.Generic;
using TacticsDungeonCrawler.Domain.Catalog;
using TacticsDungeonCrawler.Domain.Shared;

namespace TacticsDungeonCrawler.Domain.Party
{
    /// <summary>Shared unequipped inventory + Gold + unsocketed Orbs + potions.</summary>
    public sealed class Stash
    {
        readonly List<ItemInstance> _items = new List<ItemInstance>();
        readonly List<OrbKind> _orbs = new List<OrbKind>();
        int _nextItemId = 1;

        public int Gold { get; private set; }
        public int PotionCount { get; private set; }
        public IReadOnlyList<ItemInstance> Items => _items;
        public IReadOnlyList<OrbKind> Orbs => _orbs;

        public IReadOnlyList<DomainEvent> AddGold(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            Gold += amount;
            return new DomainEvent[] { new GoldGained(amount, Gold) };
        }

        public bool TrySpendGold(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (Gold < amount) return false;
            Gold -= amount;
            return true;
        }

        public IReadOnlyList<DomainEvent> AddItem(string itemDefId)
        {
            var instance = new ItemInstance($"item_{_nextItemId++}", itemDefId);
            _items.Add(instance);
            return new DomainEvent[]
            {
                new ItemDropped(itemDefId),
                new ItemLooted(instance.InstanceId, itemDefId)
            };
        }

        public ItemInstance TakeItem(string instanceId)
        {
            var idx = _items.FindIndex(i => i.InstanceId == instanceId);
            if (idx < 0) throw new InvalidOperationException($"Item {instanceId} not in Stash.");
            var item = _items[idx];
            _items.RemoveAt(idx);
            return item;
        }

        public void ReturnItem(ItemInstance item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            _items.Add(item);
        }

        public IReadOnlyList<DomainEvent> AddOrb(OrbKind kind)
        {
            _orbs.Add(kind);
            return new DomainEvent[] { new OrbAcquired(kind) };
        }

        public void AddOrbSilent(OrbKind kind) => _orbs.Add(kind);

        public bool TryTakeOrb(OrbKind kind)
        {
            var idx = _orbs.IndexOf(kind);
            if (idx < 0) return false;
            _orbs.RemoveAt(idx);
            return true;
        }

        public void AddPotion(int count = 1)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            PotionCount += count;
        }

        public bool TryUsePotion()
        {
            if (PotionCount <= 0) return false;
            PotionCount--;
            return true;
        }

        /// <summary>Hotspot default: auto-apply loot into Stash and still emit ItemLooted/GoldGained.</summary>
        public IReadOnlyList<DomainEvent> ApplyLoot(int gold, IEnumerable<string> itemDefIds, IEnumerable<OrbKind> orbs)
        {
            var events = new List<DomainEvent>();
            if (gold > 0)
                events.AddRange(AddGold(gold));

            var itemArr = new List<string>();
            foreach (var id in itemDefIds ?? Array.Empty<string>())
            {
                itemArr.Add(id);
                events.AddRange(AddItem(id));
            }

            var orbArr = new List<OrbKind>();
            foreach (var orb in orbs ?? Array.Empty<OrbKind>())
            {
                orbArr.Add(orb);
                events.AddRange(AddOrb(orb));
            }

            events.Insert(0, new LootGranted(gold, itemArr.ToArray(), orbArr.ToArray()));
            return events;
        }
    }
}
