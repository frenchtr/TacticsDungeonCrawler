using System;
using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Encounters;

namespace Tactics.Tests.EditMode.Combat
{
    public class Slice2CatalogTests
    {
        [Test]
        public void GivenSlice1Catalog_WhenLoaded_ThenFoundationEncounterRemainsIntact()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            IEncounterTemplate encounter = CatalogFind.Encounter(catalog, "slice1");

            // Then
            Assert.AreEqual(2, encounter.PartyMembers.Length);
            Assert.AreEqual("brakka_s1", encounter.PartyMembers[0].Character.Id);
            Assert.AreEqual("vex_s1", encounter.PartyMembers[1].Character.Id);
            Assert.IsFalse(encounter.Conditions);
            Assert.IsFalse(encounter.Supports);
            Assert.IsFalse(encounter.Passives);
            Assert.IsFalse(encounter.Equipment);
            CollectionAssert.AreEqual(Array.Empty<string>(), AbilityIds(CatalogFind.Character(catalog, "brakka_s1")));
            CollectionAssert.AreEqual(Array.Empty<string>(), AbilityIds(CatalogFind.Character(catalog, "vex_s1")));
            Assert.AreEqual(1, CatalogFind.Character(catalog, "brakka_s1").AttackRange);
            Assert.AreEqual(5, CatalogFind.Character(catalog, "vex_s1").AttackRange);
            Assert.IsTrue(CatalogFind.Ability(catalog, "attack") != null);
            Assert.IsTrue(CatalogFind.Ability(catalog, "defend") != null);
            Assert.AreEqual("Defending", CatalogFind.Condition(catalog, "guard").Name);
        }

        [Test]
        public void GivenSlice2Catalog_WhenLoaded_ThenPartyHasFourDistinctRolesWithoutOrbSystems()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            IEncounterTemplate encounterA = CatalogFind.Encounter(catalog, "slice2a");
            IEncounterTemplate encounterB = CatalogFind.Encounter(catalog, "slice2b");

            // Then
            Assert.AreEqual(4, encounterA.PartyMembers.Length);
            Assert.AreEqual(4, encounterB.PartyMembers.Length);
            Assert.IsTrue(encounterA.Conditions);
            Assert.IsTrue(encounterB.Conditions);
            Assert.IsFalse(encounterA.Supports);
            Assert.IsFalse(encounterA.Passives);
            Assert.IsFalse(encounterA.Equipment);
            Assert.IsFalse(encounterA.Telegraphs);
            Assert.IsFalse(encounterB.Supports);
            Assert.IsFalse(encounterB.Passives);
            Assert.IsFalse(encounterB.Equipment);
            Assert.AreEqual("Warrior", CatalogFind.Character(catalog, "brakka_s2").PresetName);
            Assert.AreEqual("Cleric", CatalogFind.Character(catalog, "iona_s2").PresetName);
            Assert.AreEqual("Rogue", CatalogFind.Character(catalog, "vex_s2").PresetName);
            Assert.AreEqual("Mage", CatalogFind.Character(catalog, "orin_s2").PresetName);
            Assert.AreEqual(1, CatalogFind.Character(catalog, "brakka_s2").Abilities.Length);
            Assert.AreEqual(2, CatalogFind.Character(catalog, "iona_s2").Abilities.Length);
            Assert.AreEqual(2, CatalogFind.Character(catalog, "vex_s2").Abilities.Length);
            Assert.AreEqual(3, CatalogFind.Character(catalog, "orin_s2").Abilities.Length);
            Assert.AreEqual(0, CatalogFind.Character(catalog, "brakka_s2").Equipment.Length);
            Assert.AreEqual(0, CatalogFind.Character(catalog, "iona_s2").Passives.Length);
            Assert.AreEqual("bruiser", CatalogFind.Character(catalog, "bruiser").Ai);
            Assert.AreEqual("skirmisher", CatalogFind.Character(catalog, "skirmisher").Ai);
            Assert.AreEqual("caster", CatalogFind.Character(catalog, "caster").Ai);
        }

        private static string[] AbilityIds(ICharacterTemplate partyMember)
        {
            IAbilityLoadout[] abilities = partyMember.Abilities ?? Array.Empty<IAbilityLoadout>();
            var ids = new string[abilities.Length];
            for (int i = 0; i < abilities.Length; i++)
            {
                ids[i] = abilities[i].Ability.Id;
            }

            return ids;
        }
    }
}
