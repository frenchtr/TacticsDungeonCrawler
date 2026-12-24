using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Town;

namespace Tactics.Tests.EditMode.Town
{
    public class RecruitPoolTests
    {
        [Test]
        public void GivenNewGame_WhenStartingPartyAndFirstTownOffersAreDrawn_ThenPresetsAreUniqueAndPortraitsFitEachPreset()
        {
            // Given
            var catalog = new GameCatalog();

            for (int seed = 1; seed <= 20; seed++)
            {
                var randomSource = new Random(seed);
                var session = new GameSession(
                    catalog,
                    new CombatRandom((minInclusive, maxExclusive) => randomSource.Next(minInclusive, maxExclusive)));

                // When
                IReadOnlyList<ICharacterTemplate> partyMembers = session.Party.PartyMembers;
                IReadOnlyList<RecruitOffer> offers = session.Town.ListRecruits();

                // Then
                Assert.AreEqual(RecruitPool.StartingPartySize, partyMembers.Count, "Seed " + seed + " starting Party size.");
                Assert.AreEqual(RecruitPool.FirstTownOfferCount, offers.Count, "Seed " + seed + " first Town offer count.");
                this.AssertUniquePresetsAndFittingPortraits(partyMembers, "starting Party", seed);

                var offerCharacters = new List<ICharacterTemplate>();
                for (int i = 0; i < offers.Count; i++)
                {
                    offerCharacters.Add(offers[i].Character);
                }

                this.AssertUniquePresetsAndFittingPortraits(offerCharacters, "first Town offers", seed);
            }
        }

        private void AssertUniquePresetsAndFittingPortraits(
            IReadOnlyList<ICharacterTemplate> characters,
            string drawName,
            int seed)
        {
            var usedPresets = new HashSet<string>();
            for (int i = 0; i < characters.Count; i++)
            {
                ICharacterTemplate character = characters[i];
                Assert.IsNotNull(character, "Seed " + seed + " " + drawName + " Character " + i + ".");
                Assert.IsFalse(
                    string.IsNullOrEmpty(character.PresetName),
                    "Seed " + seed + " " + drawName + " Character " + i + " is missing a Preset.");
                Assert.IsTrue(
                    usedPresets.Add(character.PresetName),
                    "Seed " + seed + " " + drawName + " drew Preset " + character.PresetName + " more than once.");
                this.AssertPortraitFitsPreset(character, seed, drawName);
            }
        }

        private void AssertPortraitFitsPreset(ICharacterTemplate character, int seed, string drawName)
        {
            RecruitPreset preset = this.FindPreset(character.PresetName);
            Assert.IsNotNull(preset, "Seed " + seed + " " + drawName + " Preset " + character.PresetName + " is unknown.");

            CatalogCharacterTemplate catalogCharacter = character as CatalogCharacterTemplate;
            Assert.IsNotNull(
                catalogCharacter,
                "Seed " + seed + " " + drawName + " Character " + character.DisplayName + " has no portrait key.");

            bool fits = false;
            for (int i = 0; i < preset.PortraitKeys.Length; i++)
            {
                if (preset.PortraitKeys[i] == catalogCharacter.PortraitKey)
                {
                    fits = true;
                    break;
                }
            }

            Assert.IsTrue(
                fits,
                "Seed "
                    + seed
                    + " "
                    + drawName
                    + " portrait "
                    + catalogCharacter.PortraitKey
                    + " does not fit Preset "
                    + preset.Name
                    + ".");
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
    }
}
