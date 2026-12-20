using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;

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
            foreach (var pair in catalog.ItemTemplates)
            {
                if (pair.Value.Kind == ItemKind.AbilityGrant)
                {
                    loadout.abilityOrbPool.Add(pair.Key);
                }
                else if (pair.Value.Kind == ItemKind.SupportSocket)
                {
                    loadout.supportOrbPool.Add(pair.Key);
                }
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
                if (!catalog.ActorTemplates.TryGetValue(heroId, out var hero) || hero.StartingAbilityOrbIds == null)
                {
                    continue;
                }

                foreach (var orbId in hero.StartingAbilityOrbIds)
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
            if (!this.TryGetAbilityOrb(abilityOrbId, out var orb))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (!this.abilityOrbPool.Contains(abilityOrbId))
            {
                return CompatibilityResult.Incompatible($"{orb.Name} is already assigned.");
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
            if (!this.TryGetSupportOrb(supportOrbId, out var support))
            {
                return CompatibilityResult.Incompatible("Unknown Support Orb.");
            }

            if (!this.supportOrbPool.Contains(supportOrbId))
            {
                return CompatibilityResult.Incompatible($"{support.Name} is already linked.");
            }

            var character = this.EnsureCharacter(heroDefId);
            var equipped = character.FindAbility(abilityOrbId);
            if (equipped == null)
            {
                return CompatibilityResult.Incompatible("Assign an Ability Orb before linking supports.");
            }

            if (!this.TryGetAbilityOrb(abilityOrbId, out var abilityOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (equipped.SupportOrbIds.Count >= Math.Min(MaxSupportOrbsPerAbility, abilityOrb.MaxSupportSockets))
            {
                return CompatibilityResult.Incompatible($"{abilityOrb.Name} already has the maximum number of Support Orbs.");
            }

            if (support.SupportUniquePerAbility)
            {
                foreach (var linkedId in equipped.SupportOrbIds)
                {
                    if (linkedId == supportOrbId || (this.TryGetSupportOrb(linkedId, out var linked) && linked.Id == support.Id))
                    {
                        return CompatibilityResult.Incompatible($"{support.Name} can only be linked once to an ability.");
                    }
                }
            }

            var ability = this.catalog.AbilityTemplates[abilityOrb.GrantedAbilityId];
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
            if (!this.TryGetAbilityOrb(abilityOrbId, out var abilityOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (!this.TryGetSupportOrb(supportOrbId, out var support))
            {
                return CompatibilityResult.Incompatible("Unknown Support Orb.");
            }

            return SupportCompatibility.Evaluate(this.catalog.AbilityTemplates[abilityOrb.GrantedAbilityId], support);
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

        public List<Ability> BuildAbilities(string heroDefId)
        {
            var abilities = new List<Ability>();
            foreach (var modified in this.ComposeCharacter(heroDefId))
            {
                abilities.Add(modified.Runtime);
            }

            return abilities;
        }

        private ModifiedAbility ComposeEquipped(EquippedAbilityOrb equipped)
        {
            Item abilityItem = this.FindAbilityItem(equipped.AbilityOrbId);
            string abilityId = abilityItem != null && !string.IsNullOrEmpty(abilityItem.GrantedAbilityId)
                ? abilityItem.GrantedAbilityId
                : this.catalog.ItemTemplates[equipped.AbilityOrbId].GrantedAbilityId;
            var definition = this.catalog.AbilityTemplates[abilityId];
            var supports = new List<IItemTemplate>();
            if (abilityItem != null)
            {
                for (int i = 0; i < abilityItem.LinkedSupports.Count; i++)
                {
                    supports.Add(this.catalog.ItemTemplates[abilityItem.LinkedSupports[i].TemplateId]);
                }
            }
            else
            {
                foreach (var supportId in equipped.SupportOrbIds)
                {
                    supports.Add(this.catalog.ItemTemplates[supportId]);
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
            return this.catalog.ItemTemplates[abilityOrbId].Create();
        }

        private Item CreateSupportItem(string supportOrbId)
        {
            return this.catalog.ItemTemplates[supportOrbId].Create();
        }

        private bool TryGetAbilityOrb(string abilityOrbId, out IItemTemplate orb)
        {
            if (this.catalog.ItemTemplates.TryGetValue(abilityOrbId, out orb) && orb.Kind == ItemKind.AbilityGrant)
            {
                return true;
            }

            orb = null;
            return false;
        }

        private bool TryGetSupportOrb(string supportOrbId, out IItemTemplate support)
        {
            if (this.catalog.ItemTemplates.TryGetValue(supportOrbId, out support) && support.Kind == ItemKind.SupportSocket)
            {
                return true;
            }

            support = null;
            return false;
        }
    }
}
