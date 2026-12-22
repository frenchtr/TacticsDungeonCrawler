using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Town
{
    /// <summary>
    /// Items kept in Town rather than taken on an Adventure. Stash survives Defeat.
    /// </summary>
    public sealed class Stash
    {
        private readonly Dictionary<IItemTemplate, int> itemCounts = new Dictionary<IItemTemplate, int>(TemplateIdentity<IItemTemplate>.Instance);
        private readonly List<IItemTemplate> items = new List<IItemTemplate>();

        public IReadOnlyList<IItemTemplate> Items => this.items;
        public bool IsEmpty => this.items.Count == 0;

        public int Count(IItemTemplate item)
        {
            if (item == null || !this.itemCounts.TryGetValue(item, out int count))
            {
                return 0;
            }

            return count;
        }

        public void Add(IItemTemplate item)
        {
            if (item == null)
            {
                return;
            }

            this.itemCounts[item] = this.Count(item) + 1;
            this.Rebuild();
        }

        public bool Remove(IItemTemplate item)
        {
            int current = this.Count(item);
            if (current <= 0)
            {
                return false;
            }

            int next = current - 1;
            if (next <= 0)
            {
                this.itemCounts.Remove(item);
            }
            else
            {
                this.itemCounts[item] = next;
            }

            this.Rebuild();
            return true;
        }

        public void Clear()
        {
            this.itemCounts.Clear();
            this.items.Clear();
        }

        private void Rebuild()
        {
            this.items.Clear();
            foreach (KeyValuePair<IItemTemplate, int> pair in this.itemCounts)
            {
                if (pair.Value > 0)
                {
                    this.items.Add(pair.Key);
                }
            }
        }
    }
}
