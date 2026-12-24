using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;

namespace Tactics.Runtime.Domain.Party
{
    /// <summary>
    /// Per-Character 12-slot Action Bar of Ability and Consumable shortcuts.
    /// The Ability Library remains the source of truth for Abilities.
    /// </summary>
    public sealed class CharacterActionBar
    {
        public const int SlotCount = 12;

        private readonly ActionBarShortcut[] slots = CreateEmptySlots();
        private readonly List<IAbilityTemplate> knownAbilities = new List<IAbilityTemplate>();
        private bool hasFilledDefault;

        public IReadOnlyList<ActionBarShortcut> Slots => this.slots;

        public ActionBarShortcut SlotAt(int slotIndex)
        {
            if (!this.IsValidSlot(slotIndex))
            {
                return ActionBarShortcut.Empty;
            }

            return this.slots[slotIndex];
        }

        /// <summary>
        /// Fills the bar once, then clears lost shortcuts and places newly gained Abilities.
        /// Cleared shortcuts stay gone while the Character still has that Ability.
        /// </summary>
        public void Sync(
            IReadOnlyList<IAbilityTemplate> currentAbilities,
            IReadOnlyList<IItemTemplate> inventoryConsumables)
        {
            if (!this.hasFilledDefault)
            {
                this.FillDefault(currentAbilities, inventoryConsumables);
                this.hasFilledDefault = true;
                this.ReplaceKnownAbilities(currentAbilities);
                return;
            }

            this.ClearLostAbilityShortcuts(currentAbilities);
            this.ClearMissingConsumableShortcuts(inventoryConsumables);
            this.PlaceGainedAbilities(currentAbilities);
            this.ReplaceKnownAbilities(currentAbilities);
        }

        public CompatibilityResult TryPlaceAbility(
            IAbilityTemplate ability,
            IReadOnlyList<IAbilityTemplate> currentAbilities,
            IReadOnlyList<IItemTemplate> inventoryConsumables,
            int slotIndex)
        {
            this.Sync(currentAbilities, inventoryConsumables);
            if (ability == null)
            {
                return CompatibilityResult.Incompatible("Unknown Ability.");
            }

            if (!this.ContainsAbility(currentAbilities, ability))
            {
                return CompatibilityResult.Incompatible(ability.Name + " is not in the Ability Library.");
            }

            int destination = this.ResolveDestination(slotIndex);
            if (destination < 0)
            {
                return CompatibilityResult.Incompatible("The Action Bar has no empty Action Slot.");
            }

            this.slots[destination] = ActionBarShortcut.ForAbility(ability);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryPlaceConsumable(
            IItemTemplate consumable,
            IReadOnlyList<IAbilityTemplate> currentAbilities,
            IReadOnlyList<IItemTemplate> inventoryConsumables,
            int slotIndex)
        {
            this.Sync(currentAbilities, inventoryConsumables);
            if (consumable == null || !consumable.IsConsumable)
            {
                return CompatibilityResult.Incompatible("Only a Consumable can be placed on the Action Bar.");
            }

            if (!this.ContainsConsumable(inventoryConsumables, consumable))
            {
                return CompatibilityResult.Incompatible(consumable.Name + " is not in the Inventory.");
            }

            int destination = this.ResolveDestination(slotIndex);
            if (destination < 0)
            {
                return CompatibilityResult.Incompatible("The Action Bar has no empty Action Slot.");
            }

            this.slots[destination] = ActionBarShortcut.ForConsumable(consumable);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryMove(
            int fromSlot,
            int toSlot,
            IReadOnlyList<IAbilityTemplate> currentAbilities,
            IReadOnlyList<IItemTemplate> inventoryConsumables)
        {
            this.Sync(currentAbilities, inventoryConsumables);
            if (!this.IsValidSlot(fromSlot) || !this.IsValidSlot(toSlot))
            {
                return CompatibilityResult.Incompatible("That Action Bar Action Slot is not valid.");
            }

            if (fromSlot == toSlot)
            {
                return CompatibilityResult.Compatible();
            }

            if (this.slots[fromSlot].IsEmpty)
            {
                return CompatibilityResult.Incompatible("That Action Bar Action Slot is empty.");
            }

            ActionBarShortcut moving = this.slots[fromSlot];
            this.slots[fromSlot] = this.slots[toSlot];
            this.slots[toSlot] = moving;
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryClear(
            int slotIndex,
            IReadOnlyList<IAbilityTemplate> currentAbilities,
            IReadOnlyList<IItemTemplate> inventoryConsumables)
        {
            this.Sync(currentAbilities, inventoryConsumables);
            if (!this.IsValidSlot(slotIndex))
            {
                return CompatibilityResult.Incompatible("That Action Bar Action Slot is not valid.");
            }

            if (this.slots[slotIndex].IsEmpty)
            {
                return CompatibilityResult.Incompatible("That Action Bar Action Slot is already empty.");
            }

            this.slots[slotIndex] = ActionBarShortcut.Empty;
            return CompatibilityResult.Compatible();
        }

        public int FirstEmptySlot()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (this.slots[i].IsEmpty)
                {
                    return i;
                }
            }

            return -1;
        }

        public bool ContainsAbilityShortcut(IAbilityTemplate ability)
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (this.SameAbility(this.slots[i].Ability, ability))
                {
                    return true;
                }
            }

            return false;
        }

        public bool ContainsConsumableShortcut(IItemTemplate consumable)
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(this.slots[i].Consumable, consumable))
                {
                    return true;
                }
            }

            return false;
        }

        private void FillDefault(
            IReadOnlyList<IAbilityTemplate> currentAbilities,
            IReadOnlyList<IItemTemplate> inventoryConsumables)
        {
            int next = 0;
            if (currentAbilities != null)
            {
                for (int i = 0; i < currentAbilities.Count && next < SlotCount; i++)
                {
                    IAbilityTemplate ability = currentAbilities[i];
                    if (ability == null)
                    {
                        continue;
                    }

                    this.slots[next] = ActionBarShortcut.ForAbility(ability);
                    next++;
                }
            }

            if (inventoryConsumables == null)
            {
                return;
            }

            for (int i = 0; i < inventoryConsumables.Count && next < SlotCount; i++)
            {
                IItemTemplate consumable = inventoryConsumables[i];
                if (consumable == null || !consumable.IsConsumable)
                {
                    continue;
                }

                this.slots[next] = ActionBarShortcut.ForConsumable(consumable);
                next++;
            }
        }

        private void ClearLostAbilityShortcuts(IReadOnlyList<IAbilityTemplate> currentAbilities)
        {
            for (int i = 0; i < SlotCount; i++)
            {
                IAbilityTemplate ability = this.slots[i].Ability;
                if (ability != null && !this.ContainsAbility(currentAbilities, ability))
                {
                    this.slots[i] = ActionBarShortcut.Empty;
                }
            }
        }

        private void ClearMissingConsumableShortcuts(IReadOnlyList<IItemTemplate> inventoryConsumables)
        {
            for (int i = 0; i < SlotCount; i++)
            {
                IItemTemplate consumable = this.slots[i].Consumable;
                if (consumable != null && !this.ContainsConsumable(inventoryConsumables, consumable))
                {
                    this.slots[i] = ActionBarShortcut.Empty;
                }
            }
        }

        private void PlaceGainedAbilities(IReadOnlyList<IAbilityTemplate> currentAbilities)
        {
            if (currentAbilities == null)
            {
                return;
            }

            for (int i = 0; i < currentAbilities.Count; i++)
            {
                IAbilityTemplate ability = currentAbilities[i];
                if (ability == null || this.ContainsAbility(this.knownAbilities, ability))
                {
                    continue;
                }

                int empty = this.FirstEmptySlot();
                if (empty < 0)
                {
                    continue;
                }

                this.slots[empty] = ActionBarShortcut.ForAbility(ability);
            }
        }

        private void ReplaceKnownAbilities(IReadOnlyList<IAbilityTemplate> currentAbilities)
        {
            this.knownAbilities.Clear();
            if (currentAbilities == null)
            {
                return;
            }

            for (int i = 0; i < currentAbilities.Count; i++)
            {
                IAbilityTemplate ability = currentAbilities[i];
                if (ability != null && !this.ContainsAbility(this.knownAbilities, ability))
                {
                    this.knownAbilities.Add(ability);
                }
            }
        }

        private int ResolveDestination(int slotIndex)
        {
            if (slotIndex < 0)
            {
                return this.FirstEmptySlot();
            }

            return this.IsValidSlot(slotIndex) ? slotIndex : -1;
        }

        private bool IsValidSlot(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < SlotCount;
        }

        private bool ContainsAbility(IReadOnlyList<IAbilityTemplate> abilities, IAbilityTemplate ability)
        {
            if (abilities == null || ability == null)
            {
                return false;
            }

            for (int i = 0; i < abilities.Count; i++)
            {
                if (this.SameAbility(abilities[i], ability))
                {
                    return true;
                }
            }

            return false;
        }

        private bool ContainsConsumable(IReadOnlyList<IItemTemplate> consumables, IItemTemplate consumable)
        {
            if (consumables == null || consumable == null)
            {
                return false;
            }

            for (int i = 0; i < consumables.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(consumables[i], consumable))
                {
                    return true;
                }
            }

            return false;
        }

        private bool SameAbility(IAbilityTemplate left, IAbilityTemplate right)
        {
            if (TemplateIdentity<IAbilityTemplate>.Same(left, right))
            {
                return true;
            }

            return left != null
                && right != null
                && string.Equals(left.Id, right.Id, System.StringComparison.Ordinal);
        }

        private static ActionBarShortcut[] CreateEmptySlots()
        {
            var created = new ActionBarShortcut[SlotCount];
            for (int i = 0; i < SlotCount; i++)
            {
                created[i] = ActionBarShortcut.Empty;
            }

            return created;
        }
    }
}
