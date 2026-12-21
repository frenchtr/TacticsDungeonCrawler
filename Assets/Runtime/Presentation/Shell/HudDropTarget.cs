using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Domain.Party.Inventory;
using Inventory = Tactics.Runtime.Domain.Party.Inventory.Inventory;

namespace Tactics.Runtime.Presentation.Shell
{
    /// <summary>
    /// Drop metadata stored on Inventory, link slots, equipment slots, Party members, and the action bar.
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

        public HudDropTarget(
            string kind,
            bool isEmpty,
            ICharacterTemplate partyMember = null,
            IItemTemplate abilityOrb = null,
            EquipmentSlot slot = EquipmentSlot.Weapon)
        {
            this.Kind = kind;
            this.IsEmpty = isEmpty;
            this.PartyMember = partyMember;
            this.AbilityOrb = abilityOrb;
            this.Slot = slot;
        }
    }
}
