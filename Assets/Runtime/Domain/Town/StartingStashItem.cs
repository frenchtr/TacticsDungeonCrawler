using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Domain.Town
{
    /// <summary>
    /// One authored starting Stash holding: an Item and how many copies a new game grants.
    /// </summary>
    public sealed class StartingStashItem
    {
        public StartingStashItem(IItemTemplate item, int count)
        {
            this.Item = item;
            this.Count = count < 0 ? 0 : count;
        }

        public IItemTemplate Item { get; }
        public int Count { get; }
    }
}
