using System;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Items;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Content
{
    /// <summary>
    /// Serializable ability grant stored on an character template.
    /// </summary>
    [Serializable]
    public sealed class AbilityLoadoutData : IAbilityLoadout
    {
        [SerializeField] private AbilityTemplate ability;
        [SerializeField] private ItemTemplate[] supports;

        public IAbilityTemplate Ability => this.ability;
        public IItemTemplate[] Supports => this.CopySupports();

        public AbilityLoadoutData()
        {
        }

        public AbilityLoadoutData(AbilityTemplate ability, ItemTemplate[] supports)
        {
            this.ability = ability;
            this.supports = supports ?? Array.Empty<ItemTemplate>();
        }

        private IItemTemplate[] CopySupports()
        {
            if (this.supports == null || this.supports.Length == 0)
            {
                return Array.Empty<IItemTemplate>();
            }

            var copy = new IItemTemplate[this.supports.Length];
            for (int i = 0; i < this.supports.Length; i++)
            {
                copy[i] = this.supports[i];
            }

            return copy;
        }
    }
}
