using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Inventory
{
    /// <summary>
    /// All Items held by the Party, including equipped Items.
    /// </summary>
    public sealed class Inventory
    {
        private readonly Dictionary<IItemTemplate, int> itemCounts = new Dictionary<IItemTemplate, int>(TemplateIdentity<IItemTemplate>.Instance);
        private readonly Dictionary<IPassiveTemplate, int> passiveCounts = new Dictionary<IPassiveTemplate, int>(TemplateIdentity<IPassiveTemplate>.Instance);
        private readonly List<IItemTemplate> items = new List<IItemTemplate>();
        private readonly List<IPassiveTemplate> passives = new List<IPassiveTemplate>();

        public IReadOnlyList<IItemTemplate> Items => this.items;
        public IReadOnlyList<IPassiveTemplate> Passives => this.passives;
        public bool IsEmpty => this.items.Count == 0 && this.passives.Count == 0;

        public int Count(IItemTemplate item)
        {
            return CountOf(this.itemCounts, item);
        }

        public int PassiveCount(IPassiveTemplate passive)
        {
            return CountOf(this.passiveCounts, passive);
        }

        public bool Contains(IItemTemplate item)
        {
            return this.Count(item) > 0;
        }

        public bool Contains(IPassiveTemplate passive)
        {
            return this.PassiveCount(passive) > 0;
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

        public void Add(IPassiveTemplate passive)
        {
            if (passive == null)
            {
                return;
            }

            this.passiveCounts[passive] = this.PassiveCount(passive) + 1;
            this.RebuildPassives();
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

        public bool Remove(IPassiveTemplate passive)
        {
            int next = this.PassiveCount(passive) - 1;
            if (this.PassiveCount(passive) <= 0)
            {
                return false;
            }

            if (next <= 0)
            {
                this.passiveCounts.Remove(passive);
            }
            else
            {
                this.passiveCounts[passive] = next;
            }

            this.RebuildPassives();
            return true;
        }

        public void Clear()
        {
            this.itemCounts.Clear();
            this.passiveCounts.Clear();
            this.items.Clear();
            this.passives.Clear();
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

        private void RebuildPassives()
        {
            this.passives.Clear();
            foreach (KeyValuePair<IPassiveTemplate, int> pair in this.passiveCounts)
            {
                if (pair.Value > 0)
                {
                    this.passives.Add(pair.Key);
                }
            }

            this.passives.Sort(ComparePassives);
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

        private static int ComparePassives(IPassiveTemplate left, IPassiveTemplate right)
        {
            string leftId = left != null ? left.Id : string.Empty;
            string rightId = right != null ? right.Id : string.Empty;
            return string.CompareOrdinal(leftId, rightId);
        }
    }
}
