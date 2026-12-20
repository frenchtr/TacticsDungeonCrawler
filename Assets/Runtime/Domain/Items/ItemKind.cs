namespace Tactics.Runtime.Domain.Items
{
    /// <summary>
    /// Runtime item category. Equipment and consumables are live catalog items.
    /// Ability, support, and passive kinds prepare later orb-as-item conversion.
    /// </summary>
    public enum ItemKind
    {
        Equipment,
        Consumable,
        AbilityGrant,
        SupportSocket,
        PassiveOrb
    }
}
