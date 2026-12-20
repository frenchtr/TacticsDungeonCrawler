using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Actors;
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
        private readonly Dictionary<IActorTemplate, CharacterOrbLoadout> characters = new Dictionary<IActorTemplate, CharacterOrbLoadout>(TemplateIdentity<IActorTemplate>.Instance);
        private readonly Dictionary<IActorTemplate, AbilityGrantLoadout> grants = new Dictionary<IActorTemplate, AbilityGrantLoadout>(TemplateIdentity<IActorTemplate>.Instance);
        private readonly List<IItemTemplate> abilityOrbPool = new List<IItemTemplate>();
        private readonly List<IItemTemplate> supportOrbPool = new List<IItemTemplate>();

        public IReadOnlyList<IItemTemplate> AbilityOrbPool => this.abilityOrbPool;
        public IReadOnlyList<IItemTemplate> SupportOrbPool => this.supportOrbPool;

        public PartyOrbLoadout(GameCatalog catalog)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public static PartyOrbLoadout CreateWithPools(GameCatalog catalog)
        {
            var loadout = new PartyOrbLoadout(catalog);
            for (int i = 0; i < catalog.ItemTemplates.Count; i++)
            {
                IItemTemplate item = catalog.ItemTemplates[i];
                if (item == null)
                {
                    continue;
                }

                if (item.Kind == ItemKind.AbilityGrant)
                {
                    loadout.abilityOrbPool.Add(item);
                }
                else if (item.Kind == ItemKind.SupportSocket)
                {
                    loadout.supportOrbPool.Add(item);
                }
            }

            loadout.abilityOrbPool.Sort(CompareItems);
            loadout.supportOrbPool.Sort(CompareItems);
            return loadout;
        }

        public static PartyOrbLoadout CreateSandbox(GameCatalog catalog)
        {
            PartyOrbLoadout loadout = CreateWithPools(catalog);
            IReadOnlyList<IActorTemplate> heroes = catalog.Slice3Heroes;
            for (int i = 0; i < heroes.Count; i++)
            {
                IActorTemplate hero = heroes[i];
                loadout.EnsureCharacter(hero);
                if (hero.StartingAbilityOrbs == null)
                {
                    continue;
                }

                for (int o = 0; o < hero.StartingAbilityOrbs.Length; o++)
                {
                    loadout.TryAssignAbility(hero, hero.StartingAbilityOrbs[o]);
                }
            }

            return loadout;
        }

        public CharacterOrbLoadout EnsureCharacter(IActorTemplate hero)
        {
            if (hero == null)
            {
                throw new ArgumentNullException(nameof(hero));
            }

            if (!this.characters.TryGetValue(hero, out CharacterOrbLoadout character))
            {
                character = new CharacterOrbLoadout(hero);
                this.characters[hero] = character;
            }

            if (!this.grants.ContainsKey(hero))
            {
                this.grants[hero] = new AbilityGrantLoadout();
            }

            return character;
        }

        public IReadOnlyList<Item> AbilityItems(IActorTemplate hero)
        {
            this.EnsureCharacter(hero);
            return this.grants[hero].AbilityItems;
        }

        public CharacterOrbLoadout Character(IActorTemplate hero)
        {
            return this.EnsureCharacter(hero);
        }

        public CompatibilityResult TryAssignAbility(IActorTemplate hero, IItemTemplate abilityOrb)
        {
            if (!this.IsAbilityOrb(abilityOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (!this.Contains(this.abilityOrbPool, abilityOrb))
            {
                return CompatibilityResult.Incompatible(abilityOrb.Name + " is already assigned.");
            }

            CharacterOrbLoadout character = this.EnsureCharacter(hero);
            if (character.AbilityOrbs.Count >= MaxAbilityOrbsPerCharacter)
            {
                return CompatibilityResult.Incompatible("This character already has " + MaxAbilityOrbsPerCharacter + " Ability Orbs.");
            }

            CompatibilityResult granted = this.grants[hero].TryGrant(abilityOrb.Create());
            if (!granted.IsCompatible)
            {
                return granted;
            }

            this.Remove(this.abilityOrbPool, abilityOrb);
            character.AbilityOrbs.Add(new EquippedAbilityOrb(abilityOrb));
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnassignAbility(IActorTemplate hero, IItemTemplate abilityOrb)
        {
            CharacterOrbLoadout character = this.EnsureCharacter(hero);
            EquippedAbilityOrb equipped = character.FindAbility(abilityOrb);
            if (equipped == null)
            {
                return CompatibilityResult.Incompatible("That Ability Orb is not assigned to this character.");
            }

            CompatibilityResult unequipped = this.grants[hero].TryUnequip(abilityOrb, out _);
            if (!unequipped.IsCompatible)
            {
                return unequipped;
            }

            for (int i = 0; i < equipped.SupportOrbs.Count; i++)
            {
                this.supportOrbPool.Add(equipped.SupportOrbs[i]);
            }

            character.AbilityOrbs.Remove(equipped);
            this.abilityOrbPool.Add(abilityOrb);
            this.abilityOrbPool.Sort(CompareItems);
            this.supportOrbPool.Sort(CompareItems);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryLinkSupport(IActorTemplate hero, IItemTemplate abilityOrb, IItemTemplate supportOrb)
        {
            if (!this.IsSupportOrb(supportOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Support Orb.");
            }

            if (!this.Contains(this.supportOrbPool, supportOrb))
            {
                return CompatibilityResult.Incompatible(supportOrb.Name + " is already linked.");
            }

            CharacterOrbLoadout character = this.EnsureCharacter(hero);
            EquippedAbilityOrb equipped = character.FindAbility(abilityOrb);
            if (equipped == null)
            {
                return CompatibilityResult.Incompatible("Assign an Ability Orb before linking supports.");
            }

            if (!this.IsAbilityOrb(abilityOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (equipped.SupportOrbs.Count >= Math.Min(MaxSupportOrbsPerAbility, abilityOrb.MaxSupportSockets))
            {
                return CompatibilityResult.Incompatible(abilityOrb.Name + " already has the maximum number of Support Orbs.");
            }

            if (supportOrb.SupportUniquePerAbility)
            {
                for (int i = 0; i < equipped.SupportOrbs.Count; i++)
                {
                    IItemTemplate linked = equipped.SupportOrbs[i];
                    if (TemplateIdentity<IItemTemplate>.Same(linked, supportOrb))
                    {
                        return CompatibilityResult.Incompatible(supportOrb.Name + " can only be linked once to an ability.");
                    }
                }
            }

            IAbilityTemplate ability = abilityOrb.GrantedAbility;
            CompatibilityResult compatibility = SupportCompatibility.Evaluate(ability, supportOrb);
            if (!compatibility.IsCompatible)
            {
                return compatibility;
            }

            CompatibilityResult linkResult = this.grants[hero].TryLinkSupport(abilityOrb, supportOrb.Create());
            if (!linkResult.IsCompatible)
            {
                return linkResult;
            }

            this.Remove(this.supportOrbPool, supportOrb);
            equipped.SupportOrbs.Add(supportOrb);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnlinkSupport(IActorTemplate hero, IItemTemplate abilityOrb, IItemTemplate supportOrb)
        {
            CharacterOrbLoadout character = this.EnsureCharacter(hero);
            EquippedAbilityOrb equipped = character.FindAbility(abilityOrb);
            if (equipped == null || !this.Contains(equipped.SupportOrbs, supportOrb))
            {
                return CompatibilityResult.Incompatible("That Support Orb is not linked to this ability.");
            }

            CompatibilityResult unlinked = this.grants[hero].TryUnlinkSupport(abilityOrb, supportOrb, out _);
            if (!unlinked.IsCompatible)
            {
                return unlinked;
            }

            this.Remove(equipped.SupportOrbs, supportOrb);
            this.supportOrbPool.Add(supportOrb);
            this.supportOrbPool.Sort(CompareItems);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult PreviewLink(IItemTemplate abilityOrb, IItemTemplate supportOrb)
        {
            if (!this.IsAbilityOrb(abilityOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Ability Orb.");
            }

            if (!this.IsSupportOrb(supportOrb))
            {
                return CompatibilityResult.Incompatible("Unknown Support Orb.");
            }

            return SupportCompatibility.Evaluate(abilityOrb.GrantedAbility, supportOrb);
        }

        public ModifiedAbility Compose(IActorTemplate hero, IItemTemplate abilityOrb)
        {
            EquippedAbilityOrb equipped = this.EnsureCharacter(hero).FindAbility(abilityOrb);
            if (equipped == null)
            {
                throw new InvalidOperationException("Ability Orb is not assigned: " + (abilityOrb != null ? abilityOrb.Id : string.Empty));
            }

            return this.ComposeEquipped(equipped);
        }

        public List<ModifiedAbility> ComposeCharacter(IActorTemplate hero)
        {
            var result = new List<ModifiedAbility>();
            foreach (EquippedAbilityOrb equipped in this.EnsureCharacter(hero).AbilityOrbs)
            {
                result.Add(this.ComposeEquipped(equipped));
            }

            return result;
        }

        public List<Ability> BuildAbilities(IActorTemplate hero)
        {
            var abilities = new List<Ability>();
            foreach (ModifiedAbility modified in this.ComposeCharacter(hero))
            {
                abilities.Add(modified.Runtime);
            }

            return abilities;
        }

        private ModifiedAbility ComposeEquipped(EquippedAbilityOrb equipped)
        {
            Item abilityItem = this.FindAbilityItem(equipped.AbilityOrb);
            IAbilityTemplate definition = abilityItem != null && abilityItem.GrantedAbility != null
                ? abilityItem.GrantedAbility
                : equipped.AbilityOrb.GrantedAbility;
            var supports = new List<IItemTemplate>();
            if (abilityItem != null)
            {
                for (int i = 0; i < abilityItem.LinkedSupports.Count; i++)
                {
                    supports.Add(abilityItem.LinkedSupports[i].Template);
                }
            }
            else
            {
                for (int i = 0; i < equipped.SupportOrbs.Count; i++)
                {
                    supports.Add(equipped.SupportOrbs[i]);
                }
            }

            return this.composer.Compose(definition, supports);
        }

        private Item FindAbilityItem(IItemTemplate abilityOrb)
        {
            foreach (KeyValuePair<IActorTemplate, AbilityGrantLoadout> pair in this.grants)
            {
                IReadOnlyList<Item> items = pair.Value.AbilityItems;
                for (int i = 0; i < items.Count; i++)
                {
                    if (TemplateIdentity<IItemTemplate>.Same(items[i].Template, abilityOrb))
                    {
                        return items[i];
                    }
                }
            }

            return null;
        }

        private bool IsAbilityOrb(IItemTemplate orb)
        {
            return orb != null && orb.Kind == ItemKind.AbilityGrant && this.catalog.Contains(orb);
        }

        private bool IsSupportOrb(IItemTemplate support)
        {
            return support != null && support.Kind == ItemKind.SupportSocket && this.catalog.Contains(support);
        }

        private bool Contains(IList<IItemTemplate> items, IItemTemplate item)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(items[i], item))
                {
                    return true;
                }
            }

            return false;
        }

        private void Remove(IList<IItemTemplate> items, IItemTemplate item)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(items[i], item))
                {
                    items.RemoveAt(i);
                    return;
                }
            }
        }

        private static int CompareItems(IItemTemplate left, IItemTemplate right)
        {
            string leftId = left != null ? left.Id : string.Empty;
            string rightId = right != null ? right.Id : string.Empty;
            return string.CompareOrdinal(leftId, rightId);
        }
    }
}
