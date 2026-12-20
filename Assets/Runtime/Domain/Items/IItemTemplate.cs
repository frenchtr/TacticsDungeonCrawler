using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Passives;

namespace Tactics.Runtime.Domain.Items
{
    /// <summary>
    /// Immutable item blueprint covering equipment, consumables, and orb items.
    /// </summary>
    public interface IItemTemplate
    {
        string Id { get; }
        string Name { get; }
        string Slot { get; }
        string Description { get; }
        int Str { get; }
        int Dex { get; }
        int Int { get; }
        int Con { get; }
        int Wis { get; }
        int Armor { get; }
        int MaxHp { get; }
        int Damage { get; }
        int CritChance { get; }
        int Range { get; }
        bool IsUsable { get; }
        bool IsConsumable { get; }
        EquipmentSlot SlotKind { get; }
        ItemKind Kind { get; }
        ItemSlot ItemSlot { get; }
        EquipmentPerkKind PerkKind { get; }
        int PerkAmount { get; }
        int PerkActionPoints { get; }
        float PerkMultiplier { get; }
        string PerkName { get; }
        string PerkDescription { get; }
        string[] PerkRequires { get; }
        int PerkAbilityActionPoints { get; }
        int PerkRange { get; }
        int PerkAreaRadius { get; }
        int PerkProjectiles { get; }
        int PerkDuration { get; }
        float PerkDamageMultiplier { get; }
        IEffectTemplate PerkEffect { get; }
        IReadOnlyList<IEffectTemplate> PerkEffects { get; }
        IReadOnlyList<IEffectTemplate> UseEffects { get; }
        int UseActionPoints { get; }
        IAbilityTemplate GrantedAbility { get; }
        int MaxLinkedSupportOrbs { get; }
        IPassiveTemplate Passive { get; }
        string[] SupportRequiresAnyTags { get; }
        string[] SupportRequiresAllTags { get; }
        string[] SupportForbidsTags { get; }
        bool SupportRequiresArea { get; }
        bool SupportRequiresDamage { get; }
        bool SupportRequiresHeal { get; }
        bool SupportRequiresPositiveRange { get; }
        bool SupportRequiresRepeatableEffects { get; }
        bool SupportUniquePerAbility { get; }
        int SupportActionPoints { get; }
        int SupportRange { get; }
        int SupportAreaRadius { get; }
        int SupportExtraCasts { get; }
        int SupportDuration { get; }
        float SupportDamageMultiplier { get; }

        Item Create();
    }
}
