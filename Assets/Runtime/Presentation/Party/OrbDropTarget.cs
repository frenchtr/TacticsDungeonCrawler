using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Presentation.Party
{
    /// <summary>
    /// Drop metadata stored on workshop link slots and pools.
    /// </summary>
    public sealed class OrbDropTarget
    {
        public string Kind { get; }
        public IItemTemplate AbilityOrb { get; }
        public string AbilityOrbId => this.AbilityOrb != null ? this.AbilityOrb.Id : string.Empty;
        public bool IsEmpty { get; }

        public OrbDropTarget(string kind, IItemTemplate abilityOrb, bool isEmpty)
        {
            this.Kind = kind;
            this.AbilityOrb = abilityOrb;
            this.IsEmpty = isEmpty;
        }
    }
}
