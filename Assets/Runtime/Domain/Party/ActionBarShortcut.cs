using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Domain.Party
{
    /// <summary>
    /// One Action Bar Action Slot. Empty, one Ability shortcut, or one Consumable shortcut.
    /// The Action Bar is not a Container: a Consumable shortcut does not hold the Item.
    /// </summary>
    public sealed class ActionBarShortcut
    {
        public static readonly ActionBarShortcut Empty = new ActionBarShortcut(null, null);

        public IAbilityTemplate Ability { get; }

        public IItemTemplate Consumable { get; }

        public bool IsEmpty => this.Ability == null && this.Consumable == null;

        public bool IsAbility => this.Ability != null;

        public bool IsConsumable => this.Consumable != null;

        private ActionBarShortcut(IAbilityTemplate ability, IItemTemplate consumable)
        {
            this.Ability = ability;
            this.Consumable = consumable;
        }

        public static ActionBarShortcut ForAbility(IAbilityTemplate ability)
        {
            return ability == null ? Empty : new ActionBarShortcut(ability, null);
        }

        public static ActionBarShortcut ForConsumable(IItemTemplate consumable)
        {
            return consumable == null ? Empty : new ActionBarShortcut(null, consumable);
        }
    }
}
