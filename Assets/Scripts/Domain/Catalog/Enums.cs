namespace TacticsDungeonCrawler.Domain.Catalog
{
    public enum OrbKind
    {
        Widen,
        Chain,
        Bloodprice
    }

    public enum Rarity
    {
        Common,
        Magic
    }

    public enum ItemSlot
    {
        Weapon,
        Armor
    }

    public enum AbilityShape
    {
        Self,
        MeleeAdjacent,
        RangedSingle,
        Line,
        CrossAoE,
        AllySingle,
        PartyAll
    }

    public enum AbilityEffectKind
    {
        Damage,
        Heal,
        Guard,
        Root,
        Slow,
        Mark,
        PartyBuff,
        Shove
    }

    public enum UnitSide
    {
        Hero,
        Enemy
    }
}
