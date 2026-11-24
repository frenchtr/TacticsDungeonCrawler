// STUB: Domain/Encounter — prefer Domain branch types on merge; keep ubiquitous language identical.
namespace TacticsDungeonCrawler.Domain.Encounter
{
    public enum AbilityTargeting
    {
        Self = 0,
        SingleEnemy = 1,
        SingleAlly = 2,
        Cell = 3
    }

    /// <summary>Immutable ability definition. Catalog may replace hardcoded sandbox defs later.</summary>
    public sealed class AbilityDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public int ApCost { get; }
        public int Range { get; }
        public int AoERadius { get; }
        public int Damage { get; }
        public int Healing { get; }
        public AbilityTargeting Targeting { get; }
        public OrbKind OrbSocket { get; }
        public bool IsBasicAttack { get; }

        public AbilityDefinition(
            string id,
            string name,
            int apCost,
            int range,
            int aoeRadius,
            int damage,
            int healing,
            AbilityTargeting targeting,
            OrbKind orbSocket = OrbKind.None,
            bool isBasicAttack = false)
        {
            Id = id;
            Name = name;
            ApCost = apCost;
            Range = range;
            AoERadius = aoeRadius;
            Damage = damage;
            Healing = healing;
            Targeting = targeting;
            OrbSocket = orbSocket;
            IsBasicAttack = isBasicAttack;
        }
    }
}
