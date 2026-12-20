using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Presentation.Hud
{
    /// <summary>
    /// Drop metadata stored on bags, sockets, equipment slots, heroes, and the action bar.
    /// </summary>
    public sealed class HudDropTarget
    {
        public string Kind { get; }
        public string HeroId { get; }
        public string AbilityOrbId { get; }
        public EquipmentSlot Slot { get; }
        public bool IsEmpty { get; }

        public HudDropTarget(string kind, bool isEmpty, string heroId = null, string abilityOrbId = null, EquipmentSlot slot = EquipmentSlot.Weapon)
        {
            this.Kind = kind;
            this.IsEmpty = isEmpty;
            this.HeroId = heroId;
            this.AbilityOrbId = abilityOrbId;
            this.Slot = slot;
        }
    }
}
