using System.Text;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;

namespace Tactics.Runtime.Domain.Orbs
{
    /// <summary>
    /// Human-readable inspection of a base ability, linked supports, compatibility, and the modified result.
    /// </summary>
    public static class AbilityInspector
    {
        public static string Describe(GameCatalog catalog, IAbilityTemplate definition, ModifiedAbility modified)
        {
            var sb = new StringBuilder();
            sb.Append("Base: ").Append(definition.Name);
            sb.Append("  AP ").Append(definition.ActionPoints);
            sb.Append("  range ").Append(definition.Range);
            sb.Append("  area ").Append(definition.AreaRadius);
            sb.Append("  casts ").Append(definition.Casts);
            sb.Append("\n").Append(definition.Description);

            if (modified.LinkedSupportNames.Count == 0)
            {
                sb.Append("\nSupports: none");
            }
            else
            {
                sb.Append("\nSupports: ").Append(string.Join(", ", modified.LinkedSupportNames));
            }

            for (int i = 0; i < modified.LinkedSupportIds.Count; i++)
            {
                var result = i < modified.Compatibility.Count ? modified.Compatibility[i] : CompatibilityResult.Compatible();
                sb.Append("\n- ").Append(modified.LinkedSupportNames[i]).Append(": ");
                sb.Append(result.IsCompatible ? "compatible" : result.Reason);
            }

            Ability ability = modified.Runtime;
            sb.Append("\nModified: AP ").Append(ability.ActionPoints);
            sb.Append("  range ").Append(ability.Range);
            sb.Append("  area ").Append(ability.AreaRadius);
            sb.Append("  casts ").Append(ability.Casts);
            if (ability.DamageMultiplier != 1f)
            {
                sb.Append("  damage x").Append(ability.DamageMultiplier.ToString("0.##"));
            }

            foreach (IEffectTemplate effect in ability.Effects)
            {
                sb.Append("\nEffect ").Append(effect.Kind);
                if (effect.Kind == EffectKind.Damage || effect.Kind == EffectKind.Heal)
                {
                    sb.Append(" ").Append(effect.Min).Append("-").Append(effect.Max);
                }
                else if (effect.Kind == EffectKind.Status)
                {
                    string statusName = effect.StatusId;
                    if (catalog != null && catalog.StatusTemplates.TryGetValue(effect.StatusId, out var status))
                    {
                        statusName = status.Name;
                    }

                    sb.Append(" ").Append(statusName).Append(" (").Append(effect.Duration + ability.DurationBonus).Append(")");
                }
            }

            return sb.ToString();
        }
    }
}
