using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Tests.EditMode.Combat
{
    public class PresentationSnapshotTests
    {
        [Test]
        public void GivenSpawnedCharacter_WhenSnapshotIsRead_ThenLiveHealthAndTemplateMatch()
        {
            // Given
            var world = new CombatTestWorld("slice1");
            var warrior = world.PartyMember("brakka_s1");
            warrior.SetHealth(7);

            // When
            CharacterSnapshot snapshot = world.Session.Snapshot(warrior.Uid);

            // Then
            Assert.IsNotNull(snapshot);
            Assert.AreEqual(warrior.Uid, snapshot.Uid);
            Assert.AreEqual("brakka_s1", snapshot.TemplateId);
            Assert.AreEqual(7, snapshot.Health);
            Assert.AreEqual(warrior.MaxHealth, snapshot.MaxHealth);
            Assert.AreEqual(warrior.Cell, snapshot.Cell);
            Assert.IsTrue(snapshot.IsPartyMember);
            Assert.Greater(snapshot.Abilities.Count, 0);
            Assert.AreEqual("attack", snapshot.Abilities[0].TemplateId);
        }

        [Test]
        public void GivenCatalogEncounters_WhenPickerIdsAreListed_ThenSlicesAndPrototypeAreIncluded()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            var encounters = EncounterPickerCatalog.Ordered(catalog);
            var ids = new string[encounters.Count];
            for (int i = 0; i < encounters.Count; i++)
            {
                ids[i] = encounters[i].Id;
            }

            // Then
            CollectionAssert.AreEqual(
                new[] { "slice1", "slice2a", "slice2b", "slice3", "slice4", "prototype" },
                ids);
            Assert.AreEqual("slice1: Goblin Scouts", EncounterPickerCatalog.ButtonLabel(CatalogFind.Encounter(catalog, "slice1")));
        }
    }
}
