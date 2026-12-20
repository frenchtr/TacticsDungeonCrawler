namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// Authored ability grant with optional support ids.
    /// </summary>
    public interface IAbilityLoadout
    {
        string AbilityId { get; }
        string[] SupportIds { get; }
    }
}
