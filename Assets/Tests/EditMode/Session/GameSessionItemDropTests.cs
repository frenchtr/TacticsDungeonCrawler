using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Tests.EditMode.Party;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Session
{
    public class GameSessionItemDropTests
    {
        [Test]
        public void GivenPrepareStashItemAndMatchingEmptyLoadoutActionSlot_WhenGameSessionDropsTheStashItemThere_ThenTheItemOccupiesThatLoadoutActionSlotAndIsNotInTheInventory()
        {
            // Given
            PrepareDropFixture fixture = PrepareDropFixture.Create();
            int stashSlot = fixture.StashSlotOf(fixture.WarHammer);
            Assert.GreaterOrEqual(stashSlot, 0);

            // When
            CompatibilityResult dropped = fixture.Session.TryDropStashItemOntoLoadout(
                stashSlot,
                LoadoutDropTarget.Equipment(fixture.Member, EquipmentSlot.Weapon));

            // Then
            Assert.IsTrue(dropped.IsCompatible, dropped.Reason);
            Assert.IsNull(fixture.Session.Town.Stash.ItemAt(stashSlot));
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(fixture.Member, EquipmentSlot.Weapon).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WarHammer));
        }

        [Test]
        public void GivenPrepareStashItemInKnownActionSlotAndLoadoutActionSlotThatCannotKeepIt_WhenGameSessionDropsTheStashItemThere_ThenTheItemOccupiesTheStashActionSlotItLeft()
        {
            // Given
            PrepareDropFixture fixture = PrepareDropFixture.Create();
            int stashSlot = fixture.StashSlotOf(fixture.WarHammer);
            Assert.GreaterOrEqual(stashSlot, 0);

            // When
            CompatibilityResult dropped = fixture.Session.TryDropStashItemOntoLoadout(
                stashSlot,
                LoadoutDropTarget.Equipment(fixture.Member, EquipmentSlot.Armor));

            // Then
            Assert.IsFalse(dropped.IsCompatible);
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Session.Town.Stash.TemplateAt(stashSlot).Id);
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Member, EquipmentSlot.Weapon));
        }

        [Test]
        public void GivenPrepareFailedStashLoadoutDrop_WhenTheDropReturns_ThenTheInventoryDoesNotContainTheItem()
        {
            // Given
            PrepareDropFixture fixture = PrepareDropFixture.Create();
            int stashSlot = fixture.StashSlotOf(fixture.WarHammer);

            // When
            CompatibilityResult dropped = fixture.Session.TryDropStashItemOntoLoadout(
                stashSlot,
                LoadoutDropTarget.Equipment(fixture.Member, EquipmentSlot.Armor));

            // Then
            Assert.IsFalse(dropped.IsCompatible);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WarHammer));
            Assert.AreEqual(0, fixture.Party.AvailableCount(fixture.WarHammer));
        }

        [Test]
        public void GivenPrepareStashEquipmentAndAbilityOrbLoadoutActionSlot_WhenGameSessionDropsTheEquipmentThere_ThenTheDropFailsAndTheEquipmentOccupiesTheStashActionSlotItLeft()
        {
            // Given
            PrepareDropFixture fixture = PrepareDropFixture.Create();
            int stashSlot = fixture.StashSlotOf(fixture.WarHammer);
            Assert.GreaterOrEqual(stashSlot, 0);

            // When
            CompatibilityResult dropped = fixture.Session.TryDropStashItemOntoLoadout(
                stashSlot,
                LoadoutDropTarget.ForAbilityOrb(fixture.Member, 0));

            // Then
            Assert.IsFalse(dropped.IsCompatible);
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Session.Town.Stash.TemplateAt(stashSlot).Id);
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Member, EquipmentSlot.Weapon));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WarHammer));
        }

        [Test]
        public void GivenInventoryItemInKnownActionSlotAndMatchingEmptyLoadoutActionSlot_WhenGameSessionDropsTheInventoryItemThere_ThenTheItemLeavesThatInventoryActionSlotAndOccupiesTheLoadoutActionSlot()
        {
            // Given
            PrepareDropFixture fixture = PrepareDropFixture.Create();
            Assert.IsTrue(fixture.Session.TryTakeFromStash(fixture.WarHammer).IsCompatible);
            int inventorySlot = fixture.Party.Inventory.FirstMatchingSlot(fixture.WarHammer);
            Assert.GreaterOrEqual(inventorySlot, 0);

            // When
            CompatibilityResult dropped = fixture.Session.TryDropInventoryItemOntoLoadout(
                inventorySlot,
                LoadoutDropTarget.Equipment(fixture.Member, EquipmentSlot.Weapon));

            // Then
            Assert.IsTrue(dropped.IsCompatible, dropped.Reason);
            Assert.IsNull(fixture.Party.Inventory.ItemAt(inventorySlot));
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(fixture.Member, EquipmentSlot.Weapon).Id);
        }

        [Test]
        public void GivenTwoCopiesOfTheSameEquipmentInKnownInventoryActionSlots_WhenGameSessionEquipsTheSecondActionSlot_ThenTheFirstActionSlotKeepsItsCopy()
        {
            // Given
            PrepareDropFixture fixture = PrepareDropFixture.Create();
            Assert.IsTrue(fixture.Party.TryAddItem(fixture.IronSword).IsCompatible);
            Assert.IsTrue(fixture.Party.TryAddItem(fixture.IronSword).IsCompatible);
            Assert.IsTrue(fixture.Party.Inventory.TryMove(1, 2));

            // When
            CompatibilityResult dropped = fixture.Session.TryDropInventoryItemOntoLoadout(
                2,
                LoadoutDropTarget.Equipment(fixture.Member, EquipmentSlot.Weapon));

            // Then
            Assert.IsTrue(dropped.IsCompatible, dropped.Reason);
            Assert.AreEqual(fixture.IronSword.Id, fixture.Party.Inventory.TemplateAt(0).Id);
            Assert.IsNull(fixture.Party.Inventory.ItemAt(2));
            Assert.AreEqual(fixture.IronSword.Id, fixture.Party.EquippedItem(fixture.Member, EquipmentSlot.Weapon).Id);
        }

        [Test]
        public void GivenInventoryItemInKnownActionSlotAndLoadoutActionSlotThatCannotKeepIt_WhenGameSessionDropsTheInventoryItemThere_ThenTheItemOccupiesTheInventoryActionSlotItLeft()
        {
            // Given
            PrepareDropFixture fixture = PrepareDropFixture.Create();
            Assert.IsTrue(fixture.Session.TryTakeFromStash(fixture.WarHammer).IsCompatible);
            int inventorySlot = fixture.Party.Inventory.FirstMatchingSlot(fixture.WarHammer);
            Assert.GreaterOrEqual(inventorySlot, 0);

            // When
            CompatibilityResult dropped = fixture.Session.TryDropInventoryItemOntoLoadout(
                inventorySlot,
                LoadoutDropTarget.Equipment(fixture.Member, EquipmentSlot.Armor));

            // Then
            Assert.IsFalse(dropped.IsCompatible);
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.Inventory.TemplateAt(inventorySlot).Id);
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Member, EquipmentSlot.Weapon));
        }

        [Test]
        public void GivenInventoryPassiveOrbInKnownActionSlotAndLoadoutActionSlotThatCannotKeepIt_WhenGameSessionDropsThePassiveOrbThere_ThenThePassiveOrbOccupiesTheInventoryActionSlotItLeft()
        {
            // Given
            PrepareDropFixture fixture = PrepareDropFixture.Create();
            Assert.IsTrue(fixture.Party.TryAddItem(fixture.Focus).IsCompatible);
            int inventorySlot = fixture.Party.Inventory.FirstMatchingSlot(fixture.Focus);
            Assert.GreaterOrEqual(inventorySlot, 0);

            // When
            CompatibilityResult dropped = fixture.Session.TryDropInventoryItemOntoLoadout(
                inventorySlot,
                LoadoutDropTarget.Equipment(fixture.Member, EquipmentSlot.Armor));

            // Then
            Assert.IsFalse(dropped.IsCompatible);
            Assert.AreEqual(fixture.Focus.Id, fixture.Party.Inventory.TemplateAt(inventorySlot).Id);
            Assert.IsNull(fixture.Party.EnsureCharacter(fixture.Member).PassiveOrbAt(0));
        }

        [Test]
        public void GivenTwoAbilityOrbCopiesWithDifferentSupportOrbs_WhenGameSessionEquipsTheSecondInventoryActionSlot_ThenThatAbilityOrbKeepsItsSupportContainer()
        {
            // Given
            PrepareDropFixture fixture = PrepareDropFixture.Create();
            Item first = fixture.Fireball.Create();
            Item second = fixture.Fireball.Create();
            Assert.IsTrue(second.TryLinkSupport(fixture.IncreasedArea.Create()).IsCompatible);
            Assert.IsTrue(fixture.Party.TryAddAbilityOrbItem(first).IsCompatible);
            Assert.IsTrue(fixture.Party.TryAddAbilityOrbItem(second).IsCompatible);

            // When
            CompatibilityResult dropped = fixture.Session.TryDropInventoryItemOntoLoadout(
                1,
                LoadoutDropTarget.ForAbilityOrb(fixture.Member, 3));

            // Then
            Assert.IsTrue(dropped.IsCompatible, dropped.Reason);
            Assert.AreSame(first, fixture.Party.Inventory.ItemAt(0));
            Assert.AreEqual(0, fixture.Party.Inventory.ItemAt(0).LinkedSupports.Count);
            Assert.IsNull(fixture.Party.Inventory.ItemAt(1));
            Assert.AreEqual(1, fixture.Party.CharacterOrbs(fixture.Member).AbilityOrbAt(3).SupportOrbs.Count);
            Assert.AreEqual(fixture.IncreasedArea.Id, fixture.Party.CharacterOrbs(fixture.Member).AbilityOrbAt(3).SupportOrbs[0].Id);
        }

        [Test]
        public void GivenInventoryPassiveOrbAndOccupiedMatchingLoadoutActionSlot_WhenGameSessionDropsTheInventoryPassiveOrbThere_ThenTheItemsSwap()
        {
            // Given
            PrepareDropFixture fixture = PrepareDropFixture.Create();
            Assert.IsTrue(fixture.Party.TryAddItem(fixture.Focus).IsCompatible);
            Assert.IsTrue(fixture.Party.TryAddItem(fixture.Vitality).IsCompatible);
            int focusSlot = fixture.Party.Inventory.FirstMatchingSlot(fixture.Focus);
            Assert.GreaterOrEqual(focusSlot, 0);
            Assert.IsTrue(fixture.Session.TryDropInventoryItemOntoLoadout(
                focusSlot,
                LoadoutDropTarget.PassiveOrb(fixture.Member, 0)).IsCompatible);
            int vitalitySlot = fixture.Party.Inventory.FirstMatchingSlot(fixture.Vitality);
            Assert.GreaterOrEqual(vitalitySlot, 0);

            // When
            CompatibilityResult dropped = fixture.Session.TryDropInventoryItemOntoLoadout(
                vitalitySlot,
                LoadoutDropTarget.PassiveOrb(fixture.Member, 0));

            // Then
            Assert.IsTrue(dropped.IsCompatible, dropped.Reason);
            Assert.AreEqual(fixture.Vitality.Id, fixture.Party.EnsureCharacter(fixture.Member).PassiveOrbAt(0).Template.Id);
            Assert.IsTrue(fixture.Party.ContainsInInventory(fixture.Focus));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Vitality));
            Assert.IsNull(fixture.Party.Inventory.ItemAt(vitalitySlot));
        }

        [Test]
        public void GivenTwoPassiveOrbCopiesInKnownInventoryActionSlotsAndAnOccupiedMatchingLoadoutActionSlot_WhenGameSessionSwapsTheSecondActionSlot_ThenTheFirstActionSlotKeepsItsCopy()
        {
            // Given
            PrepareDropFixture fixture = PrepareDropFixture.Create();
            Assert.IsTrue(fixture.Party.TryAddItem(fixture.Focus).IsCompatible);
            Assert.IsTrue(fixture.Session.TryDropInventoryItemOntoLoadout(
                fixture.Party.Inventory.FirstMatchingSlot(fixture.Focus),
                LoadoutDropTarget.PassiveOrb(fixture.Member, 0)).IsCompatible);
            Assert.IsTrue(fixture.Party.TryAddItem(fixture.Vitality).IsCompatible);
            Assert.IsTrue(fixture.Party.TryAddItem(fixture.Vitality).IsCompatible);
            Assert.IsTrue(fixture.Party.Inventory.TryMove(1, 2));
            Assert.AreEqual(fixture.Vitality.Id, fixture.Party.Inventory.TemplateAt(0).Id);
            Assert.IsNull(fixture.Party.Inventory.ItemAt(1));
            Assert.AreEqual(fixture.Vitality.Id, fixture.Party.Inventory.TemplateAt(2).Id);

            // When
            CompatibilityResult dropped = fixture.Session.TryDropInventoryItemOntoLoadout(
                2,
                LoadoutDropTarget.PassiveOrb(fixture.Member, 0));

            // Then
            Assert.IsTrue(dropped.IsCompatible, dropped.Reason);
            Assert.AreEqual(fixture.Vitality.Id, fixture.Party.EnsureCharacter(fixture.Member).PassiveOrbAt(0).Template.Id);
            Assert.AreEqual(fixture.Vitality.Id, fixture.Party.Inventory.TemplateAt(0).Id);
            Assert.IsNull(fixture.Party.Inventory.ItemAt(2));
            Assert.AreEqual(fixture.Focus.Id, fixture.Party.Inventory.TemplateAt(1).Id);
        }

        [Test]
        public void GivenTwoAbilityOrbCopiesWithDifferentSupportOrbsAndAnOccupiedMatchingLoadoutActionSlot_WhenGameSessionSwapsTheSecondInventoryActionSlot_ThenThatAbilityOrbKeepsItsSupportContainerAndTheFirstCopyStays()
        {
            // Given
            PrepareDropFixture fixture = PrepareDropFixture.Create();
            Assert.IsTrue(fixture.Party.TryAddAbilityOrbItem(fixture.Fireball.Create()).IsCompatible);
            Assert.IsTrue(fixture.Session.TryDropInventoryItemOntoLoadout(
                0,
                LoadoutDropTarget.ForAbilityOrb(fixture.Member, 0)).IsCompatible);
            Item firstCopy = fixture.FrostNova.Create();
            Item secondCopy = fixture.FrostNova.Create();
            Assert.IsTrue(secondCopy.TryLinkSupport(fixture.IncreasedArea.Create()).IsCompatible);
            Assert.IsTrue(fixture.Party.TryAddAbilityOrbItem(firstCopy).IsCompatible);
            Assert.IsTrue(fixture.Party.TryAddAbilityOrbItem(secondCopy).IsCompatible);
            Assert.AreSame(firstCopy, fixture.Party.Inventory.ItemAt(0));
            Assert.AreSame(secondCopy, fixture.Party.Inventory.ItemAt(1));

            // When
            CompatibilityResult dropped = fixture.Session.TryDropInventoryItemOntoLoadout(
                1,
                LoadoutDropTarget.ForAbilityOrb(fixture.Member, 0));

            // Then
            Assert.IsTrue(dropped.IsCompatible, dropped.Reason);
            Assert.AreSame(firstCopy, fixture.Party.Inventory.ItemAt(0));
            Assert.AreEqual(0, fixture.Party.Inventory.ItemAt(0).LinkedSupports.Count);
            Assert.AreNotSame(secondCopy, fixture.Party.Inventory.ItemAt(1));
            Assert.AreEqual(fixture.FrostNova.Id, fixture.Party.CharacterOrbs(fixture.Member).AbilityOrbAt(0).AbilityOrb.Id);
            Assert.AreEqual(1, fixture.Party.CharacterOrbs(fixture.Member).AbilityOrbAt(0).SupportOrbs.Count);
            Assert.AreEqual(fixture.IncreasedArea.Id, fixture.Party.CharacterOrbs(fixture.Member).AbilityOrbAt(0).SupportOrbs[0].Id);
            Assert.AreSame(secondCopy, fixture.Party.EnsureCharacter(fixture.Member).AbilityItemAt(0));
            int fireballSlot = fixture.Party.Inventory.FirstMatchingSlot(fixture.Fireball);
            Assert.GreaterOrEqual(fireballSlot, 0);
            Assert.AreEqual(fixture.Fireball.Id, fixture.Party.Inventory.TemplateAt(fireballSlot).Id);
            Assert.AreEqual(0, fixture.Party.Inventory.FirstMatchingSlot(fixture.FrostNova));
        }

        private sealed class PrepareDropFixture
        {
            private PrepareDropFixture(GameCatalog catalog, GameSession session)
            {
                this.Catalog = catalog;
                this.Session = session;
                this.Member = GameSessionPartyFixture.MemberAt(session.Party, 0);
                this.WarHammer = CatalogFind.Item(catalog, "war_hammer");
                this.IronSword = CatalogFind.Item(catalog, "iron_sword");
                this.Focus = CatalogFind.Item(catalog, "passive_focus");
                this.Vitality = CatalogFind.Item(catalog, "passive_vitality");
                this.Fireball = CatalogFind.Item(catalog, "orb_fireball");
                this.FrostNova = CatalogFind.Item(catalog, "orb_frost_nova");
                this.IncreasedArea = CatalogFind.Item(catalog, "support_increased_area");
            }

            public GameCatalog Catalog { get; }

            public GameSession Session { get; }

            public PartyModel Party => this.Session.Party;

            public ICharacterTemplate Member { get; }

            public IItemTemplate WarHammer { get; }

            public IItemTemplate IronSword { get; }

            public IItemTemplate Focus { get; }

            public IItemTemplate Vitality { get; }

            public IItemTemplate Fireball { get; }

            public IItemTemplate FrostNova { get; }

            public IItemTemplate IncreasedArea { get; }

            public static PrepareDropFixture Create()
            {
                var catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                GameSessionPartyFixture.ClearLoadoutsToStash(session);
                return new PrepareDropFixture(catalog, session);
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
        }
    }
}
