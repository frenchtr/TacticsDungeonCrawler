using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Data;

namespace Tactics.Runtime.Domain.Orbs
{
    /// <summary>
    /// Runtime orb assignment for a party. Authored orb definitions stay in the catalog.
    /// </summary>
    public sealed class PartyOrbLoadout
    {
        public const int MaxAbilityOrbsPerCharacter = 4;
        public const int MaxSupportOrbsPerAbility = 4;

        private readonly GameCatalog catalog;
        private readonly AbilityComposer composer = new AbilityComposer();
        private readonly Dictionary<string, CharacterOrbLoadout> characters = new Dictionary<string, CharacterOrbLoadout>();
        private readonly List<string> abilityOrbPool = new List<string>();
        private readonly List<string> supportOrbPool = new List<string>();

        public IReadOnlyList<string> AbilityOrbPool => this.abilityOrbPool;
        public IReadOnlyList<string> SupportOrbPool => this.supportOrbPool;

        public PartyOrbLoadout(GameCatalog catalog)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public static PartyOrbLoadout CreateWithPools(GameCatalog catalog)
        {
            var loadout = new PartyOrbLoadout(catalog);
            foreach (var id in catalog.AbilityOrbs.Keys)
            {
                loadout.abilityOrbPool.Add(id);
            }

            foreach (var id in catalog.SupportOrbs.Keys)
            {
                loadout.supportOrbPool.Add(id);
            }

            loadout.abilityOrbPool.Sort(StringComparer.Ordinal);
            loadout.supportOrbPool.Sort(StringComparer.Ordinal);
            return loadout;
        }

        public static PartyOrbLoadout CreateSandbox(GameCatalog catalog)
        {
            var loadout = CreateWithPools(catalog);
            loadout.EnsureCharacter("brakka_s3");
            loadout.EnsureCharacter("iona_s3");
            loadout.EnsureCharacter("vex_s3");
            loadout.EnsureCharacter("orin_s3");

            loadout.TryAssignAbility("brakka_s3", "orb_heavy_strike");
            loadout.TryAssignAbility("brakka_s3", "orb_challenge");
            loadout.TryLinkSupport("brakka_s3", "orb_heavy_strike", "support_increased_damage");
            loadout.TryAssignAbility("iona_s3", "orb_healing_light");
            loadout.TryAssignAbility("iona_s3", "orb_ward");
            loadout.TryLinkSupport("iona_s3", "orb_healing_light", "support_extended_range");
            loadout.TryAssignAbility("vex_s3", "orb_shadowstep");
            loadout.TryAssignAbility("vex_s3", "orb_hamstring");
            loadout.TryAssignAbility("orin_s3", "orb_fireball");
            loadout.TryAssignAbility("orin_s3", "orb_frost_nova");
            loadout.TryLinkSupport("orin_s3", "orb_fireball", "support_increased_area");
            loadout.TryLinkSupport("orin_s3", "orb_fireball", "support_burning");
            loadout.TryLinkSupport("orin_s3", "orb_frost_nova", "support_reduced_cost");
            return loadout;
        }

        public CharacterOrbLoadout EnsureCharacter(string heroDefId)
        {
            if (!this.characters.TryGetValue(heroDefId, out var character))
            {
                character = new CharacterOrbLoadout(heroDefId);
                this.characters[heroDefId] = character;
            }

            return character;
        }

        public CharacterOrbLoadout Character(string heroDefId)
        {
            return this.EnsureCharacter(heroDefId);
        }

        public CompatibilityResult TryAssignAbility(string heroDefId, string abilityOrbId)
        {
            if (!this.catalog.AbilityOrbs.TryGetValue(abilityOrbId, out var orb))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (!this.abilityOrbPool.Contains(abilityOrbId))
            {
                return CompatibilityResult.Incompatible($"{orb.name} is already assigned.");
            }

            var character = this.EnsureCharacter(heroDefId);
            if (character.AbilityOrbs.Count >= MaxAbilityOrbsPerCharacter)
            {
                return CompatibilityResult.Incompatible("This character already has " + MaxAbilityOrbsPerCharacter + " Ability Orbs.");
            }

            this.abilityOrbPool.Remove(abilityOrbId);
            character.AbilityOrbs.Add(new EquippedAbilityOrb(abilityOrbId));
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnassignAbility(string heroDefId, string abilityOrbId)
        {
            var character = this.EnsureCharacter(heroDefId);
            var equipped = character.FindAbility(abilityOrbId);
            if (equipped == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not assigned to this character.");
            }

            foreach (var supportId in equipped.SupportOrbIds)
            {
                this.supportOrbPool.Add(supportId);
            }

            character.AbilityOrbs.Remove(equipped);
            this.abilityOrbPool.Add(abilityOrbId);
            this.abilityOrbPool.Sort(StringComparer.Ordinal);
            this.supportOrbPool.Sort(StringComparer.Ordinal);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryLinkSupport(string heroDefId, string abilityOrbId, string supportOrbId)
        {
            if (!this.catalog.SupportOrbs.TryGetValue(supportOrbId, out var support))
            {
                return CompatibilityResult.Incompatible("Unknown Support Orb.");
            }

            if (!this.supportOrbPool.Contains(supportOrbId))
            {
                return CompatibilityResult.Incompatible($"{support.name} is already linked.");
            }

            var character = this.EnsureCharacter(heroDefId);
            var equipped = character.FindAbility(abilityOrbId);
            if (equipped == null)
            {
                return CompatibilityResult.Incompatible("Assign an Ability Orb before linking supports.");
            }

            if (!this.catalog.AbilityOrbs.TryGetValue(abilityOrbId, out var abilityOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (equipped.SupportOrbIds.Count >= Math.Min(MaxSupportOrbsPerAbility, abilityOrb.maxSupports))
            {
                return CompatibilityResult.Incompatible($"{abilityOrb.name} already has the maximum number of Support Orbs.");
            }

            if (support.uniquePerAbility)
            {
                foreach (var linkedId in equipped.SupportOrbIds)
                {
                    if (linkedId == supportOrbId || (this.catalog.SupportOrbs.TryGetValue(linkedId, out var linked) && linked.id == support.id))
                    {
                        return CompatibilityResult.Incompatible($"{support.name} can only be linked once to an ability.");
                    }
                }
            }

            var ability = this.catalog.Abilities[abilityOrb.abilityId];
            var compatibility = SupportCompatibility.Evaluate(ability, support);
            if (!compatibility.IsCompatible)
            {
                return compatibility;
            }

            this.supportOrbPool.Remove(supportOrbId);
            equipped.SupportOrbIds.Add(supportOrbId);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnlinkSupport(string heroDefId, string abilityOrbId, string supportOrbId)
        {
            var character = this.EnsureCharacter(heroDefId);
            var equipped = character.FindAbility(abilityOrbId);
            if (equipped == null || !equipped.SupportOrbIds.Contains(supportOrbId))
            {
                return CompatibilityResult.Incompatible("That Support Orb is not linked to this ability.");
            }

            equipped.SupportOrbIds.Remove(supportOrbId);
            this.supportOrbPool.Add(supportOrbId);
            this.supportOrbPool.Sort(StringComparer.Ordinal);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult PreviewLink(string abilityOrbId, string supportOrbId)
        {
            if (!this.catalog.AbilityOrbs.TryGetValue(abilityOrbId, out var abilityOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (!this.catalog.SupportOrbs.TryGetValue(supportOrbId, out var support))
            {
                return CompatibilityResult.Incompatible("Unknown Support Orb.");
            }

            return SupportCompatibility.Evaluate(this.catalog.Abilities[abilityOrb.abilityId], support);
        }

        public ModifiedAbility Compose(string heroDefId, string abilityOrbId)
        {
            var equipped = this.EnsureCharacter(heroDefId).FindAbility(abilityOrbId);
            if (equipped == null)
            {
                throw new InvalidOperationException("Ability Orb is not assigned: " + abilityOrbId);
            }

            return this.ComposeEquipped(equipped);
        }

        public List<ModifiedAbility> ComposeCharacter(string heroDefId)
        {
            var result = new List<ModifiedAbility>();
            foreach (var equipped in this.EnsureCharacter(heroDefId).AbilityOrbs)
            {
                result.Add(this.ComposeEquipped(equipped));
            }

            return result;
        }

        public List<AbilityDef> BuildAbilities(string heroDefId)
        {
            var abilities = new List<AbilityDef>();
            foreach (var modified in this.ComposeCharacter(heroDefId))
            {
                abilities.Add(modified.Ability);
            }

            return abilities;
        }

        private ModifiedAbility ComposeEquipped(EquippedAbilityOrb equipped)
        {
            var orb = this.catalog.AbilityOrbs[equipped.AbilityOrbId];
            var definition = this.catalog.Abilities[orb.abilityId];
            var supports = new List<SupportOrbDef>();
            foreach (var supportId in equipped.SupportOrbIds)
            {
                supports.Add(this.catalog.SupportOrbs[supportId]);
            }

            return this.composer.Compose(definition, supports);
        }
    }
}
