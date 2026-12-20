namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// One modifier linked onto a runtime ability, such as a support, perk, or innate adjustment.
    /// </summary>
    public sealed class AbilityModifier
    {
        public string Id { get; }
        public string Name { get; }
        public string Kind { get; }

        public AbilityModifier(string id, string name, string kind)
        {
            this.Id = id ?? string.Empty;
            this.Name = name ?? string.Empty;
            this.Kind = kind ?? string.Empty;
        }
    }
}
