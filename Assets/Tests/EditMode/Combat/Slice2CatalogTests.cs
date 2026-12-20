using System;
using NUnit.Framework;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Catalog;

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
            var encounter = catalog.Encounters["slice1"];

            // Then
            Assert.AreEqual(2, encounter.heroes.Length);
            Assert.AreEqual("brakka_s1", encounter.heroes[0].id);
            Assert.AreEqual("vex_s1", encounter.heroes[1].id);
            Assert.IsFalse(encounter.statuses);
            Assert.IsFalse(encounter.supports);
            Assert.IsFalse(encounter.passives);
            Assert.IsFalse(encounter.equipment);
            CollectionAssert.AreEqual(Array.Empty<string>(), AbilityIds(catalog.Heroes["brakka_s1"]));
            CollectionAssert.AreEqual(Array.Empty<string>(), AbilityIds(catalog.Heroes["vex_s1"]));
            Assert.AreEqual(1, catalog.Heroes["brakka_s1"].attackRange);
            Assert.AreEqual(5, catalog.Heroes["vex_s1"].attackRange);
            Assert.IsTrue(catalog.Abilities.ContainsKey("attack"));
            Assert.IsTrue(catalog.Abilities.ContainsKey("defend"));
            Assert.AreEqual("Defending", catalog.Statuses["guard"].name);
        }

        [Test]
        public void GivenSlice2Catalog_WhenLoaded_ThenPartyHasFourDistinctRolesWithoutOrbSystems()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            var encounterA = catalog.Encounters["slice2a"];
            var encounterB = catalog.Encounters["slice2b"];

            // Then
            Assert.AreEqual(4, encounterA.heroes.Length);
            Assert.AreEqual(4, encounterB.heroes.Length);
            Assert.IsTrue(encounterA.statuses);
            Assert.IsTrue(encounterB.statuses);
            Assert.IsFalse(encounterA.supports);
            Assert.IsFalse(encounterA.passives);
            Assert.IsFalse(encounterA.equipment);
            Assert.IsFalse(encounterA.telegraphs);
            Assert.IsFalse(encounterB.supports);
            Assert.IsFalse(encounterB.passives);
            Assert.IsFalse(encounterB.equipment);
            Assert.AreEqual("Warrior", catalog.Heroes["brakka_s2"].cls);
            Assert.AreEqual("Cleric", catalog.Heroes["iona_s2"].cls);
            Assert.AreEqual("Rogue", catalog.Heroes["vex_s2"].cls);
            Assert.AreEqual("Mage", catalog.Heroes["orin_s2"].cls);
            Assert.AreEqual(1, catalog.Heroes["brakka_s2"].abilities.Length);
            Assert.AreEqual(2, catalog.Heroes["iona_s2"].abilities.Length);
            Assert.AreEqual(2, catalog.Heroes["vex_s2"].abilities.Length);
            Assert.AreEqual(3, catalog.Heroes["orin_s2"].abilities.Length);
            Assert.AreEqual(0, catalog.Heroes["brakka_s2"].equipment.Length);
            Assert.AreEqual(0, catalog.Heroes["iona_s2"].passives.Length);
            Assert.AreEqual("bruiser", catalog.Enemies["bruiser"].ai);
            Assert.AreEqual("skirmisher", catalog.Enemies["skirmisher"].ai);
            Assert.AreEqual("caster", catalog.Enemies["caster"].ai);
        }

        private static string[] AbilityIds(HeroDef hero)
        {
            var ids = new string[hero.abilities.Length];
            for (int i = 0; i < hero.abilities.Length; i++)
            {
                ids[i] = hero.abilities[i].id;
            }

            return ids;
        }
    }
}
