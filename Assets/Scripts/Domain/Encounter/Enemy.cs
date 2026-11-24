using TacticsDungeon.Domain.Catalog;
using TacticsDungeon.Domain.Party;
using TacticsDungeon.Domain.Shared;

namespace TacticsDungeon.Domain.Encounter
{
    public sealed class Enemy : Unit
    {
        public int Power { get; }
        public bool IsBoss { get; }
        public int LootGold { get; }
        public string[] LootItemIds { get; }

        public Enemy(
            EntityId id,
            string catalogId,
            string displayName,
            int maxHitPoints,
            int maxActionPoints,
            int initiative,
            int power,
            bool isBoss,
            int lootGold,
            string[] lootItemIds)
            : base(id, catalogId, displayName, maxHitPoints, maxActionPoints, initiative)
        {
            Power = power;
            IsBoss = isBoss;
            LootGold = lootGold;
            LootItemIds = lootItemIds ?? System.Array.Empty<string>();
        }

        public static Enemy FromCatalog(MvpCatalogData.EnemyData data)
            => new Enemy(
                EntityId.New(data.IsBoss ? "boss" : "enemy"),
                data.Id,
                data.DisplayName,
                data.MaxHitPoints,
                data.MaxActionPoints,
                data.Initiative,
                data.Power,
                data.IsBoss,
                data.LootGold,
                data.LootItemIds);

        public static Enemy FromId(string catalogId)
            => FromCatalog(MvpCatalogData.GetEnemy(catalogId));
    }

    /// <summary>Ubiquitous-language alias for boss Enemies.</summary>
    public static class Boss
    {
        public static Enemy CreateGateWarden()
            => Enemy.FromId(CatalogIds.Enemies.GateWardenBoss);

        public static bool IsBossUnit(Unit unit) => unit is Enemy enemy && enemy.IsBoss;
    }
}
