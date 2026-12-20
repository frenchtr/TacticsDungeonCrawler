using NUnit.Framework;
using Tactics.Runtime.Application.Combat;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Snapshots;

namespace Tactics.Tests.EditMode.Combat
{
    public class PresentationSnapshotTests
    {
        [Test]
        public void GivenSpawnedHero_WhenSnapshotIsRead_ThenLiveHealthAndTemplateMatch()
        {
            // Given
            var world = new CombatTestWorld("slice1");
            var warrior = world.Hero("brakka_s1");
            warrior.hp = 7;

            // When
            ActorSnapshot snapshot = world.Session.Snapshot(warrior.uid);

            // Then
            Assert.IsNotNull(snapshot);
            Assert.AreEqual(warrior.uid, snapshot.Uid);
            Assert.AreEqual("brakka_s1", snapshot.TemplateId);
            Assert.AreEqual(7, snapshot.Hp);
            Assert.AreEqual(warrior.maxHp, snapshot.MaxHp);
            Assert.AreEqual(warrior.cell, snapshot.Cell);
            Assert.IsTrue(snapshot.IsHero);
            Assert.Greater(snapshot.Abilities.Count, 0);
            Assert.AreEqual("attack", snapshot.Abilities[0].TemplateId);
        }

        [Test]
        public void GivenCatalogEncounters_WhenPickerIdsAreListed_ThenSlicesAndPrototypeAreIncluded()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            var ids = EncounterPickerCatalog.OrderedIds(catalog);

            // Then
            CollectionAssert.AreEqual(
                new[] { "slice1", "slice2a", "slice2b", "slice3", "slice4", "prototype" },
                ids);
            Assert.AreEqual("slice1: Goblin Scouts", EncounterPickerCatalog.ButtonLabel(catalog, "slice1"));
        }
    }
}
