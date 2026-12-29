using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Presentation.ActionSlots;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using Tactics.Tests.EditMode.Party;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Campsite
{
    public class CampsiteSetupTests
    {
        [Test]
        public void GivenCampsite_WhenPlayerChangesLoadout_ThenLoadoutUpdates()
        {
            // Given
            CampsiteSetupFixture fixture = CampsiteSetupFixture.ArriveAtCampsite();
            IItemTemplate equipped = fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon);
            Assert.IsNotNull(equipped);

            // When
            fixture.View.ApplyDrop(
                fixture.EquippedWeaponPayload(equipped),
                fixture.InventoryTarget());

            // Then
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon));
            Assert.IsTrue(fixture.Party.ContainsInInventory(equipped));
            int landedSlot = fixture.Party.Inventory.FirstMatchingSlot(equipped);
            Assert.GreaterOrEqual(landedSlot, 0);
            Assert.AreEqual(equipped.Id, fixture.Party.Inventory.TemplateAt(landedSlot).Id);
        }

        [Test]
        public void GivenCampsite_WhenPlayerMovesInventoryItem_ThenInventoryUpdates()
        {
            // Given
            CampsiteSetupFixture fixture = CampsiteSetupFixture.ArriveAtCampsite();
            int fromSlot = fixture.Party.Inventory.FirstMatchingSlot(fixture.Potion);
            Assert.GreaterOrEqual(fromSlot, 0);
            int toSlot = fixture.FirstEmptyInventorySlot();
            Assert.GreaterOrEqual(toSlot, 0);
            Assert.AreNotEqual(fromSlot, toSlot);

            // When
            fixture.View.ApplyDrop(
                fixture.InventoryConsumablePayload(fixture.Potion, fromSlot),
                fixture.EmptyInventoryTarget(toSlot));

            // Then
            Assert.IsNull(fixture.Party.Inventory.ItemAt(fromSlot));
            Assert.AreEqual(fixture.Potion.Id, fixture.Party.Inventory.TemplateAt(toSlot).Id);
        }

        [Test]
        public void GivenCampsite_WhenPlayerRearrangesActionBar_ThenShortcutMoves()
        {
            // Given
            CampsiteSetupFixture fixture = CampsiteSetupFixture.ArriveAtCampsite();
            IReadOnlyList<ActionBarShortcut> slots = fixture.Party.ActionBarSlots(fixture.Rowan);
            Assert.AreEqual(12, slots.Count);
            IAbilityTemplate first = slots[0].Ability;
            IAbilityTemplate second = slots[1].Ability;
            Assert.IsNotNull(first);
            Assert.IsNotNull(second);

            // When
            fixture.View.ApplyDrop(fixture.ActionBarAbilityPayload(first, 0), fixture.ActionBarTarget(1, false));

            // Then
            Assert.AreEqual(second.Id, fixture.Party.ActionBarSlots(fixture.Rowan)[0].Ability.Id);
            Assert.AreEqual(first.Id, fixture.Party.ActionBarSlots(fixture.Rowan)[1].Ability.Id);
        }

        [Test]
        public void GivenCampsite_WhenPlayerUsesConsumable_ThenConsumableIsSpentFromInventory()
        {
            // Given
            CampsiteSetupFixture fixture = CampsiteSetupFixture.ArriveAtCampsite();
            int potionsBefore = fixture.Party.AvailableCount(fixture.Potion);
            Assert.Greater(potionsBefore, 0);

            // When
            fixture.View.PerformDefault(fixture.InventoryConsumablePayload(fixture.Potion, fixture.Party.Inventory.FirstMatchingSlot(fixture.Potion)));

            // Then
            Assert.AreEqual(potionsBefore - 1, fixture.Party.AvailableCount(fixture.Potion));
        }

        [Test]
        public void GivenCampsite_WhenPlayerLooksForStashOrPartySwap_ThenNeitherIsAvailable()
        {
            // Given
            CampsiteSetupFixture fixture = CampsiteSetupFixture.ArriveAtCampsite();
            string[] memberIds = fixture.PartyMemberIds();
            IItemTemplate leftover = CatalogFind.Item(fixture.Catalog, "oak_bow");
            int stashBowBefore = fixture.Session.Town.Stash.Count(leftover);

            // When
            CompatibilityResult take = fixture.Session.TryTakeFromStash(leftover);
            CompatibilityResult returned = fixture.Session.TryReturnToStash(fixture.Potion);
            fixture.View.Refresh();

            // Then
            Assert.IsFalse(fixture.Session.CanReachStash);
            Assert.IsFalse(take.IsCompatible);
            Assert.IsFalse(returned.IsCompatible);
            Assert.AreEqual(stashBowBefore, fixture.Session.Town.Stash.Count(leftover));
            Assert.IsTrue(fixture.Party.ContainsInInventory(fixture.Potion));
            Assert.AreEqual(DisplayStyle.None, fixture.StashColumn.style.display.value);
            CollectionAssert.AreEqual(memberIds, fixture.PartyMemberIds());
        }

        [Test]
        public void GivenCampsiteAfterRest_WhenPartySetupIsOpened_ThenLoadoutInventoryAbilityLibraryAndActionBarAreAvailable()
        {
            // Given
            CampsiteSetupFixture fixture = CampsiteSetupFixture.ArriveAtCampsite();

            // When
            fixture.View.Show(fixture.Catalog, fixture.Party, fixture.Session);
            fixture.View.Refresh();

            // Then
            Assert.IsNotNull(fixture.Session.Adventure.CurrentCampsite);
            Assert.IsFalse(fixture.Session.IsCombatEncounterInProgress);
            Assert.IsNotNull(fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon));
            Assert.IsTrue(fixture.Party.ContainsInInventory(fixture.Potion));
            Assert.Greater(fixture.AbilitySlots.childCount, 0);
            Assert.AreEqual(12, fixture.Party.ActionBarSlots(fixture.Rowan).Count);
            Assert.IsTrue(fixture.View.CanDrop(
                fixture.EquippedWeaponPayload(fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon)),
                fixture.InventoryTarget()));
        }

        [Test]
        public void GivenCampsite_WhenPlayerInspectsCharacter_ThenAbilityLibraryIsVisible()
        {
            // Given
            CampsiteSetupFixture fixture = CampsiteSetupFixture.ArriveAtCampsite();

            // When
            fixture.View.SelectPartyMember(fixture.Rowan);
            List<string> libraryNames = fixture.LibraryAbilityNames();

            // Then
            CollectionAssert.Contains(libraryNames, fixture.Catalog.AttackAbility.Name);
            CollectionAssert.Contains(libraryNames, fixture.Catalog.DefendAbility.Name);
        }

        [Test]
        public void GivenCampsite_WhenPlayerLeftClicksAbilityLibraryAbility_ThenAbilityIsInspectedAndNotUsed()
        {
            // Given
            CampsiteSetupFixture fixture = CampsiteSetupFixture.ArriveAtCampsite();
            string[] slotsBefore = fixture.SlotIds();
            IAbilityTemplate attack = fixture.Catalog.AttackAbility;

            // When
            fixture.View.PerformDefault(fixture.LibraryAbilityPayload(attack));

            // Then
            CollectionAssert.AreEqual(slotsBefore, fixture.SlotIds());
            Assert.IsFalse(fixture.Session.IsCombatEncounterInProgress);
            CollectionAssert.Contains(fixture.LibraryAbilityNames(), attack.Name);
        }

        [Test]
        public void GivenCampsiteAndUnlockedLoadout_WhenPlayerUnequipsEquipment_ThenEquipmentEntersInventory()
        {
            // Given
            CampsiteSetupFixture fixture = CampsiteSetupFixture.ArriveAtCampsite();
            IItemTemplate equipped = fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon);
            Assert.IsNotNull(equipped);
            Assert.IsFalse(fixture.Session.IsCombatEncounterInProgress);

            // When
            fixture.View.PerformDefault(fixture.EquippedWeaponPayload(equipped));

            // Then
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon));
            Assert.IsTrue(fixture.Party.ContainsInInventory(equipped));
            int unequippedSlot = fixture.Party.Inventory.FirstMatchingSlot(equipped);
            Assert.GreaterOrEqual(unequippedSlot, 0);
            Assert.AreEqual(equipped.Id, fixture.Party.Inventory.TemplateAt(unequippedSlot).Id);
        }

        [Test]
        public void GivenCampsite_WhenPlayerUsesConsumableOnSelectedCharacter_ThenUseEffectsApplyAndItemIsSpent()
        {
            // Given
            CampsiteSetupFixture fixture = CampsiteSetupFixture.ArriveAtCampsite();
            int maxHealth = fixture.Party.Evaluate(fixture.Rowan).MaxHealth;
            fixture.Party.RecordCarriedHealth(fixture.Rowan, 1);
            int potionsBefore = fixture.Party.AvailableCount(fixture.Potion);
            Assert.Greater(potionsBefore, 0);

            // When
            fixture.View.PerformDefault(fixture.InventoryConsumablePayload(
                fixture.Potion,
                fixture.Party.Inventory.FirstMatchingSlot(fixture.Potion)));

            // Then
            Assert.AreEqual(potionsBefore - 1, fixture.Party.AvailableCount(fixture.Potion));
            Assert.IsTrue(fixture.Party.TryGetCarriedHealth(fixture.Rowan, out int health));
            Assert.Greater(health, 1);
            Assert.LessOrEqual(health, maxHealth);
        }

        [Test]
        public void GivenCampsite_WhenPlayerTriesStashTakeOrReturn_ThenStashActionFailsAndAdventureItemsStayWithParty()
        {
            // Given
            CampsiteSetupFixture fixture = CampsiteSetupFixture.ArriveAtCampsite();
            IItemTemplate leftover = CatalogFind.Item(fixture.Catalog, "oak_bow");
            int stashBowBefore = fixture.Session.Town.Stash.Count(leftover);
            int inventoryPotions = fixture.Party.AvailableCount(fixture.Potion);

            // When
            CompatibilityResult take = fixture.Session.TryTakeFromStash(leftover);
            CompatibilityResult returned = fixture.Session.TryReturnToStash(fixture.Potion);

            // Then
            Assert.IsFalse(take.IsCompatible);
            Assert.IsFalse(returned.IsCompatible);
            Assert.AreEqual(stashBowBefore, fixture.Session.Town.Stash.Count(leftover));
            Assert.AreEqual(inventoryPotions, fixture.Party.AvailableCount(fixture.Potion));
            Assert.IsFalse(fixture.Party.ContainsInInventory(leftover));
        }

        [Test]
        public void GivenCampsite_WhenPlayerLooksForRecruitOrPartySwap_ThenPartyMembershipStaysUnchanged()
        {
            // Given
            CampsiteSetupFixture fixture = CampsiteSetupFixture.ArriveAtCampsite();
            string[] memberIds = fixture.PartyMemberIds();
            int memberCount = fixture.Party.PartyMembers.Count;

            // When
            fixture.View.Show(fixture.Catalog, fixture.Party, fixture.Session);
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(memberCount, fixture.Party.PartyMembers.Count);
            CollectionAssert.AreEqual(memberIds, fixture.PartyMemberIds());
            Assert.IsFalse(fixture.Session.CanReachStash);
        }

        [Test]
        public void GivenCampsiteSetupChanges_WhenPlayerContinues_ThenNextDoorsAppearAndSetupChangesRemain()
        {
            // Given
            CampsiteSetupFixture fixture = CampsiteSetupFixture.ArriveAtCampsite();
            IItemTemplate equipped = fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon);
            fixture.View.ApplyDrop(fixture.EquippedWeaponPayload(equipped), fixture.InventoryTarget());
            Assert.IsTrue(fixture.Party.TryMoveActionBarShortcut(fixture.Rowan, 0, 5).IsCompatible);
            string movedId = fixture.Party.ActionBarSlots(fixture.Rowan)[5].Ability.Id;
            int fromSlot = fixture.Party.Inventory.FirstMatchingSlot(fixture.Potion);
            int toSlot = fixture.FirstEmptyInventorySlot();
            fixture.View.ApplyDrop(
                fixture.InventoryConsumablePayload(fixture.Potion, fromSlot),
                fixture.EmptyInventoryTarget(toSlot));

            // When
            fixture.Session.ContinueAfterRest();

            // Then
            Assert.IsNull(fixture.Session.Adventure.CurrentCampsite);
            Assert.IsTrue(fixture.Session.Adventure.IsAtOutset);
            Assert.AreEqual(2, fixture.Session.Adventure.Doors.Count);
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon));
            Assert.IsTrue(fixture.Party.ContainsInInventory(equipped));
            Assert.AreEqual(fixture.Potion.Id, fixture.Party.Inventory.TemplateAt(toSlot).Id);
            Assert.IsTrue(fixture.Party.ActionBarSlots(fixture.Rowan)[0].IsEmpty);
            Assert.AreEqual(movedId, fixture.Party.ActionBarSlots(fixture.Rowan)[5].Ability.Id);
        }

        [Test]
        public void GivenCampsiteSetup_WhenNextCombatEncounterStarts_ThenLoadoutContainersLockAgain()
        {
            // Given
            CampsiteSetupFixture fixture = CampsiteSetupFixture.ArriveThenContinueToSkirmish();
            IItemTemplate equipped = fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon);
            Assert.IsNotNull(equipped);
            fixture.View.Show(fixture.Catalog, fixture.Party, fixture.Session);
            fixture.View.SetCombatEncounterActive(true);

            // When
            fixture.View.ApplyDrop(
                fixture.EquippedWeaponPayload(equipped),
                fixture.InventoryTarget());

            // Then
            Assert.IsTrue(fixture.Session.IsCombatEncounterInProgress);
            Assert.AreEqual(equipped.Id, fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(equipped));
        }

        [Test]
        public void GivenFailedCampsiteLoadoutMove_WhenActionIsRejected_ThenItemsStayInOriginalContainers()
        {
            // Given
            CampsiteSetupFixture fixture = CampsiteSetupFixture.ArriveAtCampsite();
            IItemTemplate equipped = fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon);
            Assert.IsNotNull(equipped);

            // When
            fixture.View.ApplyDrop(
                fixture.EquippedWeaponPayload(equipped),
                fixture.ArmorTarget());

            // Then
            Assert.AreEqual(equipped.Id, fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(equipped));
        }

        private sealed class CampsiteSetupFixture
        {
            private CampsiteSetupFixture(
                GameCatalog catalog,
                GameSession session,
                PartyLoadoutView view,
                VisualElement root,
                VisualElement abilitySlots,
                VisualElement stashColumn,
                ICharacterTemplate rowan,
                IItemTemplate potion)
            {
                this.Catalog = catalog;
                this.Session = session;
                this.View = view;
                this.Root = root;
                this.AbilitySlots = abilitySlots;
                this.StashColumn = stashColumn;
                this.Rowan = rowan;
                this.Potion = potion;
            }

            public GameCatalog Catalog { get; }

            public GameSession Session { get; }

            public PartyLoadoutView View { get; }

            public VisualElement Root { get; }

            public VisualElement AbilitySlots { get; }

            public VisualElement StashColumn { get; }

            public ICharacterTemplate Rowan { get; }

            public IItemTemplate Potion { get; }

            public PartyModel Party => this.Session.Party;

            public static CampsiteSetupFixture ArriveAtCampsite()
            {
                return Arrive(false);
            }

            public static CampsiteSetupFixture ArriveThenContinueToSkirmish()
            {
                CampsiteSetupFixture fixture = Arrive(true);
                fixture.Session.ContinueAfterRest();
                fixture.Session.ChooseDoor(FirstSkirmishDoor(fixture.Session));
                Assert.IsTrue(fixture.Session.IsCombatEncounterInProgress);
                fixture.View.Show(fixture.Catalog, fixture.Party, fixture.Session);
                return fixture;
            }

            private static CampsiteSetupFixture Arrive(bool laterSkirmish)
            {
                GameCatalog catalog = new GameCatalog();
                GameSession session = CreateSessionOfferingCampsite(catalog, laterSkirmish);
                GameSessionPartyFixture.ClearLoadoutsToStash(session);
                ICharacterTemplate rowan = GameSessionPartyFixture.MemberAt(session.Party, 0);
                IItemTemplate hammer = CatalogFind.Item(catalog, "war_hammer");
                IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
                Assert.IsTrue(session.TryTakeFromStash(hammer).IsCompatible);
                Assert.IsTrue(session.TryTakeFromStash(potion).IsCompatible);
                Assert.IsTrue(session.Party.TryEquip(rowan, hammer).IsCompatible);
                session.Embark();
                int campsiteDoor = FirstCampsiteDoor(session);
                session.ChooseDoor(campsiteDoor);
                Assert.IsNotNull(session.Adventure.CurrentCampsite);
                Assert.IsTrue(session.Party.TryGetCarriedHealth(rowan, out int restedHealth));
                Assert.AreEqual(session.Party.Evaluate(rowan).MaxHealth, restedHealth);

                var root = new VisualElement();
                var abilitySlots = new VisualElement { name = "build-ability-slots" };
                var stashColumn = new VisualElement { name = "build-stash-column" };
                root.Add(abilitySlots);
                root.Add(stashColumn);
                var view = new PartyLoadoutView(root, null, null, null);
                view.Show(catalog, session.Party, session);
                if (!laterSkirmish)
                {
                    Assert.IsFalse(session.IsCombatEncounterInProgress);
                }

                return new CampsiteSetupFixture(
                    catalog,
                    session,
                    view,
                    root,
                    abilitySlots,
                    stashColumn,
                    rowan,
                    potion);
            }

            public HudIconPayload EquippedWeaponPayload(IItemTemplate weapon)
            {
                return new HudIconPayload(
                    HudIconKind.Equipment,
                    EquipmentSlot.Weapon.ToString(),
                    false,
                    null,
                    weapon.Name,
                    weapon,
                    null,
                    null,
                    this.Rowan);
            }

            public HudIconPayload InventoryConsumablePayload(IItemTemplate consumable, int slotIndex)
            {
                return new HudIconPayload(
                    HudIconKind.Consumable,
                    "inventory",
                    true,
                    null,
                    consumable.Name,
                    consumable,
                    null,
                    null,
                    null,
                    null,
                    false,
                    slotIndex);
            }

            public HudIconPayload LibraryAbilityPayload(IAbilityTemplate ability)
            {
                return new HudIconPayload(
                    HudIconKind.Ability,
                    "ability-library",
                    false,
                    null,
                    ability.Name,
                    null,
                    ability,
                    null,
                    this.Rowan);
            }

            public HudIconPayload ActionBarAbilityPayload(IAbilityTemplate ability, int slotIndex)
            {
                return new HudIconPayload(
                    HudIconKind.Ability,
                    "action-bar",
                    false,
                    null,
                    ability.Name,
                    null,
                    ability,
                    null,
                    this.Rowan,
                    slotIndex.ToString(),
                    false,
                    slotIndex);
            }

            public HudDropTarget InventoryTarget()
            {
                return new HudDropTarget("inventory", true);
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

            public HudDropTarget ArmorTarget()
            {
                return new HudDropTarget(
                    "equipment",
                    true,
                    this.Rowan,
                    null,
                    EquipmentSlot.Armor,
                    false,
                    null,
                    0);
            }

            public HudDropTarget ActionBarTarget(int slotIndex, bool isEmpty)
            {
                return new HudDropTarget(
                    "action-bar",
                    isEmpty,
                    this.Rowan,
                    null,
                    EquipmentSlot.Weapon,
                    false,
                    ActionButtonKinds.ActionBarKinds,
                    slotIndex);
            }

            public int FirstEmptyInventorySlot()
            {
                for (int i = 0; i < this.Party.Inventory.SlotCount; i++)
                {
                    if (this.Party.Inventory.ItemAt(i) == null)
                    {
                        return i;
                    }
                }

                return this.Party.Inventory.SlotCount;
            }

            public List<string> LibraryAbilityNames()
            {
                var names = new List<string>();
                for (int i = 0; i < this.AbilitySlots.childCount; i++)
                {
                    HudIconTile tile = this.AbilitySlots[i] as HudIconTile;
                    if (tile != null && !string.IsNullOrEmpty(tile.Caption))
                    {
                        names.Add(tile.Caption);
                    }
                }

                return names;
            }

            public string[] SlotIds()
            {
                IReadOnlyList<ActionBarShortcut> slots = this.Party.ActionBarSlots(this.Rowan);
                var ids = new string[slots.Count];
                for (int i = 0; i < slots.Count; i++)
                {
                    ActionBarShortcut slot = slots[i];
                    if (slot == null || slot.IsEmpty)
                    {
                        ids[i] = string.Empty;
                    }
                    else if (slot.Ability != null)
                    {
                        ids[i] = slot.Ability.Id;
                    }
                    else
                    {
                        ids[i] = slot.Consumable.Id;
                    }
                }

                return ids;
            }

            public string[] PartyMemberIds()
            {
                var ids = new string[this.Party.PartyMembers.Count];
                for (int i = 0; i < this.Party.PartyMembers.Count; i++)
                {
                    ids[i] = this.Party.PartyMembers[i].Id;
                }

                return ids;
            }

            private static GameSession CreateSessionOfferingCampsite(GameCatalog catalog, bool laterSkirmish)
            {
                for (int seed = 1; seed <= 80; seed++)
                {
                    var random = new System.Random(seed);
                    var session = new GameSession(
                        catalog,
                        new CombatRandom((minInclusive, maxExclusive) => random.Next(minInclusive, maxExclusive)));
                    session.Embark();
                    if (FirstCampsiteDoorOrMissing(session) < 0)
                    {
                        continue;
                    }

                    if (laterSkirmish)
                    {
                        session.ChooseDoor(FirstCampsiteDoor(session));
                        session.ContinueAfterRest();
                        if (FirstSkirmishDoorOrMissing(session) < 0)
                        {
                            continue;
                        }
                    }

                    var replay = new System.Random(seed);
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

            private static int FirstSkirmishDoor(GameSession session)
            {
                int door = FirstSkirmishDoorOrMissing(session);
                Assert.GreaterOrEqual(door, 0, "The Outset did not offer a Skirmish.");
                return door;
            }

            private static int FirstSkirmishDoorOrMissing(GameSession session)
            {
                for (int i = 0; i < session.Adventure.Doors.Count; i++)
                {
                    if (session.Adventure.Doors[i].Kind == AdventureStopKind.Skirmish)
                    {
                        return i;
                    }
                }

                return -1;
            }
        }
    }
}
