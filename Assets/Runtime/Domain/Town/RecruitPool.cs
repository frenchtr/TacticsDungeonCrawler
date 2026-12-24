using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Runtime.Domain.Town
{
    /// <summary>
    /// Town recruit offers. New games draw a starting Party, then keep a changing offer list.
    /// </summary>
    public sealed class RecruitPool
    {
        public const int StartingPartySize = 4;
        public const int FirstTownOfferCount = 6;

        private readonly GameCatalog catalog;
        private readonly CombatRandom random;
        private readonly List<RecruitOffer> offers = new List<RecruitOffer>();
        private readonly HashSet<string> goneIds = new HashSet<string>();
        private readonly HashSet<string> usedNames = new HashSet<string>();
        private int nextRecruitNumber = 1;

        public RecruitPool(GameCatalog catalog, CombatRandom random)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public IReadOnlyList<RecruitOffer> Offers => this.offers;

        public void BeginNewGame(PartyModel party)
        {
            if (party == null)
            {
                throw new ArgumentNullException(nameof(party));
            }

            this.offers.Clear();
            this.goneIds.Clear();
            this.usedNames.Clear();
            this.nextRecruitNumber = 1;

            for (int i = 0; i < StartingPartySize; i++)
            {
                ICharacterTemplate recruit = this.Generate(
                    party,
                    false,
                    this.UsedPresetNames(party.PartyMembers),
                    this.UsedPortraitKeys(party.PartyMembers));
                CompatibilityResult joined = party.TryRecruit(recruit);
                if (!joined.IsCompatible)
                {
                    throw new InvalidOperationException(joined.Reason);
                }

                this.ApplyKit(party, recruit);
            }

            this.AddOffers(party, FirstTownOfferCount);
        }

        public void RememberGone(ICharacterTemplate character)
        {
            if (character == null || string.IsNullOrEmpty(character.Id))
            {
                return;
            }

            this.goneIds.Add(character.Id);
            this.RemoveOffer(character);
        }

        public void AdvanceAfterAdventure(PartyModel party)
        {
            if (party == null)
            {
                throw new ArgumentNullException(nameof(party));
            }

            for (int i = this.offers.Count - 1; i >= 0; i--)
            {
                RecruitOffer offer = this.offers[i];
                offer.AgeOneAdventure();
                if (offer.AdventuresRemaining <= 0)
                {
                    this.RememberGone(offer.Character);
                }
            }

            int added = this.random.Range(1, 3);
            this.AddOffers(party, added);
        }

        public CompatibilityResult TryRecruit(PartyModel party, ICharacterTemplate recruit)
        {
            if (party == null)
            {
                throw new ArgumentNullException(nameof(party));
            }

            RecruitOffer offer = this.FindOffer(recruit);
            if (offer == null || this.IsGone(recruit))
            {
                return CompatibilityResult.Incompatible("That Character cannot be recruited.");
            }

            CompatibilityResult joined = party.TryRecruit(recruit);
            if (!joined.IsCompatible)
            {
                return joined;
            }

            this.ApplyKit(party, recruit);
            this.offers.Remove(offer);
            return CompatibilityResult.Compatible();
        }

        public RecruitOffer FindOffer(ICharacterTemplate recruit)
        {
            if (recruit == null)
            {
                return null;
            }

            for (int i = 0; i < this.offers.Count; i++)
            {
                if (TemplateIdentity<ICharacterTemplate>.Same(this.offers[i].Character, recruit))
                {
                    return this.offers[i];
                }
            }

            return null;
        }

        private void AddOffers(PartyModel party, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (!this.HasUnusedOfferPreset())
                {
                    return;
                }

                ICharacterTemplate recruit = this.Generate(
                    party,
                    true,
                    this.UsedOfferPresetNames(),
                    this.UsedOfferPortraitKeys());
                int adventuresRemaining = this.random.Range(2, 4);
                this.offers.Add(new RecruitOffer(recruit, adventuresRemaining));
            }
        }

        private ICharacterTemplate Generate(
            PartyModel party,
            bool preferMissingRoles,
            HashSet<string> usedPresetNames,
            HashSet<string> usedPortraitKeys)
        {
            RecruitPreset preset = this.ChoosePreset(party, preferMissingRoles, usedPresetNames);
            string name = this.ChooseName();
            string portraitKey = this.ChoosePortrait(preset, usedPortraitKeys);
            string id = "recruit_" + this.nextRecruitNumber;
            this.nextRecruitNumber++;

            IItemTemplate[] equipment = this.ResolveItems(preset.EquipmentIds);
            IItemTemplate[] abilityOrbs = this.ResolveItems(preset.AbilityOrbIds);
            return new CatalogCharacterTemplate(
                id,
                name,
                preset.Name,
                preset.Role,
                string.Empty,
                preset.Color,
                1f,
                0,
                preset.MaxMana,
                preset.Power,
                preset.Toughness,
                preset.Speed,
                preset.Armor,
                preset.MoveRange,
                preset.Initiative,
                preset.AttackRange,
                equipment,
                Array.Empty<Tactics.Runtime.Domain.Conditions.IConditionTemplate>(),
                abilityOrbs,
                Array.Empty<IAbilityLoadout>(),
                portraitKey);
        }

        private RecruitPreset ChoosePreset(PartyModel party, bool preferMissingRoles, HashSet<string> usedPresetNames)
        {
            var available = new List<RecruitPreset>();
            for (int i = 0; i < RecruitPresets.All.Length; i++)
            {
                RecruitPreset preset = RecruitPresets.All[i];
                if (usedPresetNames == null || !usedPresetNames.Contains(preset.Name))
                {
                    available.Add(preset);
                }
            }

            if (available.Count == 0)
            {
                throw new InvalidOperationException("No unused Preset remains for this Recruit draw.");
            }

            if (preferMissingRoles)
            {
                var missing = new List<RecruitPreset>();
                for (int i = 0; i < available.Count; i++)
                {
                    RecruitPreset preset = available[i];
                    if (!this.PartyHasRole(party, preset.Role))
                    {
                        missing.Add(preset);
                    }
                }

                if (missing.Count > 0)
                {
                    return missing[this.random.Range(0, missing.Count)];
                }
            }

            return available[this.random.Range(0, available.Count)];
        }

        private string ChoosePortrait(RecruitPreset preset, HashSet<string> usedPortraitKeys)
        {
            if (preset == null || preset.PortraitKeys == null || preset.PortraitKeys.Length == 0)
            {
                throw new InvalidOperationException("Recruit Preset is missing a fitting portrait.");
            }

            var unused = new List<string>();
            for (int i = 0; i < preset.PortraitKeys.Length; i++)
            {
                string portraitKey = preset.PortraitKeys[i];
                if (usedPortraitKeys == null || !usedPortraitKeys.Contains(portraitKey))
                {
                    unused.Add(portraitKey);
                }
            }

            if (unused.Count > 0)
            {
                return unused[this.random.Range(0, unused.Count)];
            }

            return preset.PortraitKeys[this.random.Range(0, preset.PortraitKeys.Length)];
        }

        private bool HasUnusedOfferPreset()
        {
            HashSet<string> usedPresetNames = this.UsedOfferPresetNames();
            for (int i = 0; i < RecruitPresets.All.Length; i++)
            {
                if (!usedPresetNames.Contains(RecruitPresets.All[i].Name))
                {
                    return true;
                }
            }

            return false;
        }

        private HashSet<string> UsedOfferPresetNames()
        {
            var used = new HashSet<string>();
            for (int i = 0; i < this.offers.Count; i++)
            {
                ICharacterTemplate character = this.offers[i].Character;
                if (character != null && !string.IsNullOrEmpty(character.PresetName))
                {
                    used.Add(character.PresetName);
                }
            }

            return used;
        }

        private HashSet<string> UsedOfferPortraitKeys()
        {
            var characters = new List<ICharacterTemplate>();
            for (int i = 0; i < this.offers.Count; i++)
            {
                characters.Add(this.offers[i].Character);
            }

            return this.UsedPortraitKeys(characters);
        }

        private HashSet<string> UsedPresetNames(IReadOnlyList<ICharacterTemplate> characters)
        {
            var used = new HashSet<string>();
            if (characters == null)
            {
                return used;
            }

            for (int i = 0; i < characters.Count; i++)
            {
                ICharacterTemplate character = characters[i];
                if (character != null && !string.IsNullOrEmpty(character.PresetName))
                {
                    used.Add(character.PresetName);
                }
            }

            return used;
        }

        private HashSet<string> UsedPortraitKeys(IReadOnlyList<ICharacterTemplate> characters)
        {
            var used = new HashSet<string>();
            if (characters == null)
            {
                return used;
            }

            for (int i = 0; i < characters.Count; i++)
            {
                CatalogCharacterTemplate catalogCharacter = characters[i] as CatalogCharacterTemplate;
                if (catalogCharacter != null && !string.IsNullOrEmpty(catalogCharacter.PortraitKey))
                {
                    used.Add(catalogCharacter.PortraitKey);
                }
            }

            return used;
        }

        private bool PartyHasRole(PartyModel party, string role)
        {
            if (party == null)
            {
                return false;
            }

            IReadOnlyList<ICharacterTemplate> members = party.PartyMembers;
            for (int i = 0; i < members.Count; i++)
            {
                ICharacterTemplate member = members[i];
                if (member != null && string.Equals(member.Roles, role, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private string ChooseName()
        {
            var available = new List<string>();
            for (int i = 0; i < RecruitPresets.Names.Length; i++)
            {
                string name = RecruitPresets.Names[i];
                if (!this.usedNames.Contains(name))
                {
                    available.Add(name);
                }
            }

            if (available.Count == 0)
            {
                string fallback = "Recruit " + this.nextRecruitNumber;
                this.usedNames.Add(fallback);
                return fallback;
            }

            string chosen = available[this.random.Range(0, available.Count)];
            this.usedNames.Add(chosen);
            return chosen;
        }

        private IItemTemplate[] ResolveItems(string[] ids)
        {
            if (ids == null || ids.Length == 0)
            {
                return Array.Empty<IItemTemplate>();
            }

            var items = new IItemTemplate[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                items[i] = CatalogFind.Item(this.catalog, ids[i]);
                if (items[i] == null)
                {
                    throw new InvalidOperationException("Recruit kit is missing Item '" + ids[i] + "'.");
                }
            }

            return items;
        }

        private void ApplyKit(PartyModel party, ICharacterTemplate recruit)
        {
            party.ApplyStartingKit(recruit);
            RecruitPreset preset = this.FindPreset(recruit.PresetName);
            if (preset == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(preset.SupportOrbId))
            {
                party.ApplyStartingSupport(
                    recruit,
                    CatalogFind.Item(this.catalog, preset.SupportAbilityOrbId),
                    CatalogFind.Item(this.catalog, preset.SupportOrbId));
            }

            if (!string.IsNullOrEmpty(preset.PassiveOrbId))
            {
                party.ApplyStartingPassive(recruit, CatalogFind.Item(this.catalog, preset.PassiveOrbId));
            }
        }

        private RecruitPreset FindPreset(string presetName)
        {
            for (int i = 0; i < RecruitPresets.All.Length; i++)
            {
                if (RecruitPresets.All[i].Name == presetName)
                {
                    return RecruitPresets.All[i];
                }
            }

            return null;
        }

        private bool IsGone(ICharacterTemplate character)
        {
            return character != null && this.goneIds.Contains(character.Id);
        }

        private void RemoveOffer(ICharacterTemplate character)
        {
            for (int i = this.offers.Count - 1; i >= 0; i--)
            {
                if (TemplateIdentity<ICharacterTemplate>.Same(this.offers[i].Character, character)
                    || (character != null && this.offers[i].Character != null && this.offers[i].Character.Id == character.Id))
                {
                    this.offers.RemoveAt(i);
                }
            }
        }
    }
}
