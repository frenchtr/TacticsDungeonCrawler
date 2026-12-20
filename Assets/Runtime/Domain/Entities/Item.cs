using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Snapshots;
using Tactics.Runtime.Domain.Templates;

namespace Tactics.Runtime.Domain.Entities
{
    /// <summary>
    /// Runtime item instance. Owns live stack count, linked support sockets, and copied perk data.
    /// Authored stats stay on the template.
    /// </summary>
    public sealed class Item
    {
        private readonly List<Item> linkedSupports = new List<Item>();
        private readonly EffectDefinition[] useEffects;

        public string TemplateId { get; }
        public string Name { get; }
        public string Slot { get; }
        public string Description { get; }
        public int Str { get; }
        public int Dex { get; }
        public int Int { get; }
        public int Con { get; }
        public int Wis { get; }
        public int Armor { get; }
        public int MaxHp { get; }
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
        public string GrantedAbilityId { get; }
        public int MaxSupportSockets { get; }
        public string PassiveId { get; }
        public int StackCount { get; private set; }
        public IReadOnlyList<Item> LinkedSupports => this.linkedSupports;
        public IReadOnlyList<EffectDefinition> UseEffects => this.useEffects;
        public bool CanEquipToEquipmentSlot => this.Kind == ItemKind.Equipment && !this.IsConsumable;
        public bool IsSpent => this.IsConsumable && this.StackCount <= 0;

        private Item(ItemDefinition definition)
        {
            this.TemplateId = definition.Id;
            this.Name = definition.Name;
            this.Slot = definition.Slot;
            this.Description = definition.Description;
            this.Str = definition.Str;
            this.Dex = definition.Dex;
            this.Int = definition.Int;
            this.Con = definition.Con;
            this.Wis = definition.Wis;
            this.Armor = definition.Armor;
            this.MaxHp = definition.MaxHp;
            this.Damage = definition.Damage;
            this.CritChance = definition.CritChance;
            this.Range = definition.Range;
            this.IsConsumable = definition.IsConsumable;
            this.SlotKind = definition.SlotKind;
            this.Kind = definition.Kind;
            this.ItemSlot = definition.ItemSlot;
            this.PerkKind = definition.PerkKind;
            this.Stats = ItemStatModifiers.FromDefinition(definition);
            this.Perk = ItemPerk.FromDefinition(definition);
            this.GrantedAbilityId = definition.GrantedAbilityId;
            this.MaxSupportSockets = definition.MaxSupportSockets;
            this.PassiveId = definition.PassiveId;
            this.useEffects = CopyEffects(definition.UseEffects);
            this.StackCount = 1;
        }

        public static Item FromTemplate(ItemDefinition definition)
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

        public IReadOnlyList<EffectDefinition> GetTriggeredEffects(EffectTrigger trigger)
        {
            if (trigger == EffectTrigger.OnItemUse)
            {
                return this.useEffects;
            }

            return this.Perk.EffectsFor(trigger);
        }

        public CompatibilityResult TryLinkSupport(Item supportItem)
        {
            if (this.Kind != ItemKind.AbilityGrant)
            {
                return CompatibilityResult.Incompatible(this.Name + " has no support sockets.");
            }

            if (supportItem == null)
            {
                return CompatibilityResult.Incompatible("No support item is selected.");
            }

            if (supportItem.Kind != ItemKind.SupportSocket)
            {
                return CompatibilityResult.Incompatible(supportItem.Name + " is not a support item.");
            }

            int maxSockets = this.MaxSupportSockets > 0 ? this.MaxSupportSockets : AbilityGrantLoadout.MaxSupportItems;
            if (this.linkedSupports.Count >= maxSockets)
            {
                return CompatibilityResult.Incompatible("This ability item has no empty support sockets.");
            }

            for (int i = 0; i < this.linkedSupports.Count; i++)
            {
                if (string.Equals(this.linkedSupports[i].TemplateId, supportItem.TemplateId, StringComparison.Ordinal))
                {
                    return CompatibilityResult.Incompatible(supportItem.Name + " is already linked.");
                }
            }

            this.linkedSupports.Add(supportItem);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnlinkSupport(string supportItemId, out Item removed)
        {
            removed = null;
            for (int i = 0; i < this.linkedSupports.Count; i++)
            {
                if (string.Equals(this.linkedSupports[i].TemplateId, supportItemId, StringComparison.Ordinal))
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
                this.TemplateId,
                this.Name,
                this.Slot,
                this.Description,
                this.Str,
                this.Dex,
                this.Int,
                this.Con,
                this.Wis,
                this.Armor,
                this.Range,
                this.IsConsumable,
                this.SlotKind,
                this.PerkKind,
                this.StackCount,
                this.Kind,
                this.ItemSlot,
                this.GrantedAbilityId,
                this.linkedSupports.Count);
        }

        private static EffectDefinition[] CopyEffects(IReadOnlyList<EffectDefinition> source)
        {
            if (source == null || source.Count == 0)
            {
                return Array.Empty<EffectDefinition>();
            }

            var copy = new EffectDefinition[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                copy[i] = source[i];
            }

            return copy;
        }
    }
}
