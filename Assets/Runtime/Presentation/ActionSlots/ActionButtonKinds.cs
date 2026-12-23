using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Presentation.Shell;

namespace Tactics.Runtime.Presentation.ActionSlots
{
    /// <summary>
    /// Maps HUD Action Button payloads and Items onto Action Button kinds.
    /// </summary>
    public static class ActionButtonKinds
    {
        public static readonly ActionButtonKind[] ItemKinds =
        {
            ActionButtonKind.Equipment,
            ActionButtonKind.Consumable,
            ActionButtonKind.AbilityOrb,
            ActionButtonKind.SupportOrb,
            ActionButtonKind.PassiveOrb
        };

        public static readonly ActionButtonKind[] EquipmentOnly =
        {
            ActionButtonKind.Equipment
        };

        public static readonly ActionButtonKind[] AbilityOrbOnly =
        {
            ActionButtonKind.AbilityOrb
        };

        public static readonly ActionButtonKind[] SupportOrbOnly =
        {
            ActionButtonKind.SupportOrb
        };

        public static readonly ActionButtonKind[] PassiveOrbOnly =
        {
            ActionButtonKind.PassiveOrb
        };

        public static readonly ActionButtonKind[] AbilityOnly =
        {
            ActionButtonKind.Ability
        };

        public static readonly ActionButtonKind[] ActionBarKinds =
        {
            ActionButtonKind.Ability,
            ActionButtonKind.Consumable
        };

        public static ActionButtonKind FromHud(HudIconKind kind)
        {
            if (kind == HudIconKind.Consumable)
            {
                return ActionButtonKind.Consumable;
            }

            if (kind == HudIconKind.AbilityOrb)
            {
                return ActionButtonKind.AbilityOrb;
            }

            if (kind == HudIconKind.SupportOrb)
            {
                return ActionButtonKind.SupportOrb;
            }

            if (kind == HudIconKind.Passive)
            {
                return ActionButtonKind.PassiveOrb;
            }

            if (kind == HudIconKind.Ability)
            {
                return ActionButtonKind.Ability;
            }

            return ActionButtonKind.Equipment;
        }

        public static ActionButtonKind FromItem(IItemTemplate item)
        {
            if (item == null)
            {
                return ActionButtonKind.Equipment;
            }

            if (item.IsConsumable || item.Kind == ItemKind.Consumable)
            {
                return ActionButtonKind.Consumable;
            }

            if (item.Kind == ItemKind.AbilityOrb)
            {
                return ActionButtonKind.AbilityOrb;
            }

            if (item.Kind == ItemKind.SupportOrb)
            {
                return ActionButtonKind.SupportOrb;
            }

            if (item.Kind == ItemKind.PassiveOrb)
            {
                return ActionButtonKind.PassiveOrb;
            }

            return ActionButtonKind.Equipment;
        }
    }
}
