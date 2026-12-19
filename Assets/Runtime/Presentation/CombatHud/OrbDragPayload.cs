namespace Tactics.Runtime.Presentation.Hud
{
    /// <summary>
    /// Runtime drag payload for an Ability Orb or Support Orb.
    /// </summary>
    public sealed class OrbDragPayload
    {
        public OrbDragKind Kind { get; }
        public string OrbId { get; }
        public string SourceAbilityOrbId { get; }
        public bool FromPool { get; }

        public OrbDragPayload(OrbDragKind kind, string orbId, string sourceAbilityOrbId, bool fromPool)
        {
            this.Kind = kind;
            this.OrbId = orbId;
            this.SourceAbilityOrbId = sourceAbilityOrbId;
            this.FromPool = fromPool;
        }
    }
}
