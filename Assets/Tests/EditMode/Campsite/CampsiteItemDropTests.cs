using System;
using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Tests.EditMode.Party;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Campsite
{
    public class CampsiteItemDropTests
    {
        [Test]
        public void GivenCampsiteInventoryItemAndMatchingEmptyLoadoutActionSlot_WhenGameSessionDropsThatInventoryItemThere_ThenTheCharacterEquipsIt()
        {
            // Given
            CampsiteDropFixture fixture = CampsiteDropFixture.ArriveAtCampsite();
            Assert.IsTrue(fixture.Party.TryUnequip(fixture.Rowan, EquipmentSlot.Weapon).IsCompatible);
            int inventorySlot = fixture.Party.Inventory.FirstMatchingSlot(fixture.WarHammer);
            Assert.GreaterOrEqual(inventorySlot, 0);

            // When
            CompatibilityResult dropped = fixture.Session.TryDropInventoryItemOntoLoadout(
                inventorySlot,
                LoadoutDropTarget.Equipment(fixture.Rowan, EquipmentSlot.Weapon));

            // Then
            Assert.IsTrue(dropped.IsCompatible, dropped.Reason);
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon).Id);
            Assert.IsNull(fixture.Party.Inventory.ItemAt(inventorySlot));
        }

        [Test]
        public void GivenCampsiteAndEquippedItem_WhenPartyUnequipsThatItemToTheInventory_ThenTheItemOccupiesARealInventoryActionSlot()
        {
            // Given
            CampsiteDropFixture fixture = CampsiteDropFixture.ArriveAtCampsite();
            Assert.IsNotNull(fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon));

            // When
            CompatibilityResult unequipped = fixture.Party.TryUnequip(fixture.Rowan, EquipmentSlot.Weapon, 3);

            // Then
            Assert.IsTrue(unequipped.IsCompatible, unequipped.Reason);
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon));
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.Inventory.TemplateAt(3).Id);
        }

        [Test]
        public void GivenCampsiteLoadoutItemAndEmptyMatchingActionSlotOnAnotherCharacter_WhenPartyMovesThatItem_ThenTheMoveSucceeds()
        {
            // Given
            CampsiteDropFixture fixture = CampsiteDropFixture.ArriveAtCampsite();
            ICharacterTemplate other = GameSessionPartyFixture.MemberAt(fixture.Party, 1);
            Assert.IsNotNull(fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon));
            if (fixture.Party.EquippedItem(other, EquipmentSlot.Weapon) != null)
            {
                Assert.IsTrue(fixture.Party.TryUnequip(other, EquipmentSlot.Weapon).IsCompatible);
            }

            // When
            CompatibilityResult moved = fixture.Party.TryMoveEquipmentToCharacterActionSlot(
                fixture.Rowan,
                other,
                EquipmentSlot.Weapon);

            // Then
            Assert.IsTrue(moved.IsCompatible, moved.Reason);
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(other, EquipmentSlot.Weapon).Id);
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WarHammer));
        }

        [Test]
        public void GivenCampsite_WhenGameSessionTriesToTakeReturnOrDropFromTheStash_ThenThoseOperationsFailAndInventoryLoadoutDropsStillWork()
        {
            // Given
            CampsiteDropFixture fixture = CampsiteDropFixture.ArriveAtCampsite();
            int stashSlot = fixture.StashSlotOf(fixture.OakBow);
            CompatibilityResult unequipped = fixture.Party.TryUnequip(fixture.Rowan, EquipmentSlot.Weapon);
            Assert.IsTrue(unequipped.IsCompatible, unequipped.Reason);
            int inventorySlot = fixture.Party.Inventory.FirstMatchingSlot(fixture.WarHammer);

            // When
            CompatibilityResult take = fixture.Session.TryTakeFromStash(fixture.OakBow);
            CompatibilityResult returned = fixture.Session.TryReturnToStash(fixture.WarHammer);
            CompatibilityResult stashDrop = fixture.Session.TryDropStashItemOntoLoadout(
                stashSlot < 0 ? 0 : stashSlot,
                LoadoutDropTarget.Equipment(fixture.Rowan, EquipmentSlot.Weapon));
            CompatibilityResult inventoryDrop = fixture.Session.TryDropInventoryItemOntoLoadout(
                inventorySlot,
                LoadoutDropTarget.Equipment(fixture.Rowan, EquipmentSlot.Weapon));

            // Then
            Assert.IsFalse(fixture.Session.CanReachStash);
            Assert.IsFalse(take.IsCompatible);
            Assert.IsFalse(returned.IsCompatible);
            Assert.IsFalse(stashDrop.IsCompatible);
            Assert.IsTrue(inventoryDrop.IsCompatible, inventoryDrop.Reason);
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon).Id);
        }

        private sealed class CampsiteDropFixture
        {
            private CampsiteDropFixture(GameCatalog catalog, GameSession session)
            {
                this.Session = session;
                this.Rowan = GameSessionPartyFixture.MemberAt(session.Party, 0);
                this.WarHammer = CatalogFind.Item(catalog, "war_hammer");
                this.OakBow = CatalogFind.Item(catalog, "oak_bow");
            }

            public GameSession Session { get; }

            public PartyModel Party => this.Session.Party;

            public ICharacterTemplate Rowan { get; }

            public IItemTemplate WarHammer { get; }

            public IItemTemplate OakBow { get; }

            public static CampsiteDropFixture ArriveAtCampsite()
            {
                GameCatalog catalog = new GameCatalog();
                GameSession session = CreateSessionOfferingCampsite(catalog);
                GameSessionPartyFixture.ClearLoadoutsToStash(session);
                ICharacterTemplate rowan = GameSessionPartyFixture.MemberAt(session.Party, 0);
                IItemTemplate hammer = CatalogFind.Item(catalog, "war_hammer");
                Assert.IsTrue(session.TryTakeFromStash(hammer).IsCompatible);
                Assert.IsTrue(session.Party.TryEquip(rowan, hammer).IsCompatible);
                session.Embark();
                session.ChooseDoor(FirstCampsiteDoor(session));
                Assert.IsNotNull(session.Adventure.CurrentCampsite);
                return new CampsiteDropFixture(catalog, session);
            }

            public int StashSlotOf(IItemTemplate item)
            {
                for (int i = 0; i < this.Session.Town.Stash.SlotCount; i++)
                {
                    IItemTemplate occupant = this.Session.Town.Stash.TemplateAt(i);
                    if (occupant != null && occupant.Id == item.Id)
                    {
                        return i;
                    }
                }

                return -1;
            }

            private static GameSession CreateSessionOfferingCampsite(GameCatalog catalog)
            {
                for (int seed = 1; seed <= 80; seed++)
                {
                    var random = new Random(seed);
                    var session = new GameSession(
                        catalog,
                        new CombatRandom((minInclusive, maxExclusive) => random.Next(minInclusive, maxExclusive)));
                    session.Embark();
                    if (FirstCampsiteDoorOrMissing(session) < 0)
                    {
                        continue;
                    }

                    var replay = new Random(seed);
                    return new GameSession(
                        catalog,
                        new CombatRandom((minInclusive, maxExclusive) => replay.Next(minInclusive, maxExclusive)));
                }

                Assert.Fail("No seed offered a Campsite door.");
                return null;
            }

            private static int FirstCampsiteDoor(GameSession session)
            {
                int door = FirstCampsiteDoorOrMissing(session);
                Assert.GreaterOrEqual(door, 0, "The Outset did not offer a Campsite.");
                return door;
            }

            private static int FirstCampsiteDoorOrMissing(GameSession session)
            {
                for (int i = 0; i < session.Adventure.Doors.Count; i++)
                {
                    if (session.Adventure.Doors[i].Kind == AdventureStopKind.Campsite)
                    {
                        return i;
                    }
                }

                return -1;
            }
        }
    }
}
