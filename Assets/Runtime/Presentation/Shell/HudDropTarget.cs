using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Presentation.Shell
{
    /// <summary>
    /// Action Slot drop metadata stored on Inventory, Loadout, Ability Library,
    /// Party members, and the Action Bar.
    /// </summary>
    public sealed class HudDropTarget
    {
        public string Kind { get; }
        public ICharacterTemplate PartyMember { get; }
        public IItemTemplate AbilityOrb { get; }
        public string PartyMemberId => this.PartyMember != null ? this.PartyMember.Id : string.Empty;
        public string AbilityOrbId => this.AbilityOrb != null ? this.AbilityOrb.Id : string.Empty;
        public EquipmentSlot Slot { get; }
        public bool IsEmpty { get; }
        public bool IsLocked { get; }
        public ActionButtonKind[] AcceptedKinds { get; }
        public int SlotIndex { get; }

        public HudDropTarget(
            string kind,
            bool isEmpty,
            ICharacterTemplate partyMember = null,
            IItemTemplate abilityOrb = null,
            EquipmentSlot slot = EquipmentSlot.Weapon,
            bool isLocked = false,
            ActionButtonKind[] acceptedKinds = null,
            int slotIndex = -1)
        {
            this.Kind = kind;
            this.IsEmpty = isEmpty;
            this.PartyMember = partyMember;
            this.AbilityOrb = abilityOrb;
            this.Slot = slot;
            this.IsLocked = isLocked;
            this.AcceptedKinds = acceptedKinds;
            this.SlotIndex = slotIndex;
        }

        public bool Accepts(ActionButtonKind kind)
        {
            if (this.AcceptedKinds == null || this.AcceptedKinds.Length == 0)
            {
                return true;
            }

            for (int i = 0; i < this.AcceptedKinds.Length; i++)
            {
                if (this.AcceptedKinds[i] == kind)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
