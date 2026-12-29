using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class PositionalInventoryStashActionSlotTests
    {
        [Test]
        public void GivenAnEmptyInventoryActionSlot_WhenThePlayerDropsAnInventoryItemThere_ThenTheItemStaysInThatActionSlot()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            party.TryAddItem(sword);
            PartyLoadoutView view = this.CreateView(catalog, party);

            // When
            view.ApplyDrop(
                this.InventoryPayload(sword, 0),
                this.EmptyInventoryTarget(3));
            view.Refresh();

            // Then
            Assert.IsNull(party.Inventory.ItemAt(0));
            Assert.AreEqual(sword.Id, party.Inventory.TemplateAt(3).Id);
        }

        [Test]
        public void GivenAnEmptyStashActionSlot_WhenThePlayerDropsAStashItemThere_ThenTheItemStaysInThatActionSlot()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.Create();
            IItemTemplate hammer = fixture.FirstStashTemplate();
            int sourceSlot = fixture.FirstOccupiedStashSlot(hammer);
            int destinationSlot = fixture.FirstEmptyStashSlotAfter(sourceSlot);

            // When
            fixture.View.ApplyDrop(
                fixture.StashPayload(hammer, sourceSlot),
                fixture.EmptyStashTarget(destinationSlot));
            fixture.View.Refresh();

            // Then
            Assert.IsNull(fixture.Session.Town.Stash.ItemAt(sourceSlot));
            Assert.AreEqual(hammer.Id, fixture.Session.Town.Stash.TemplateAt(destinationSlot).Id);
        }

        [Test]
        public void GivenItemsInTheFirstAndFourthInventoryActionSlots_WhenTheInventoryRefreshes_ThenTheSecondAndThirdActionSlotsStayEmpty()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            IItemTemplate bow = CatalogFind.Item(catalog, "oak_bow");
            party.TryAddItem(sword);
            party.TryAddItem(bow);
            Assert.IsTrue(party.Inventory.TryMove(1, 3));
            PartyLoadoutView view = this.CreateView(catalog, party);

            // When
            view.Refresh();

            // Then
            Assert.AreEqual(sword.Id, party.Inventory.TemplateAt(0).Id);
            Assert.IsNull(party.Inventory.ItemAt(1));
            Assert.IsNull(party.Inventory.ItemAt(2));
            Assert.AreEqual(bow.Id, party.Inventory.TemplateAt(3).Id);
        }

        [Test]
        public void GivenItemsInTheFirstAndFourthStashActionSlots_WhenTheStashRefreshes_ThenTheSecondAndThirdActionSlotsStayEmpty()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.Create();
            IItemTemplate first = fixture.Session.Town.Stash.TemplateAt(0);
            IItemTemplate second = fixture.Session.Town.Stash.TemplateAt(1);
            Assert.IsNotNull(first);
            Assert.IsNotNull(second);
            Item displacedSecond = fixture.Session.Town.Stash.TakeAt(2);
            Item displacedThird = fixture.Session.Town.Stash.TakeAt(3);
            Assert.IsTrue(fixture.Session.Town.Stash.TryMove(1, 3));
            int overflowSlot = fixture.Session.Town.Stash.SlotCount;
            Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(overflowSlot, displacedSecond));
            Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(overflowSlot + 1, displacedThird));

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(first.Id, fixture.Session.Town.Stash.TemplateAt(0).Id);
            Assert.IsNull(fixture.Session.Town.Stash.ItemAt(1));
            Assert.IsNull(fixture.Session.Town.Stash.ItemAt(2));
            Assert.AreEqual(second.Id, fixture.Session.Town.Stash.TemplateAt(3).Id);
            Assert.IsNotNull(displacedSecond);
            Assert.IsNotNull(displacedThird);
        }

        [Test]
        public void GivenAMatchingConsumableStackWithRoom_WhenThePlayerDropsAnotherOfThatConsumableOntoIt_ThenTheStackCountIncreasesAndTheDraggedActionSlotBecomesEmpty()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            party.Inventory.Add(potion);
            Assert.IsTrue(party.Inventory.TryPlaceAt(2, potion.Create()));
            PartyLoadoutView view = this.CreateView(catalog, party);

            // When
            view.ApplyDrop(
                this.InventoryConsumablePayload(potion, 2),
                this.OccupiedInventoryTarget(0));
            view.Refresh();

            // Then
            Assert.AreEqual(potion.Id, party.Inventory.TemplateAt(0).Id);
            Assert.AreEqual(2, party.Inventory.StackCountAt(0));
            Assert.IsNull(party.Inventory.ItemAt(2));
            Assert.AreEqual(2, party.Inventory.Count(potion));
        }

        [Test]
        public void GivenTwoItemsThatCanOccupyEachOthersInventoryActionSlots_WhenOneIsDroppedOntoTheOccupiedActionSlotAndTheDestinationIsNotAMatchingConsumableMerge_ThenTheItemsSwap()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            IItemTemplate bow = CatalogFind.Item(catalog, "oak_bow");
            party.TryAddItem(sword);
            party.TryAddItem(bow);
            PartyLoadoutView view = this.CreateView(catalog, party);

            // When
            view.ApplyDrop(
                this.InventoryPayload(sword, 0),
                this.OccupiedInventoryTarget(1));
            view.Refresh();

            // Then
            Assert.AreEqual(bow.Id, party.Inventory.TemplateAt(0).Id);
            Assert.AreEqual(sword.Id, party.Inventory.TemplateAt(1).Id);
        }

        [Test]
        public void GivenAStashItemAndAnEmptyInventoryActionSlotDuringPrepare_WhenThePlayerDropsTheStashItemThere_ThenTheItemLeavesTheStashAndStaysInThatInventoryActionSlot()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.Create();
            IItemTemplate hammer = CatalogFind.Item(fixture.Catalog, "war_hammer");
            int sourceSlot = fixture.FirstOccupiedStashSlot(hammer);
            Assert.GreaterOrEqual(sourceSlot, 0);

            // When
            fixture.View.ApplyDrop(
                fixture.StashPayload(hammer, sourceSlot),
                fixture.EmptyInventoryTarget(3));
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(0, fixture.Session.Town.Stash.Count(hammer));
            Assert.IsNull(fixture.Party.Inventory.ItemAt(0));
            Assert.IsNull(fixture.Party.Inventory.ItemAt(1));
            Assert.IsNull(fixture.Party.Inventory.ItemAt(2));
            Assert.AreEqual(hammer.Id, fixture.Party.Inventory.TemplateAt(3).Id);
        }

        [Test]
        public void GivenAnInventoryItemAndAnEmptyStashActionSlotDuringPrepare_WhenThePlayerDropsTheInventoryItemThere_ThenTheItemLeavesTheInventoryAndStaysInThatStashActionSlot()
        {
            // Given
            PrepareFixture fixture = PrepareFixture.Create();
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            Assert.IsTrue(fixture.Session.TryTakeFromStash(sword).IsCompatible);
            Assert.AreEqual(sword.Id, fixture.Party.Inventory.TemplateAt(0).Id);
            int destinationSlot = fixture.FirstEmptyStashSlotAfter(-1);

            // When
            fixture.View.ApplyDrop(
                fixture.InventoryPayload(sword, 0),
                fixture.EmptyStashTarget(destinationSlot));
            fixture.View.Refresh();

            // Then
            Assert.IsFalse(fixture.Party.ContainsInInventory(sword));
            Assert.AreEqual(sword.Id, fixture.Session.Town.Stash.TemplateAt(destinationSlot).Id);
        }

        [Test]
        public void GivenAnInventoryItem_WhenPickedUp_ThenAnEmptyInventoryActionSlotAcceptsTheDrop()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            party.TryAddItem(sword);
            PartyLoadoutView view = this.CreateView(catalog, party);

            // When
            bool canDrop = view.CanDrop(
                this.InventoryPayload(sword, 0),
                this.EmptyInventoryTarget(3));

            // Then
            Assert.IsTrue(canDrop);
        }

        [Test]
        public void GivenTwoCopiesOfTheSameEquipment_WhenThePlayerEquipsTheSecondInventoryActionSlot_ThenTheFirstActionSlotKeepsItsCopy()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            GameSessionPartyFixture.ClearLoadoutsToStash(session);
            PartyModel party = session.Party;
            ICharacterTemplate rowan = GameSessionPartyFixture.MemberAt(party, 0);
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            party.TryAddItem(sword);
            party.TryAddItem(sword);
            Assert.IsTrue(party.Inventory.TryMove(1, 2));

            // When
            CompatibilityResult dropped = session.TryDropInventoryItemOntoLoadout(
                2,
                LoadoutDropTarget.Equipment(rowan, Tactics.Runtime.Domain.Items.EquipmentSlot.Weapon));

            // Then
            Assert.IsTrue(dropped.IsCompatible, dropped.Reason);
            Assert.AreEqual(sword.Id, party.Inventory.TemplateAt(0).Id);
            Assert.IsNull(party.Inventory.ItemAt(2));
            Assert.AreEqual(sword.Id, party.EquippedItem(rowan, Tactics.Runtime.Domain.Items.EquipmentSlot.Weapon).Id);
            Assert.AreEqual(1, party.Inventory.Count(sword));
        }

        [Test]
        public void GivenTwoAbilityOrbCopiesWithDifferentSupportOrbs_WhenThePlayerEquipsTheSecondInventoryActionSlot_ThenThatAbilityOrbKeepsItsSupportContainer()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            GameSessionPartyFixture.ClearLoadoutsToStash(session);
            PartyModel party = session.Party;
            ICharacterTemplate rowan = GameSessionPartyFixture.MemberAt(party, 0);
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate increasedArea = CatalogFind.Item(catalog, "support_increased_area");
            Item first = fireball.Create();
            Item second = fireball.Create();
            Assert.IsTrue(second.TryLinkSupport(increasedArea.Create()).IsCompatible);
            Assert.IsTrue(party.TryAddAbilityOrbItem(first).IsCompatible);
            Assert.IsTrue(party.TryAddAbilityOrbItem(second).IsCompatible);

            // When
            CompatibilityResult dropped = session.TryDropInventoryItemOntoLoadout(
                1,
                LoadoutDropTarget.ForAbilityOrb(rowan, 3));

            // Then
            Assert.IsTrue(dropped.IsCompatible, dropped.Reason);
            Assert.AreSame(first, party.Inventory.ItemAt(0));
            Assert.AreEqual(0, party.Inventory.ItemAt(0).LinkedSupports.Count);
            Assert.IsNull(party.Inventory.ItemAt(1));
            Assert.AreEqual(1, party.CharacterOrbs(rowan).AbilityOrbAt(3).SupportOrbs.Count);
            Assert.AreEqual(increasedArea.Id, party.CharacterOrbs(rowan).AbilityOrbAt(3).SupportOrbs[0].Id);
        }

        [Test]
        public void GivenAnEquippedSwordAndAnOccupiedInventoryPotionSlot_WhenTheSwordIsDroppedThere_ThenBothItemsReturnHome()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate rowan = CatalogFind.Character(catalog, "rowan");
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            party.TryAddItem(sword);
            Assert.IsTrue(party.TryEquip(rowan, sword).IsCompatible);
            party.TryAddItem(potion);
            PartyLoadoutView view = this.CreateView(catalog, party);
            int potionSlot = party.Inventory.FirstMatchingSlot(potion);

            // When
            bool canDrop = view.CanDrop(
                this.EquippedWeaponPayload(rowan, sword),
                this.OccupiedInventoryTarget(potionSlot));
            view.ApplyDrop(
                this.EquippedWeaponPayload(rowan, sword),
                this.OccupiedInventoryTarget(potionSlot));
            view.Refresh();

            // Then
            Assert.IsFalse(canDrop);
            Assert.AreEqual(sword.Id, party.EquippedItem(rowan, Tactics.Runtime.Domain.Items.EquipmentSlot.Weapon).Id);
            Assert.AreEqual(potion.Id, party.Inventory.TemplateAt(potionSlot).Id);
            Assert.IsFalse(party.ContainsInInventory(sword));
        }

        private PartyLoadoutView CreateView(GameCatalog catalog, PartyModel party)
        {
            var view = new PartyLoadoutView(new VisualElement(), null, null, null);
            view.Show(catalog, party);
            return view;
        }

        private HudIconPayload InventoryPayload(IItemTemplate item, int slotIndex)
        {
            return new HudIconPayload(
                item.Kind == ItemKind.Consumable ? HudIconKind.Consumable : HudIconKind.Equipment,
                "inventory",
                true,
                null,
                item.Name,
                item,
                null,
                null,
                null,
                null,
                false,
                slotIndex);
        }

        private HudIconPayload InventoryConsumablePayload(IItemTemplate item, int slotIndex)
        {
            return new HudIconPayload(
                HudIconKind.Consumable,
                "inventory",
                true,
                null,
                item.Name,
                item,
                null,
                null,
                null,
                null,
                false,
                slotIndex);
        }

        private HudDropTarget EmptyInventoryTarget(int slotIndex)
        {
            return new HudDropTarget(
                "inventory",
                true,
                null,
                null,
                EquipmentSlot.Weapon,
                false,
                null,
                slotIndex);
        }

        private HudDropTarget OccupiedInventoryTarget(int slotIndex)
        {
            return new HudDropTarget(
                "inventory",
                false,
                null,
                null,
                EquipmentSlot.Weapon,
                false,
                null,
                slotIndex);
        }

        private HudDropTarget EmptyWeaponTarget(ICharacterTemplate partyMember)
        {
            return new HudDropTarget(
                "equipment",
                true,
                partyMember,
                null,
                EquipmentSlot.Weapon,
                false,
                null,
                -1);
        }

        private HudDropTarget EmptyAbilityOrbTarget(ICharacterTemplate partyMember, int slotIndex)
        {
            return new HudDropTarget(
                "ability-orb",
                true,
                partyMember,
                null,
                EquipmentSlot.Weapon,
                false,
                null,
                slotIndex);
        }

        private HudIconPayload InventoryAbilityOrbPayload(IItemTemplate item, int slotIndex)
        {
            return new HudIconPayload(
                HudIconKind.AbilityOrb,
                "inventory",
                true,
                null,
                item.Name,
                item,
                null,
                null,
                null,
                null,
                false,
                slotIndex);
        }

        private HudIconPayload EquippedWeaponPayload(ICharacterTemplate partyMember, IItemTemplate item)
        {
            return new HudIconPayload(
                HudIconKind.Equipment,
                "Weapon",
                false,
                null,
                item.Name,
                item,
                null,
                null,
                partyMember);
        }

        private sealed class PrepareFixture
        {
            private PrepareFixture(GameCatalog catalog, GameSession session, PartyLoadoutView view)
            {
                this.Catalog = catalog;
                this.Session = session;
                this.View = view;
            }

            public GameCatalog Catalog { get; }

            public GameSession Session { get; }

            public PartyLoadoutView View { get; }

            public PartyModel Party => this.Session.Party;

            public static PrepareFixture Create()
            {
                var catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                var view = new PartyLoadoutView(new VisualElement(), null, null, null);
                view.Show(catalog, session.Party, session);
                return new PrepareFixture(catalog, session, view);
            }

            public IItemTemplate FirstStashTemplate()
            {
                return this.Session.Town.Stash.TemplateAt(0);
            }

            public int FirstOccupiedStashSlot(IItemTemplate item)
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

            public int FirstEmptyStashSlotAfter(int sourceSlot)
            {
                int start = sourceSlot + 1;
                for (int i = start; i < this.Session.Town.Stash.SlotCount + 8; i++)
                {
                    if (this.Session.Town.Stash.ItemAt(i) == null)
                    {
                        return i;
                    }
                }

                return start;
            }

            public HudIconPayload StashPayload(IItemTemplate item, int slotIndex)
            {
                return new HudIconPayload(
                    HudIconKind.Equipment,
                    "stash",
                    true,
                    null,
                    item.Name,
                    item,
                    null,
                    null,
                    null,
                    null,
                    false,
                    slotIndex);
            }

            public HudIconPayload InventoryPayload(IItemTemplate item, int slotIndex)
            {
                return new HudIconPayload(
                    HudIconKind.Equipment,
                    "inventory",
                    true,
                    null,
                    item.Name,
                    item,
                    null,
                    null,
                    null,
                    null,
                    false,
                    slotIndex);
            }

            public HudDropTarget EmptyStashTarget(int slotIndex)
            {
                return new HudDropTarget(
                    "stash",
                    true,
                    null,
                    null,
                    EquipmentSlot.Weapon,
                    false,
                    null,
                    slotIndex);
            }

            public HudDropTarget EmptyInventoryTarget(int slotIndex)
            {
                return new HudDropTarget(
                    "inventory",
                    true,
                    null,
                    null,
                    EquipmentSlot.Weapon,
                    false,
                    null,
                    slotIndex);
            }
        }
    }
}
