using System.Text;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Statuses;

namespace Tactics.Runtime.Domain.Orbs
{
    /// <summary>
    /// Human-readable inspection of a base ability, linked supports, compatibility, and the modified result.
    /// </summary>
    public static class AbilityInspector
    {
        public static string Describe(GameCatalog catalog, AbilityDef definition, ModifiedAbility modified)
        {
            var sb = new StringBuilder();
            sb.Append("Base: ").Append(definition.name);
            sb.Append("  AP ").Append(definition.ap);
            sb.Append("  range ").Append(definition.range);
            sb.Append("  area ").Append(definition.aoe);
            sb.Append("  casts ").Append(definition.casts);
            sb.Append("\n").Append(definition.desc);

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

            var ability = modified.Ability;
            sb.Append("\nModified: AP ").Append(ability.ap);
            sb.Append("  range ").Append(ability.range);
            sb.Append("  area ").Append(ability.aoe);
            sb.Append("  casts ").Append(ability.casts);
            if (ability.damageMult != 1f)
            {
                sb.Append("  damage x").Append(ability.damageMult.ToString("0.##"));
            }

            foreach (var effect in ability.effects)
            {
                sb.Append("\nEffect ").Append(effect.type);
                if (effect.type == EffectKind.Damage || effect.type == EffectKind.Heal)
                {
                    sb.Append(" ").Append(effect.min).Append("-").Append(effect.max);
                }
                else if (effect.type == EffectKind.Status)
                {
                    string statusName = effect.status;
                    if (catalog != null && catalog.Statuses.TryGetValue(effect.status, out var status))
                    {
                        statusName = status.name;
                    }

                    sb.Append(" ").Append(statusName).Append(" (").Append(effect.dur + ability.durationBonus).Append(")");
                }
            }

            return sb.ToString();
        }
    }
}
