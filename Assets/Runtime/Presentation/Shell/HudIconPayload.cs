using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Shell
{
    /// <summary>
    /// Runtime payload for a reusable HUD icon.
    /// </summary>
    public sealed class HudIconPayload
    {
        private readonly bool lockedFlag;

        public HudIconKind Kind { get; }
        public string Id { get; }
        public IItemTemplate Item { get; }
        public IAbilityTemplate Ability { get; }
        public IItemTemplate SourceItem { get; }
        public ICharacterTemplate PartyMember { get; }
        public string SourceId { get; }
        public string PartyMemberId => this.PartyMember != null ? this.PartyMember.Id : string.Empty;
        public string Location { get; }
        public bool FromPool { get; }
        public Sprite Sprite { get; }
        public string Caption { get; }
        public ActionSlot ActionSlot { get; }
        public bool IsLocked => this.ActionSlot != null ? this.ActionSlot.IsLocked : this.lockedFlag;
        public int SlotIndex { get; }

        public HudIconPayload(
            HudIconKind kind,
            string location,
            bool fromPool,
            Sprite sprite,
            string caption,
            IItemTemplate item = null,
            IAbilityTemplate ability = null,
            IItemTemplate sourceItem = null,
            ICharacterTemplate partyMember = null,
            string sourceId = null,
            bool isLocked = false,
            int slotIndex = -1,
            ActionSlot actionSlot = null)
        {
            this.Kind = kind;
            this.Item = item;
            this.Ability = ability;
            this.SourceItem = sourceItem;
            this.PartyMember = partyMember;
            this.Id = ReadId(item, ability);
            this.Location = location;
            this.FromPool = fromPool;
            this.Sprite = sprite;
            this.Caption = caption;
            this.lockedFlag = isLocked;
            this.SlotIndex = slotIndex;
            this.ActionSlot = actionSlot;
            this.SourceId = !string.IsNullOrEmpty(sourceId)
                ? sourceId
                : (sourceItem != null ? sourceItem.Id : string.Empty);
        }

        private static string ReadId(IItemTemplate item, IAbilityTemplate ability)
        {
            if (item != null)
            {
                return item.Id;
            }

            if (ability != null)
            {
                return ability.Id;
            }

            return string.Empty;
        }
    }
}
