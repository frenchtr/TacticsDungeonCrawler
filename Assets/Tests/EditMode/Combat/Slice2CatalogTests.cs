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
            IEncounterTemplate encounter = catalog.EncounterTemplates["slice1"];

            // Then
            Assert.AreEqual(2, encounter.Heroes.Length);
            Assert.AreEqual("brakka_s1", encounter.Heroes[0].ActorId);
            Assert.AreEqual("vex_s1", encounter.Heroes[1].ActorId);
            Assert.IsFalse(encounter.Statuses);
            Assert.IsFalse(encounter.Supports);
            Assert.IsFalse(encounter.Passives);
            Assert.IsFalse(encounter.Equipment);
            CollectionAssert.AreEqual(Array.Empty<string>(), AbilityIds(catalog.ActorTemplates["brakka_s1"]));
            CollectionAssert.AreEqual(Array.Empty<string>(), AbilityIds(catalog.ActorTemplates["vex_s1"]));
            Assert.AreEqual(1, catalog.ActorTemplates["brakka_s1"].AttackRange);
            Assert.AreEqual(5, catalog.ActorTemplates["vex_s1"].AttackRange);
            Assert.IsTrue(catalog.AbilityTemplates.ContainsKey("attack"));
            Assert.IsTrue(catalog.AbilityTemplates.ContainsKey("defend"));
            Assert.AreEqual("Defending", catalog.StatusTemplates["guard"].Name);
        }

        [Test]
        public void GivenSlice2Catalog_WhenLoaded_ThenPartyHasFourDistinctRolesWithoutOrbSystems()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            IEncounterTemplate encounterA = catalog.EncounterTemplates["slice2a"];
            IEncounterTemplate encounterB = catalog.EncounterTemplates["slice2b"];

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
            Assert.AreEqual("Warrior", catalog.ActorTemplates["brakka_s2"].ClassName);
            Assert.AreEqual("Cleric", catalog.ActorTemplates["iona_s2"].ClassName);
            Assert.AreEqual("Rogue", catalog.ActorTemplates["vex_s2"].ClassName);
            Assert.AreEqual("Mage", catalog.ActorTemplates["orin_s2"].ClassName);
            Assert.AreEqual(1, catalog.ActorTemplates["brakka_s2"].Abilities.Length);
            Assert.AreEqual(2, catalog.ActorTemplates["iona_s2"].Abilities.Length);
            Assert.AreEqual(2, catalog.ActorTemplates["vex_s2"].Abilities.Length);
            Assert.AreEqual(3, catalog.ActorTemplates["orin_s2"].Abilities.Length);
            Assert.AreEqual(0, catalog.ActorTemplates["brakka_s2"].EquipmentIds.Length);
            Assert.AreEqual(0, catalog.ActorTemplates["iona_s2"].PassiveIds.Length);
            Assert.AreEqual("bruiser", catalog.ActorTemplates["bruiser"].Ai);
            Assert.AreEqual("skirmisher", catalog.ActorTemplates["skirmisher"].Ai);
            Assert.AreEqual("caster", catalog.ActorTemplates["caster"].Ai);
        }

        private static string[] AbilityIds(IActorTemplate hero)
        {
            IAbilityLoadout[] abilities = hero.Abilities ?? Array.Empty<IAbilityLoadout>();
            var ids = new string[abilities.Length];
            for (int i = 0; i < abilities.Length; i++)
            {
                ids[i] = abilities[i].AbilityId;
            }

            return ids;
        }
    }
}
