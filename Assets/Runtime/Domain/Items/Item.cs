using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Domain.Party.Loadouts;

namespace Tactics.Runtime.Domain.Items
{
    /// <summary>
    /// Runtime item instance. Owns live stack count, linked Support Orb links, and copied perk data.
    /// Authored stats stay on the template.
    /// </summary>
    public sealed class Item
    {
        private readonly List<Item> linkedSupports = new List<Item>();
        private readonly IEffectTemplate[] useEffects;

        public IItemTemplate Template { get; }
        public string TemplateId => this.Template != null ? this.Template.Id : string.Empty;
        public string Name { get; }
        public string Slot { get; }
        public string Description { get; }
        public int Power { get; }
        public int Toughness { get; }
        public int Speed { get; }
        public int Armor { get; }
        public int MaxHealth { get; }
        public int Damage { get; }
        public int CritChance { get; }
        public int Range { get; }
        public bool IsConsumable { get; }
        public EquipmentSlot SlotKind { get; }
        public ItemKind Kind { get; }
        public ItemSlot ItemSlot { get; }
        public EquipmentPerkKind PerkKind { get; }
        public ItemStatModifiers Stats { get; }
        public ItemPerk Perk { get; }
        public IAbilityTemplate GrantedAbility { get; }
        public int MaxLinkedSupportOrbs { get; }
        public IConditionTemplate GrantedCondition { get; }
        public int StackCount { get; private set; }
        public IReadOnlyList<Item> LinkedSupports => this.linkedSupports;
        public IReadOnlyList<IEffectTemplate> UseEffects => this.useEffects;
        public bool CanEquipToEquipmentSlot => this.Kind == ItemKind.Equipment && !this.IsConsumable;
        public bool IsSpent => this.IsConsumable && this.StackCount <= 0;

        private Item(IItemTemplate definition)
        {
            this.Template = definition;
            this.Name = definition.Name;
            this.Slot = definition.Slot;
            this.Description = definition.Description;
            this.Power = definition.Power;
            this.Toughness = definition.Toughness;
            this.Speed = definition.Speed;
            this.Armor = definition.Armor;
            this.MaxHealth = definition.MaxHealth;
            this.Damage = definition.Damage;
            this.CritChance = definition.CritChance;
            this.Range = definition.Range;
            this.IsConsumable = definition.IsConsumable;
            this.SlotKind = definition.SlotKind;
            this.Kind = definition.Kind;
            this.ItemSlot = definition.ItemSlot;
            this.PerkKind = definition.PerkKind;
            this.Stats = ItemStatModifiers.FromTemplate(definition);
            this.Perk = ItemPerk.FromTemplate(definition);
            this.GrantedAbility = definition.GrantedAbility;
            this.MaxLinkedSupportOrbs = definition.MaxLinkedSupportOrbs;
            this.GrantedCondition = definition.GrantedCondition;
            this.useEffects = CopyEffects(definition.UseEffects);
            this.StackCount = 1;
        }

        public static Item FromTemplate(IItemTemplate definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            return new Item(definition);
        }

        public void SetStackCount(int stackCount)
        {
            this.StackCount = stackCount < 0 ? 0 : stackCount;
        }

        public CompatibilityResult TryConsume()
        {
            if (!this.IsConsumable)
            {
                return CompatibilityResult.Incompatible(this.Name + " cannot be used.");
            }

            if (this.StackCount <= 0)
            {
                return CompatibilityResult.Incompatible(this.Name + " is already spent.");
            }

            this.StackCount -= 1;
            return CompatibilityResult.Compatible();
        }

        public bool MatchesAbility(Ability ability)
        {
            if (ability == null)
            {
                return false;
            }

            return this.Perk.MatchesTags(ability.Tags);
        }

        public IReadOnlyList<IEffectTemplate> GetTriggeredEffects(EffectTrigger trigger)
        {
            if (trigger == EffectTrigger.OnItemUse)
            {
                return this.useEffects;
            }

            return this.Perk.EffectsFor(trigger);
        }

        public CompatibilityResult TryLinkSupport(Item supportItem)
        {
            if (this.Kind != ItemKind.AbilityOrb)
            {
                return CompatibilityResult.Incompatible(this.Name + " has no Support Orb links.");
            }

            if (supportItem == null)
            {
                return CompatibilityResult.Incompatible("No support item is selected.");
            }

            if (supportItem.Kind != ItemKind.SupportOrb)
            {
                return CompatibilityResult.Incompatible(supportItem.Name + " is not a support item.");
            }

            int maxLinkedSupportOrbs = this.MaxLinkedSupportOrbs > 0 ? this.MaxLinkedSupportOrbs : AbilityOrbLoadout.MaxSupportItems;
            if (this.linkedSupports.Count >= maxLinkedSupportOrbs)
            {
                return CompatibilityResult.Incompatible("This ability item has no empty Support Orb links.");
            }

            if (supportItem.Template != null && supportItem.Template.SupportUniquePerAbility)
            {
                for (int i = 0; i < this.linkedSupports.Count; i++)
                {
                    if (SameTemplate(this.linkedSupports[i].Template, supportItem.Template))
                    {
                        return CompatibilityResult.Incompatible(supportItem.Name + " is already linked.");
                    }
                }
            }

            this.linkedSupports.Add(supportItem);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnlinkSupport(IItemTemplate supportItem, out Item removed)
        {
            removed = null;
            for (int i = 0; i < this.linkedSupports.Count; i++)
            {
                if (SameTemplate(this.linkedSupports[i].Template, supportItem))
                {
                    removed = this.linkedSupports[i];
                    this.linkedSupports.RemoveAt(i);
                    return CompatibilityResult.Compatible();
                }
            }

            return CompatibilityResult.Incompatible("That support item is not linked.");
        }

        public ItemSnapshot CreateSnapshot()
        {
            return new ItemSnapshot(
                this.Template,
                this.Name,
                this.Slot,
                this.Description,
                this.Power,
                this.Toughness,
                this.Speed,
                this.Armor,
                this.Range,
                this.IsConsumable,
                this.SlotKind,
                this.PerkKind,
                this.StackCount,
                this.Kind,
                this.ItemSlot,
                this.GrantedAbility,
                this.linkedSupports.Count);
        }

        private static bool SameTemplate(IItemTemplate left, IItemTemplate right)
        {
            return ReferenceEquals(left, right) || (left != null && left.Equals(right));
        }

        private static IEffectTemplate[] CopyEffects(IReadOnlyList<IEffectTemplate> source)
        {
            if (source == null || source.Count == 0)
            {
                return Array.Empty<IEffectTemplate>();
            }

            var copy = new IEffectTemplate[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                copy[i] = source[i];
            }

            return copy;
        }
    }
}
