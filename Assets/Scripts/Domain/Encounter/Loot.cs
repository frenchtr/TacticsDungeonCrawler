using System.Collections.Generic;
using TacticsDungeon.Domain.Party;
using TacticsDungeon.Domain.Shared;

namespace TacticsDungeon.Domain.Encounter
{
    /// <summary>
    /// Encounter reward bundle. Applied automatically into Stash + Gold on win.
    /// </summary>
    public sealed class Loot
    {
        public Gold Gold { get; }
        public IReadOnlyList<Item> Items { get; }

        public Loot(Gold gold, IReadOnlyList<Item> items)
        {
            Gold = gold;
            Items = items ?? System.Array.Empty<Item>();
        }

        public static Loot FromDefeatedEnemies(IEnumerable<Enemy> defeated)
        {
            var gold = 0;
            var items = new List<Item>();
            foreach (var enemy in defeated)
            {
                gold += enemy.LootGold;
                foreach (var itemId in enemy.LootItemIds)
                    items.Add(Item.FromId(itemId));
            }

            return new Loot(new Gold(gold), items);
        }

        public bool IsEmpty => Gold.Amount == 0 && Items.Count == 0;
    }
}
