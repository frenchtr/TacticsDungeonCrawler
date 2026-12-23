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
            var world = new CombatTestWorld("ridge_watch");
            var warrior = world.PartyMember("rowan");
            warrior.SetHealth(7);

            // When
            CharacterSnapshot snapshot = world.Session.Snapshot(warrior.Uid);

            // Then
            Assert.IsNotNull(snapshot);
            Assert.AreEqual(warrior.Uid, snapshot.Uid);
            Assert.AreEqual("rowan", snapshot.TemplateId);
            Assert.AreEqual(7, snapshot.Health);
            Assert.AreEqual(warrior.MaxHealth, snapshot.MaxHealth);
            Assert.AreEqual(warrior.Cell, snapshot.Cell);
            Assert.AreEqual("party", snapshot.Side);
            Assert.Greater(snapshot.Abilities.Count, 0);
            Assert.AreEqual("attack", snapshot.Abilities[0].TemplateId);
        }

        [Test]
        public void GivenCombatHudFacts_WhenEncounterSnapshotIsRead_ThenBannerAndFlashTextMatchSession()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.Session.SetBanner("Party Initiative Group");
            world.Session.Flash("Wait for the Party Initiative Group");

            // When
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();

            // Then
            Assert.AreEqual("Party Initiative Group", snapshot.Banner);
            Assert.AreEqual("Wait for the Party Initiative Group", snapshot.FlashText);
            Assert.AreEqual(world.Session.FlashUntil, snapshot.FlashUntil);
            Assert.AreEqual(world.Session.Banner, snapshot.Banner);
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
                new[] { "ridge_watch", "stone_ford", "caster_hollow", "prototype" },
                ids);
            Assert.AreEqual("ridge_watch: Ridge Watch", EncounterPickerCatalog.ButtonLabel(CatalogFind.Encounter(catalog, "ridge_watch")));
            Assert.AreEqual("prototype: Prototype", EncounterPickerCatalog.ButtonLabel(CatalogFind.Encounter(catalog, "prototype")));
        }
    }
}
