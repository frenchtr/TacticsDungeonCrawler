using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;

namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// Unity-free ability modifier used by the C# catalog and tests.
    /// </summary>
    public sealed class CatalogAbilityModifierTemplate : IAbilityModifierTemplate
    {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public string[] Requires { get; }
        public int ActionPoints { get; }
        public int Range { get; }
        public int AreaRadius { get; }
        public int Projectiles { get; }
        public int Duration { get; }
        public float DamageMultiplier { get; }
        public IEffectTemplate AddedEffect { get; }

        public CatalogAbilityModifierTemplate(
            string id,
            string name,
            string description,
            string[] requires,
            int actionPoints,
            int range,
            int areaRadius,
            int projectiles,
            int duration,
            float damageMultiplier,
            IEffectTemplate addedEffect)
        {
            this.Id = id ?? string.Empty;
            this.Name = name ?? string.Empty;
            this.Description = description ?? string.Empty;
            this.Requires = TemplateLists.Copy(requires);
            this.ActionPoints = actionPoints;
            this.Range = range;
            this.AreaRadius = areaRadius;
            this.Projectiles = projectiles;
            this.Duration = duration;
            this.DamageMultiplier = damageMultiplier <= 0f ? 1f : damageMultiplier;
            this.AddedEffect = addedEffect;
        }
    }
}
