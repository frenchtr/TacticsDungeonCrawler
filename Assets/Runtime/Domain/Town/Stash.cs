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
        private readonly List<Item> abilityOrbItems = new List<Item>();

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

            if (item.Kind == ItemKind.AbilityOrb)
            {
                this.Add(item.Create());
                return;
            }

            this.itemCounts[item] = this.Count(item) + 1;
            this.Rebuild();
        }

        /// <summary>
        /// Stores an Ability Orb with its Support Container.
        /// </summary>
        public void Add(Item abilityOrb)
        {
            if (abilityOrb == null || abilityOrb.Template == null)
            {
                return;
            }

            if (abilityOrb.Kind != ItemKind.AbilityOrb)
            {
                this.Add(abilityOrb.Template);
                return;
            }

            this.abilityOrbItems.Add(abilityOrb);
            this.itemCounts[abilityOrb.Template] = this.Count(abilityOrb.Template) + 1;
            this.Rebuild();
        }

        public bool TryTakeAbilityOrb(IItemTemplate abilityOrb, out Item abilityItem)
        {
            abilityItem = null;
            if (abilityOrb == null)
            {
                return false;
            }

            for (int i = 0; i < this.abilityOrbItems.Count; i++)
            {
                if (!TemplateIdentity<IItemTemplate>.Same(this.abilityOrbItems[i].Template, abilityOrb))
                {
                    continue;
                }

                abilityItem = this.abilityOrbItems[i];
                this.abilityOrbItems.RemoveAt(i);
                int next = this.Count(abilityOrb) - 1;
                if (next <= 0)
                {
                    this.itemCounts.Remove(abilityOrb);
                }
                else
                {
                    this.itemCounts[abilityOrb] = next;
                }

                this.Rebuild();
                return true;
            }

            return false;
        }

        public bool Remove(IItemTemplate item)
        {
            int current = this.Count(item);
            if (current <= 0)
            {
                return false;
            }

            if (item.Kind == ItemKind.AbilityOrb)
            {
                return this.TryTakeAbilityOrb(item, out _);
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
            this.abilityOrbItems.Clear();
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
