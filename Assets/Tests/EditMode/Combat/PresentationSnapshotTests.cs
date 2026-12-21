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
            var world = new CombatTestWorld("buildcraft_ambush");
            var warrior = world.PartyMember("brakka_s4");
            warrior.SetHealth(7);

            // When
            CharacterSnapshot snapshot = world.Session.Snapshot(warrior.Uid);

            // Then
            Assert.IsNotNull(snapshot);
            Assert.AreEqual(warrior.Uid, snapshot.Uid);
            Assert.AreEqual("brakka_s4", snapshot.TemplateId);
            Assert.AreEqual(7, snapshot.Health);
            Assert.AreEqual(warrior.MaxHealth, snapshot.MaxHealth);
            Assert.AreEqual(warrior.Cell, snapshot.Cell);
            Assert.AreEqual("party", snapshot.Side);
            Assert.Greater(snapshot.Abilities.Count, 0);
            Assert.AreEqual("attack", snapshot.Abilities[0].TemplateId);
        }

        [Test]
        public void GivenCatalogEncounters_WhenPickerIdsAreListed_ThenPlayableEncountersAreIncluded()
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
                new[] { "buildcraft_ambush", "prototype" },
                ids);
            Assert.AreEqual("buildcraft_ambush: Buildcraft Ambush", EncounterPickerCatalog.ButtonLabel(CatalogFind.Encounter(catalog, "buildcraft_ambush")));
            Assert.AreEqual("prototype: Prototype", EncounterPickerCatalog.ButtonLabel(CatalogFind.Encounter(catalog, "prototype")));
        }
    }
}
