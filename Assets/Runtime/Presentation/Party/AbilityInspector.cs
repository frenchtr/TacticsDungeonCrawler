using System.Text;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Party;

using Tactics.Runtime.Domain.Party.Orbs;

namespace Tactics.Runtime.Presentation.Party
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
            if (definition.ManaCost > 0)
            {
                sb.Append("  ").Append(definition.ManaCost).Append(" Mana");
            }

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

            for (int i = 0; i < modified.LinkedSupports.Count; i++)
            {
                var result = i < modified.Compatibility.Count ? modified.Compatibility[i] : CompatibilityResult.Compatible();
                sb.Append("\n- ").Append(modified.LinkedSupportNames[i]).Append(": ");
                sb.Append(result.IsCompatible ? "compatible" : result.Reason);
            }

            Ability ability = modified.Runtime;
            sb.Append("\nModified: AP ").Append(ability.ActionPoints);
            if (ability.ManaCost > 0)
            {
                sb.Append("  ").Append(ability.ManaCost).Append(" Mana");
            }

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
                else if (effect.Kind == EffectKind.Condition)
                {
                    string statusName = effect.Condition != null ? effect.Condition.Name : "condition";

                    sb.Append(" ").Append(statusName).Append(" (").Append(effect.Duration + ability.DurationBonus).Append(")");
                }
            }

            return sb.ToString();
        }
    }
}
