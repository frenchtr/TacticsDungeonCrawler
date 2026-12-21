using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Presentation.Party
{
    /// <summary>
    /// Runtime drag payload for an Ability Orb or Support Orb.
    /// </summary>
    public sealed class OrbDragPayload
    {
        public OrbDragKind Kind { get; }
        public IItemTemplate Orb { get; }
        public IItemTemplate SourceAbilityOrb { get; }
        public string OrbId => this.Orb != null ? this.Orb.Id : string.Empty;
        public string SourceAbilityOrbId => this.SourceAbilityOrb != null ? this.SourceAbilityOrb.Id : string.Empty;
        public bool FromPool { get; }

        public OrbDragPayload(OrbDragKind kind, IItemTemplate orb, IItemTemplate sourceAbilityOrb, bool fromPool)
        {
            this.Kind = kind;
            this.Orb = orb;
            this.SourceAbilityOrb = sourceAbilityOrb;
            this.FromPool = fromPool;
        }
    }
}
