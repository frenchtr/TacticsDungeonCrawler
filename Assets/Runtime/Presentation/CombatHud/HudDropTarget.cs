using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Presentation.Hud
{
    /// <summary>
    /// Drop metadata stored on bags, sockets, equipment slots, heroes, and the action bar.
    /// </summary>
    public sealed class HudDropTarget
    {
        public string Kind { get; }
        public IActorTemplate Hero { get; }
        public IItemTemplate AbilityOrb { get; }
        public string HeroId => this.Hero != null ? this.Hero.Id : string.Empty;
        public string AbilityOrbId => this.AbilityOrb != null ? this.AbilityOrb.Id : string.Empty;
        public EquipmentSlot Slot { get; }
        public bool IsEmpty { get; }

        public HudDropTarget(
            string kind,
            bool isEmpty,
            IActorTemplate hero = null,
            IItemTemplate abilityOrb = null,
            EquipmentSlot slot = EquipmentSlot.Weapon)
        {
            this.Kind = kind;
            this.IsEmpty = isEmpty;
            this.Hero = hero;
            this.AbilityOrb = abilityOrb;
            this.Slot = slot;
        }
    }
}
