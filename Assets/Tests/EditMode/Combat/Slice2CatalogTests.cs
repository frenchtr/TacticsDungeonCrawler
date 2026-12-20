using System;
using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Actors;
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
            Assert.AreEqual(2, encounter.Heroes.Length);
            Assert.AreEqual("brakka_s1", encounter.Heroes[0].Actor.Id);
            Assert.AreEqual("vex_s1", encounter.Heroes[1].Actor.Id);
            Assert.IsFalse(encounter.Statuses);
            Assert.IsFalse(encounter.Supports);
            Assert.IsFalse(encounter.Passives);
            Assert.IsFalse(encounter.Equipment);
            CollectionAssert.AreEqual(Array.Empty<string>(), AbilityIds(CatalogFind.Actor(catalog, "brakka_s1")));
            CollectionAssert.AreEqual(Array.Empty<string>(), AbilityIds(CatalogFind.Actor(catalog, "vex_s1")));
            Assert.AreEqual(1, CatalogFind.Actor(catalog, "brakka_s1").AttackRange);
            Assert.AreEqual(5, CatalogFind.Actor(catalog, "vex_s1").AttackRange);
            Assert.IsTrue(CatalogFind.Ability(catalog, "attack") != null);
            Assert.IsTrue(CatalogFind.Ability(catalog, "defend") != null);
            Assert.AreEqual("Defending", CatalogFind.Status(catalog, "guard").Name);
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
            Assert.AreEqual(4, encounterA.Heroes.Length);
            Assert.AreEqual(4, encounterB.Heroes.Length);
            Assert.IsTrue(encounterA.Statuses);
            Assert.IsTrue(encounterB.Statuses);
            Assert.IsFalse(encounterA.Supports);
            Assert.IsFalse(encounterA.Passives);
            Assert.IsFalse(encounterA.Equipment);
            Assert.IsFalse(encounterA.Telegraphs);
            Assert.IsFalse(encounterB.Supports);
            Assert.IsFalse(encounterB.Passives);
            Assert.IsFalse(encounterB.Equipment);
            Assert.AreEqual("Warrior", CatalogFind.Actor(catalog, "brakka_s2").ClassName);
            Assert.AreEqual("Cleric", CatalogFind.Actor(catalog, "iona_s2").ClassName);
            Assert.AreEqual("Rogue", CatalogFind.Actor(catalog, "vex_s2").ClassName);
            Assert.AreEqual("Mage", CatalogFind.Actor(catalog, "orin_s2").ClassName);
            Assert.AreEqual(1, CatalogFind.Actor(catalog, "brakka_s2").Abilities.Length);
            Assert.AreEqual(2, CatalogFind.Actor(catalog, "iona_s2").Abilities.Length);
            Assert.AreEqual(2, CatalogFind.Actor(catalog, "vex_s2").Abilities.Length);
            Assert.AreEqual(3, CatalogFind.Actor(catalog, "orin_s2").Abilities.Length);
            Assert.AreEqual(0, CatalogFind.Actor(catalog, "brakka_s2").Equipment.Length);
            Assert.AreEqual(0, CatalogFind.Actor(catalog, "iona_s2").Passives.Length);
            Assert.AreEqual("bruiser", CatalogFind.Actor(catalog, "bruiser").Ai);
            Assert.AreEqual("skirmisher", CatalogFind.Actor(catalog, "skirmisher").Ai);
            Assert.AreEqual("caster", CatalogFind.Actor(catalog, "caster").Ai);
        }

        private static string[] AbilityIds(IActorTemplate hero)
        {
            IAbilityLoadout[] abilities = hero.Abilities ?? Array.Empty<IAbilityLoadout>();
            var ids = new string[abilities.Length];
            for (int i = 0; i < abilities.Length; i++)
            {
                ids[i] = abilities[i].Ability.Id;
            }

            return ids;
        }
    }
}
