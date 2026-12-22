using System;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Content
{
    /// <summary>
    /// Serializable starting Stash holding stored on the catalog asset.
    /// </summary>
    [Serializable]
    public sealed class StartingStashItemData
    {
        [SerializeField] private ItemTemplate item;
        [SerializeField] private int count = 1;

        public ItemTemplate Item => this.item;
        public int Count => this.count < 1 ? 1 : this.count;

        public StartingStashItemData()
        {
        }

        public StartingStashItemData(ItemTemplate itemTemplate, int itemCount)
        {
            this.item = itemTemplate;
            this.count = itemCount < 1 ? 1 : itemCount;
        }
    }
}
