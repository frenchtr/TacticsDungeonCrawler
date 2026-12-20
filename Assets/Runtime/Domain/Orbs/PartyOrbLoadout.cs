using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Entities;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Templates;

namespace Tactics.Runtime.Domain.Orbs
{
    /// <summary>
    /// Runtime orb assignment for a party. Ability and Support Orbs are equipped as items.
    /// </summary>
    public sealed class PartyOrbLoadout
    {
        public const int MaxAbilityOrbsPerCharacter = 4;
        public const int MaxSupportOrbsPerAbility = 4;

        private readonly GameCatalog catalog;
        private readonly AbilityComposer composer = new AbilityComposer();
        private readonly Dictionary<string, CharacterOrbLoadout> characters = new Dictionary<string, CharacterOrbLoadout>();
        private readonly Dictionary<string, AbilityGrantLoadout> grants = new Dictionary<string, AbilityGrantLoadout>();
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
            foreach (var heroId in new[] { "brakka_s3", "iona_s3", "vex_s3", "orin_s3" })
            {
                loadout.EnsureCharacter(heroId);
                if (!catalog.Heroes.TryGetValue(heroId, out var hero) || hero.startingAbilityOrbs == null)
                {
                    continue;
                }

                foreach (var orbId in hero.startingAbilityOrbs)
                {
                    loadout.TryAssignAbility(heroId, orbId);
                }
            }

            return loadout;
        }

        public CharacterOrbLoadout EnsureCharacter(string heroDefId)
        {
            if (!this.characters.TryGetValue(heroDefId, out var character))
            {
                character = new CharacterOrbLoadout(heroDefId);
                this.characters[heroDefId] = character;
            }

            if (!this.grants.ContainsKey(heroDefId))
            {
                this.grants[heroDefId] = new AbilityGrantLoadout();
            }

            return character;
        }

        public IReadOnlyList<Item> AbilityItems(string heroDefId)
        {
            this.EnsureCharacter(heroDefId);
            return this.grants[heroDefId].AbilityItems;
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

            CompatibilityResult granted = this.grants[heroDefId].TryGrant(this.CreateAbilityItem(abilityOrbId));
            if (!granted.IsCompatible)
            {
                return granted;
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

            CompatibilityResult unequipped = this.grants[heroDefId].TryUnequip(abilityOrbId, out _);
            if (!unequipped.IsCompatible)
            {
                return unequipped;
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

            CompatibilityResult linkResult = this.grants[heroDefId].TryLinkSupport(abilityOrbId, this.CreateSupportItem(supportOrbId));
            if (!linkResult.IsCompatible)
            {
                return linkResult;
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

            CompatibilityResult unlinked = this.grants[heroDefId].TryUnlinkSupport(abilityOrbId, supportOrbId, out _);
            if (!unlinked.IsCompatible)
            {
                return unlinked;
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
            Item abilityItem = this.FindAbilityItem(equipped.AbilityOrbId);
            string abilityId = abilityItem != null && !string.IsNullOrEmpty(abilityItem.GrantedAbilityId)
                ? abilityItem.GrantedAbilityId
                : this.catalog.AbilityOrbs[equipped.AbilityOrbId].abilityId;
            var definition = this.catalog.Abilities[abilityId];
            var supports = new List<SupportOrbDef>();
            if (abilityItem != null)
            {
                for (int i = 0; i < abilityItem.LinkedSupports.Count; i++)
                {
                    supports.Add(this.catalog.SupportOrbs[abilityItem.LinkedSupports[i].TemplateId]);
                }
            }
            else
            {
                foreach (var supportId in equipped.SupportOrbIds)
                {
                    supports.Add(this.catalog.SupportOrbs[supportId]);
                }
            }

            return this.composer.Compose(definition, supports);
        }

        private Item FindAbilityItem(string abilityOrbId)
        {
            foreach (var pair in this.grants)
            {
                IReadOnlyList<Item> items = pair.Value.AbilityItems;
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i].TemplateId == abilityOrbId)
                    {
                        return items[i];
                    }
                }
            }

            return null;
        }

        private Item CreateAbilityItem(string abilityOrbId)
        {
            if (this.catalog.ItemTemplates.TryGetValue(abilityOrbId, out IItemTemplate template))
            {
                return template.Create();
            }

            return ItemDefinition.FromAbilityOrb(this.catalog.AbilityOrbs[abilityOrbId]).Create();
        }

        private Item CreateSupportItem(string supportOrbId)
        {
            if (this.catalog.ItemTemplates.TryGetValue(supportOrbId, out IItemTemplate template))
            {
                return template.Create();
            }

            return ItemDefinition.FromSupportOrb(this.catalog.SupportOrbs[supportOrbId]).Create();
        }
    }
}
