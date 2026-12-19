namespace Tactics.Runtime.Presentation.Hud
{
    /// <summary>
    /// Drop metadata stored on workshop sockets and pools.
    /// </summary>
    public sealed class OrbDropTarget
    {
        public string Kind { get; }
        public string AbilityOrbId { get; }
        public bool IsEmpty { get; }

        public OrbDropTarget(string kind, string abilityOrbId, bool isEmpty)
        {
            this.Kind = kind;
            this.AbilityOrbId = abilityOrbId;
            this.IsEmpty = isEmpty;
        }
    }
}
