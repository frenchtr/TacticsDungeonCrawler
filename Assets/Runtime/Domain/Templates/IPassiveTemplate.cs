namespace Tactics.Runtime.Domain.Templates
{
    /// <summary>
    /// Immutable passive blueprint. Passives stay authored data; they are not runtime entities.
    /// </summary>
    public interface IPassiveTemplate
    {
        string Id { get; }
        PassiveDefinition Definition { get; }
    }
}
