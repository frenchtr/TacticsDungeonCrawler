using System;
using TacticsDungeon.Domain.Catalog;
using TacticsDungeon.Domain.Shared;

namespace TacticsDungeon.Domain.Party
{
    public sealed class Item
    {
        public EntityId InstanceId { get; }
        public string CatalogId { get; }
        public string DisplayName { get; }
        public Rarity Rarity { get; }
        public int GoldValue { get; }

        public Item(EntityId instanceId, string catalogId, string displayName, Rarity rarity, int goldValue)
        {
            InstanceId = instanceId;
            CatalogId = catalogId ?? throw new ArgumentNullException(nameof(catalogId));
            DisplayName = displayName ?? catalogId;
            Rarity = rarity;
            GoldValue = goldValue;
        }

        public static Item FromCatalog(MvpCatalogData.ItemData data)
            => new Item(EntityId.New("item"), data.Id, data.DisplayName, data.Rarity, data.GoldValue);

        public static Item FromId(string catalogId)
            => FromCatalog(MvpCatalogData.GetItem(catalogId));
    }
}
