using System;
using System.Collections.Generic;

namespace TacticsDungeonCrawler.Domain.Party
{
    /// <summary>Shared Party Stash: Gold + unequipped Items/Orbs.</summary>
    public sealed class Stash
    {
        readonly List<Item> _items = new List<Item>();
        readonly List<Orb> _orbs = new List<Orb>();

        public int Gold { get; private set; }
        public IReadOnlyList<Item> Items => _items;
        public IReadOnlyList<Orb> Orbs => _orbs;

        public Stash(int startingGold = 0)
        {
            Gold = Math.Max(0, startingGold);
        }

        public void AddGold(int amount)
        {
            if (amount <= 0) return;
            Gold += amount;
        }

        public bool TrySpendGold(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (Gold < amount) return false;
            Gold -= amount;
            return true;
        }

        public void AddItem(Item item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            _items.Add(item);
        }

        public void AddOrb(Orb orb)
        {
            if (orb == null) throw new ArgumentNullException(nameof(orb));
            _orbs.Add(orb);
        }

        public bool TryRemoveItem(string itemId, out Item item)
        {
            for (var i = 0; i < _items.Count; i++)
            {
                if (_items[i].Id == itemId)
                {
                    item = _items[i];
                    _items.RemoveAt(i);
                    return true;
                }
            }

            item = null;
            return false;
        }

        public bool TryRemoveOrb(string orbId, out Orb orb)
        {
            for (var i = 0; i < _orbs.Count; i++)
            {
                if (_orbs[i].Id == orbId)
                {
                    orb = _orbs[i];
                    _orbs.RemoveAt(i);
                    return true;
                }
            }

            orb = null;
            return false;
        }
    }
}
