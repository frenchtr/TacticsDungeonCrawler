using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Inventory
{
    /// <summary>
    /// Unequipped Items the Party is carrying on an Adventure.
    /// Equipped Items live in Loadout Containers, not here.
    /// </summary>
    public sealed class Inventory
    {
        private readonly Dictionary<IItemTemplate, int> itemCounts = new Dictionary<IItemTemplate, int>(TemplateIdentity<IItemTemplate>.Instance);
        private readonly List<IItemTemplate> items = new List<IItemTemplate>();

        public IReadOnlyList<IItemTemplate> Items => this.items;
        public bool IsEmpty => this.items.Count == 0;

        public int Count(IItemTemplate item)
        {
            return CountOf(this.itemCounts, item);
        }

        public bool Contains(IItemTemplate item)
        {
            return this.Count(item) > 0;
        }

        public void Add(IItemTemplate item)
        {
            if (item == null)
            {
                return;
            }

            this.itemCounts[item] = this.Count(item) + 1;
            this.RebuildItems();
        }

        public bool Remove(IItemTemplate item)
        {
            int next = this.Count(item) - 1;
            if (this.Count(item) <= 0)
            {
                return false;
            }

            if (next <= 0)
            {
                this.itemCounts.Remove(item);
            }
            else
            {
                this.itemCounts[item] = next;
            }

            this.RebuildItems();
            return true;
        }

        public void Clear()
        {
            this.itemCounts.Clear();
            this.items.Clear();
        }

        private void RebuildItems()
        {
            this.items.Clear();
            foreach (KeyValuePair<IItemTemplate, int> pair in this.itemCounts)
            {
                if (pair.Value > 0)
                {
                    this.items.Add(pair.Key);
                }
            }

            this.items.Sort(CompareItems);
        }

        private static int CountOf<TTemplate>(Dictionary<TTemplate, int> counts, TTemplate template)
            where TTemplate : class
        {
            if (template == null || !counts.TryGetValue(template, out int count))
            {
                return 0;
            }

            return count;
        }

        private static int CompareItems(IItemTemplate left, IItemTemplate right)
        {
            string leftId = left != null ? left.Id : string.Empty;
            string rightId = right != null ? right.Id : string.Empty;
            return string.CompareOrdinal(leftId, rightId);
        }
    }
}
