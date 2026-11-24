using System;
using System.Collections.Generic;

namespace TacticsDungeon.Domain.Party
{
    /// <summary>
    /// Party inventory. Loot auto-deposits here during a Run.
    /// </summary>
    public sealed class Stash
    {
        readonly List<Item> _items = new List<Item>();

        public IReadOnlyList<Item> Items => _items;

        public void Add(Item item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            _items.Add(item);
        }

        public bool Remove(Item item) => _items.Remove(item);

        public int Count => _items.Count;
    }
}
