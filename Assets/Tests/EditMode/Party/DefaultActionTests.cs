using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class DefaultActionTests
    {
        [Test]
        public void GivenUnequippedEquipmentAndEmptyLegalLoadoutActionSlot_WhenPlayerLeftClicksTheEquipment_ThenItEquipsIntoThatActionSlot()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreateAdventure();
            fixture.Party.TryAddItem(fixture.WarHammer);
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon));

            // When
            fixture.View.PerformDefault(fixture.InventoryEquipmentPayload(fixture.WarHammer));

            // Then
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WarHammer));
        }

        [Test]
        public void GivenEquippedEquipment_WhenPlayerLeftClicksIt_ThenItUnequipsIntoTheInventory()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreateAdventure();
            fixture.Party.TryAddItem(fixture.WarHammer);
            Assert.IsTrue(fixture.Party.TryEquip(fixture.Rowan, fixture.WarHammer).IsCompatible);

            // When
            fixture.View.PerformDefault(fixture.EquippedEquipmentPayload(fixture.WarHammer, EquipmentSlot.Weapon));

            // Then
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon));
            Assert.IsTrue(fixture.Party.ContainsInInventory(fixture.WarHammer));
        }

        [Test]
        public void GivenUnequippedAbilityOrbAndEmptyEarlierAbilityOrbActionSlot_WhenPlayerLeftClicksTheAbilityOrb_ThenItEquipsIntoTheFirstEmptyAbilityOrbActionSlot()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreateAdventure();
            fixture.Party.TryAddItem(fixture.Fireball);
            fixture.Party.TryAddItem(fixture.FrostNova);
            Assert.IsTrue(fixture.Party.TryEquipAbilityOrbAt(fixture.Rowan, fixture.FrostNova, 3).IsCompatible);

            // When
            fixture.View.PerformDefault(fixture.InventoryAbilityOrbPayload(fixture.Fireball));

            // Then
            CharacterLoadout loadout = fixture.Party.CharacterOrbs(fixture.Rowan);
            Assert.AreEqual(fixture.Fireball.Id, loadout.AbilityOrbAt(0).AbilityOrb.Id);
            Assert.IsNull(loadout.AbilityOrbAt(1));
            Assert.IsNull(loadout.AbilityOrbAt(2));
            Assert.AreEqual(fixture.FrostNova.Id, loadout.AbilityOrbAt(3).AbilityOrb.Id);
        }

        [Test]
        public void GivenFullLegalLoadoutActionSlots_WhenPlayerLeftClicksAnUnequippedOrb_ThenItSwapsWithTheFirstOccupiedLegalActionSlot()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreateAdventure();
            fixture.FillAbilityOrbActionSlots();
            fixture.Party.TryAddItem(fixture.Challenge);
            IItemTemplate firstOccupied = fixture.Party.CharacterOrbs(fixture.Rowan).AbilityOrbAt(0).AbilityOrb;

            // When
            fixture.View.PerformDefault(fixture.InventoryAbilityOrbPayload(fixture.Challenge));

            // Then
            CharacterLoadout loadout = fixture.Party.CharacterOrbs(fixture.Rowan);
            Assert.AreEqual(fixture.Challenge.Id, loadout.AbilityOrbAt(0).AbilityOrb.Id);
            Assert.AreEqual(fixture.FrostNova.Id, loadout.AbilityOrbAt(1).AbilityOrb.Id);
            Assert.IsNull(loadout.FindAbility(firstOccupied));
        }

        [Test]
        public void GivenDefaultActionAbilityOrbSwap_WhenTheLoadoutRefreshes_ThenTheDisplacedOrbIsInTheInventory()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreateAdventure();
            fixture.FillAbilityOrbActionSlots();
            fixture.Party.TryAddItem(fixture.Challenge);
            IItemTemplate displaced = fixture.Party.CharacterOrbs(fixture.Rowan).AbilityOrbAt(0).AbilityOrb;

            // When
            fixture.View.PerformDefault(fixture.InventoryAbilityOrbPayload(fixture.Challenge));
            fixture.View.Refresh();

            // Then
            Assert.IsTrue(fixture.Party.ContainsInInventory(displaced));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Challenge));
        }

        [Test]
        public void GivenPrepareFullLegalLoadoutActionSlotsAndAStashOrb_WhenPlayerLeftClicksTheStashOrb_ThenTheOrbEquipsAndTheDisplacedLoadoutItemEntersTheInventory()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreatePrepare();
            fixture.TakeAndFillAbilityOrbActionSlots();
            Assert.Greater(fixture.Session.Town.Stash.Count(fixture.Challenge), 0);
            IItemTemplate displaced = fixture.Party.CharacterOrbs(fixture.Rowan).AbilityOrbAt(0).AbilityOrb;

            // When
            fixture.View.PerformDefault(fixture.StashAbilityOrbPayload(fixture.Challenge));

            // Then
            Assert.AreEqual(fixture.Challenge.Id, fixture.Party.CharacterOrbs(fixture.Rowan).AbilityOrbAt(0).AbilityOrb.Id);
            Assert.IsTrue(fixture.Party.ContainsInInventory(displaced));
            Assert.AreEqual(0, fixture.Session.Town.Stash.Count(displaced));
            Assert.AreEqual(0, fixture.Session.Town.Stash.Count(fixture.Challenge));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Challenge));
        }

        [Test]
        public void GivenDisplacedItemThatCannotEnterTheInventory_WhenDefaultActionWouldSwap_ThenNothingMoves()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreateAdventure();
            fixture.FillAbilityOrbActionSlots();
            fixture.Party.TryAddItem(fixture.Challenge);
            IItemTemplate firstOccupied = fixture.Party.CharacterOrbs(fixture.Rowan).AbilityOrbAt(0).AbilityOrb;
            fixture.View.LockContainer("Inventory");

            // When
            fixture.View.PerformDefault(fixture.InventoryAbilityOrbPayload(fixture.Challenge));

            // Then
            CharacterLoadout loadout = fixture.Party.CharacterOrbs(fixture.Rowan);
            Assert.AreEqual(firstOccupied.Id, loadout.AbilityOrbAt(0).AbilityOrb.Id);
            Assert.AreEqual(fixture.Fireball.Id, loadout.FindAbility(fixture.Fireball).AbilityOrb.Id);
            Assert.IsTrue(fixture.Party.ContainsInInventory(fixture.Challenge));
            Assert.IsFalse(fixture.Party.ContainsInInventory(firstOccupied));
            Assert.IsNull(loadout.FindAbility(fixture.Challenge));
        }

        [Test]
        public void GivenSupportOrbNoSelectedAbilityOrbAndFirstEquippedAbilityOrbCannotTakeThatSupportOrb_WhenPlayerLeftClicksTheSupportOrb_ThenItLinksToTheFirstCompatibleEquippedAbilityOrb()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreateAdventure();
            fixture.Party.TryAddItem(fixture.ShieldWall);
            fixture.Party.TryAddItem(fixture.Fireball);
            fixture.Party.TryAddItem(fixture.WiderBurst);
            Assert.IsTrue(fixture.Party.TryEquipAbilityOrbAt(fixture.Rowan, fixture.ShieldWall, 0).IsCompatible);
            Assert.IsTrue(fixture.Party.TryEquipAbilityOrbAt(fixture.Rowan, fixture.Fireball, 1).IsCompatible);
            Assert.IsFalse(fixture.Party.PreviewLink(fixture.ShieldWall, fixture.WiderBurst).IsCompatible);
            Assert.IsTrue(fixture.Party.PreviewLink(fixture.Fireball, fixture.WiderBurst).IsCompatible);

            // When
            fixture.View.PerformDefault(fixture.InventorySupportOrbPayload(fixture.WiderBurst));

            // Then
            CharacterLoadout loadout = fixture.Party.CharacterOrbs(fixture.Rowan);
            Assert.AreEqual(0, loadout.FindAbility(fixture.ShieldWall).SupportOrbs.Count);
            Assert.AreEqual(fixture.WiderBurst.Id, loadout.FindAbility(fixture.Fireball).SupportOrbAt(0).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WiderBurst));
        }

        [Test]
        public void GivenEquippedAbilityOrbWithLinkedSupportOrbsAndFullAbilityOrbActionSlots_WhenDefaultActionSwapsThatAbilityOrb_ThenThoseSupportOrbsStayLinkedToTheDisplacedAbilityOrbInTheInventory()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreateAdventure();
            fixture.FillAbilityOrbActionSlots();
            fixture.Party.TryAddItem(fixture.IncreasedArea);
            fixture.Party.TryAddItem(fixture.Burning);
            fixture.Party.TryAddItem(fixture.Challenge);
            Assert.IsTrue(fixture.Party.TryLinkSupport(fixture.Rowan, fixture.Fireball, fixture.IncreasedArea).IsCompatible);
            Assert.IsTrue(fixture.Party.TryLinkSupport(fixture.Rowan, fixture.Fireball, fixture.Burning).IsCompatible);

            // When
            fixture.View.PerformDefault(fixture.InventoryAbilityOrbPayload(fixture.Challenge));

            // Then
            Assert.AreEqual(fixture.Challenge.Id, fixture.Party.CharacterOrbs(fixture.Rowan).AbilityOrbAt(0).AbilityOrb.Id);
            Assert.IsTrue(fixture.Party.ContainsInInventory(fixture.Fireball));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.IncreasedArea));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Burning));
            CollectionAssert.AreEqual(
                new[] { fixture.IncreasedArea.Id, fixture.Burning.Id },
                fixture.LinkedSupportIds(fixture.Fireball));
        }

        [Test]
        public void GivenEquippedPassiveOrb_WhenPlayerLeftClicksIt_ThenItUnequipsIntoTheInventory()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreateAdventure();
            fixture.Party.TryAddItem(fixture.Focus);
            Assert.IsTrue(fixture.Party.TryEquipPassiveOrb(fixture.Rowan, fixture.Focus).IsCompatible);

            // When
            fixture.View.PerformDefault(fixture.EquippedPassivePayload(fixture.Focus));

            // Then
            Assert.AreEqual(-1, fixture.Party.EnsureCharacter(fixture.Rowan).SlotIndexOfPassiveOrb(fixture.Focus));
            Assert.IsTrue(fixture.Party.ContainsInInventory(fixture.Focus));
        }

        [Test]
        public void GivenLockedLoadoutActionSlot_WhenPlayerLeftClicksEquippedEquipment_ThenTheEquipmentStaysEquipped()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreateAdventure();
            fixture.Party.TryAddItem(fixture.WarHammer);
            Assert.IsTrue(fixture.Party.TryEquip(fixture.Rowan, fixture.WarHammer).IsCompatible);
            fixture.View.LockContainer("Loadout");

            // When
            fixture.View.PerformDefault(fixture.EquippedEquipmentPayload(fixture.WarHammer, EquipmentSlot.Weapon));

            // Then
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WarHammer));
        }

        [Test]
        public void GivenAnActionButton_WhenPlayerRightClicksIt_ThenTheContextMenuListsOnlyLegalActions()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreatePrepare();
            Assert.IsTrue(fixture.Session.TryTakeFromStash(fixture.WarHammer).IsCompatible);
            fixture.View.Refresh();

            // When
            IReadOnlyList<HudMenuAction> actions = fixture.View.MenuFor(fixture.InventoryEquipmentPayload(fixture.WarHammer));

            // Then
            CollectionAssert.AreEqual(new[] { "Equip", "Return to Stash" }, fixture.MenuLabels(actions));
        }

        [Test]
        public void GivenAbilityLibraryActionButtonOutsideCombat_WhenPlayerRightClicksIt_ThenTheContextMenuDoesNotListUse()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreatePrepare();

            // When
            IReadOnlyList<HudMenuAction> actions = fixture.View.MenuFor(fixture.AbilityLibraryPayload(fixture.Catalog.AttackAbility));

            // Then
            CollectionAssert.DoesNotContain(fixture.MenuLabels(actions), "Use");
            CollectionAssert.Contains(fixture.MenuLabels(actions), "Inspect");
        }

        [Test]
        public void GivenLoadoutActionButtonDuringCombatEncounter_WhenPlayerRightClicksIt_ThenTheContextMenuDoesNotListEquipOrUnequip()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreateAdventure();
            fixture.Party.TryAddItem(fixture.WarHammer);
            Assert.IsTrue(fixture.Party.TryEquip(fixture.Rowan, fixture.WarHammer).IsCompatible);
            fixture.View.SetCombatEncounterActive(true);

            // When
            IReadOnlyList<HudMenuAction> equippedMenu = fixture.View.MenuFor(
                fixture.EquippedEquipmentPayload(fixture.WarHammer, EquipmentSlot.Weapon));
            fixture.Party.TryAddItem(fixture.IronSword);
            IReadOnlyList<HudMenuAction> inventoryMenu = fixture.View.MenuFor(
                fixture.InventoryEquipmentPayload(fixture.IronSword));

            // Then
            CollectionAssert.DoesNotContain(fixture.MenuLabels(equippedMenu), "Unequip");
            CollectionAssert.DoesNotContain(fixture.MenuLabels(equippedMenu), "Equip");
            CollectionAssert.DoesNotContain(fixture.MenuLabels(inventoryMenu), "Equip");
            CollectionAssert.DoesNotContain(fixture.MenuLabels(inventoryMenu), "Unequip");
        }

        [Test]
        public void GivenStashEquipmentActionButtonInPrepare_WhenPlayerLeftClicksIt_ThenThatEquipmentEquipsToTheSelectedCharacterAndDoesNotEnterTheInventory()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreatePrepare();
            int stashBefore = fixture.Session.Town.Stash.Count(fixture.WarHammer);
            Assert.Greater(stashBefore, 0);
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon));

            // When
            fixture.View.PerformDefault(fixture.StashEquipmentPayload(fixture.WarHammer));

            // Then
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon).Id);
            Assert.AreEqual(stashBefore - 1, fixture.Session.Town.Stash.Count(fixture.WarHammer));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WarHammer));
        }

        [Test]
        public void GivenStashConsumableInPrepare_WhenPlayerLeftClicksIt_ThenItEntersTheInventory()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreatePrepare();
            int stashBefore = fixture.Session.Town.Stash.Count(fixture.HealthPotion);
            Assert.Greater(stashBefore, 0);

            // When
            fixture.View.PerformDefault(fixture.StashConsumablePayload(fixture.HealthPotion));

            // Then
            Assert.AreEqual(stashBefore - 1, fixture.Session.Town.Stash.Count(fixture.HealthPotion));
            Assert.IsTrue(fixture.Party.ContainsInInventory(fixture.HealthPotion));
        }

        [Test]
        public void GivenLockedInventoryAndEmptyWeaponActionSlot_WhenPlayerLeftClicksStashEquipment_ThenThatEquipmentEquipsFromTheStash()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreatePrepare();
            fixture.View.LockContainer("Inventory");
            int stashBefore = fixture.Session.Town.Stash.Count(fixture.WarHammer);
            Assert.Greater(stashBefore, 0);
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon));

            // When
            fixture.View.PerformDefault(fixture.StashEquipmentPayload(fixture.WarHammer));

            // Then
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon).Id);
            Assert.AreEqual(stashBefore - 1, fixture.Session.Town.Stash.Count(fixture.WarHammer));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WarHammer));
        }

        [Test]
        public void GivenUniqueSupportOrbAlreadyLinkedToTheFirstCompatibleAbilityOrb_WhenPlayerLeftClicksTheSupportOrb_ThenItLinksToTheNextCompatibleAbilityOrb()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreateAdventure();
            fixture.Party.TryAddItem(fixture.Fireball);
            fixture.Party.TryAddItem(fixture.FrostNova);
            fixture.Party.TryAddItem(fixture.Burning);
            fixture.Party.TryAddItem(fixture.Burning);
            Assert.IsTrue(fixture.Party.TryEquipAbilityOrbAt(fixture.Rowan, fixture.Fireball, 0).IsCompatible);
            Assert.IsTrue(fixture.Party.TryEquipAbilityOrbAt(fixture.Rowan, fixture.FrostNova, 1).IsCompatible);
            Assert.IsTrue(fixture.Party.PreviewLink(fixture.Fireball, fixture.Burning).IsCompatible);
            Assert.IsTrue(fixture.Party.PreviewLink(fixture.FrostNova, fixture.Burning).IsCompatible);
            Assert.IsTrue(fixture.Burning.SupportUniquePerAbility);
            Assert.IsTrue(fixture.Party.TryLinkSupport(fixture.Rowan, fixture.Fireball, fixture.Burning).IsCompatible);

            // When
            fixture.View.PerformDefault(fixture.InventorySupportOrbPayload(fixture.Burning));

            // Then
            CharacterLoadout loadout = fixture.Party.CharacterOrbs(fixture.Rowan);
            Assert.AreEqual(fixture.Burning.Id, loadout.FindAbility(fixture.Fireball).SupportOrbAt(0).Id);
            Assert.AreEqual(fixture.Burning.Id, loadout.FindAbility(fixture.FrostNova).SupportOrbAt(0).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Burning));
        }

        [Test]
        public void GivenStashEquipmentInPrepare_WhenPlayerChoosesTake_ThenTheEquipmentEntersTheInventoryWithoutEquipping()
        {
            // Given
            DefaultActionFixture fixture = DefaultActionFixture.CreatePrepare();
            IReadOnlyList<HudMenuAction> actions = fixture.View.MenuFor(fixture.StashEquipmentPayload(fixture.WarHammer));
            HudMenuAction take = fixture.FindMenuAction(actions, "Take");
            int stashBefore = fixture.Session.Town.Stash.Count(fixture.WarHammer);
            Assert.IsNotNull(take);
            Assert.Greater(stashBefore, 0);

            // When
            take.Invoke();

            // Then
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon));
            Assert.AreEqual(stashBefore - 1, fixture.Session.Town.Stash.Count(fixture.WarHammer));
            Assert.IsTrue(fixture.Party.ContainsInInventory(fixture.WarHammer));
        }

        private sealed class DefaultActionFixture
        {
            private DefaultActionFixture(
                GameCatalog catalog,
                PartyModel party,
                GameSession session,
                PartyLoadoutView view)
            {
                this.Catalog = catalog;
                this.Party = party;
                this.Session = session;
                this.View = view;
                this.Rowan = party.PartyMembers.Count > 0
                    ? party.PartyMembers[0]
                    : CatalogFind.Character(catalog, "rowan");
                this.WarHammer = CatalogFind.Item(catalog, "war_hammer");
                this.IronSword = CatalogFind.Item(catalog, "iron_sword");
                this.Fireball = CatalogFind.Item(catalog, "orb_fireball");
                this.FrostNova = CatalogFind.Item(catalog, "orb_frost_nova");
                this.ShieldWall = CatalogFind.Item(catalog, "orb_shield_wall");
                this.HealingLight = CatalogFind.Item(catalog, "orb_healing_light");
                this.Challenge = CatalogFind.Item(catalog, "orb_challenge");
                this.WiderBurst = CatalogFind.Item(catalog, "support_fireball_meteor_heart");
                this.IncreasedArea = CatalogFind.Item(catalog, "support_increased_area");
                this.Burning = CatalogFind.Item(catalog, "support_burning");
                this.Focus = CatalogFind.Item(catalog, "passive_focus");
                this.HealthPotion = CatalogFind.Item(catalog, "health_potion");
            }

            public GameCatalog Catalog { get; }

            public PartyModel Party { get; }

            public GameSession Session { get; }

            public PartyLoadoutView View { get; }

            public ICharacterTemplate Rowan { get; }

            public IItemTemplate WarHammer { get; }

            public IItemTemplate IronSword { get; }

            public IItemTemplate Fireball { get; }

            public IItemTemplate FrostNova { get; }

            public IItemTemplate ShieldWall { get; }

            public IItemTemplate HealingLight { get; }

            public IItemTemplate Challenge { get; }

            public IItemTemplate WiderBurst { get; }

            public IItemTemplate IncreasedArea { get; }

            public IItemTemplate Burning { get; }

            public IItemTemplate Focus { get; }

            public IItemTemplate HealthPotion { get; }

            public static DefaultActionFixture CreateAdventure()
            {
                GameCatalog catalog = new GameCatalog();
                PartyModel party = PartyModel.CreateStartingParty(catalog);
                PartyLoadoutView view = new PartyLoadoutView(new VisualElement(), null, null, null);
                view.Show(catalog, party);
                return new DefaultActionFixture(catalog, party, null, view);
            }

            public static DefaultActionFixture CreatePrepare()
            {
                GameCatalog catalog = new GameCatalog();
                GameSession session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                GameSessionPartyFixture.ClearLoadoutsToStash(session);
                PartyLoadoutView view = new PartyLoadoutView(new VisualElement(), null, null, null);
                view.Show(catalog, session.Party, session);
                return new DefaultActionFixture(catalog, session.Party, session, view);
            }

            public void FillAbilityOrbActionSlots()
            {
                this.Party.TryAddItem(this.Fireball);
                this.Party.TryAddItem(this.FrostNova);
                this.Party.TryAddItem(this.ShieldWall);
                this.Party.TryAddItem(this.HealingLight);
                Assert.IsTrue(this.Party.TryEquipAbilityOrbAt(this.Rowan, this.Fireball, 0).IsCompatible);
                Assert.IsTrue(this.Party.TryEquipAbilityOrbAt(this.Rowan, this.FrostNova, 1).IsCompatible);
                Assert.IsTrue(this.Party.TryEquipAbilityOrbAt(this.Rowan, this.ShieldWall, 2).IsCompatible);
                Assert.IsTrue(this.Party.TryEquipAbilityOrbAt(this.Rowan, this.HealingLight, 3).IsCompatible);
            }

            public void TakeAndFillAbilityOrbActionSlots()
            {
                Assert.IsTrue(this.Session.TryTakeFromStash(this.Fireball).IsCompatible);
                Assert.IsTrue(this.Session.TryTakeFromStash(this.FrostNova).IsCompatible);
                Assert.IsTrue(this.Session.TryTakeFromStash(this.ShieldWall).IsCompatible);
                Assert.IsTrue(this.Session.TryTakeFromStash(this.HealingLight).IsCompatible);
                Assert.IsTrue(this.Party.TryEquipAbilityOrbAt(this.Rowan, this.Fireball, 0).IsCompatible);
                Assert.IsTrue(this.Party.TryEquipAbilityOrbAt(this.Rowan, this.FrostNova, 1).IsCompatible);
                Assert.IsTrue(this.Party.TryEquipAbilityOrbAt(this.Rowan, this.ShieldWall, 2).IsCompatible);
                Assert.IsTrue(this.Party.TryEquipAbilityOrbAt(this.Rowan, this.HealingLight, 3).IsCompatible);
                this.View.Refresh();
            }

            public HudIconPayload InventoryEquipmentPayload(IItemTemplate item)
            {
                return new HudIconPayload(HudIconKind.Equipment, "inventory", true, null, item.Name, item);
            }

            public HudIconPayload EquippedEquipmentPayload(IItemTemplate item, EquipmentSlot slot)
            {
                return new HudIconPayload(
                    HudIconKind.Equipment,
                    slot.ToString(),
                    false,
                    null,
                    item.Name,
                    item,
                    null,
                    null,
                    this.Rowan);
            }

            public HudIconPayload InventoryAbilityOrbPayload(IItemTemplate abilityOrb)
            {
                return new HudIconPayload(HudIconKind.AbilityOrb, "inventory", true, null, abilityOrb.Name, abilityOrb);
            }

            public HudIconPayload StashAbilityOrbPayload(IItemTemplate abilityOrb)
            {
                return new HudIconPayload(HudIconKind.AbilityOrb, "stash", true, null, abilityOrb.Name, abilityOrb);
            }

            public HudIconPayload InventorySupportOrbPayload(IItemTemplate supportOrb)
            {
                return new HudIconPayload(HudIconKind.SupportOrb, "inventory", true, null, supportOrb.Name, supportOrb);
            }

            public HudIconPayload EquippedPassivePayload(IItemTemplate passiveOrb)
            {
                return new HudIconPayload(
                    HudIconKind.Passive,
                    "assigned",
                    false,
                    null,
                    passiveOrb.Name,
                    passiveOrb,
                    null,
                    null,
                    this.Rowan);
            }

            public HudIconPayload StashEquipmentPayload(IItemTemplate item)
            {
                return new HudIconPayload(HudIconKind.Equipment, "stash", true, null, item.Name, item);
            }

            public HudIconPayload StashConsumablePayload(IItemTemplate item)
            {
                return new HudIconPayload(HudIconKind.Consumable, "stash", true, null, item.Name, item);
            }

            public HudIconPayload AbilityLibraryPayload(Tactics.Runtime.Domain.Abilities.IAbilityTemplate ability)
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

            public string[] MenuLabels(IReadOnlyList<HudMenuAction> actions)
            {
                string[] labels = new string[actions.Count];
                for (int i = 0; i < actions.Count; i++)
                {
                    labels[i] = actions[i].Label;
                }

                return labels;
            }

            public HudMenuAction FindMenuAction(IReadOnlyList<HudMenuAction> actions, string label)
            {
                for (int i = 0; i < actions.Count; i++)
                {
                    if (actions[i].Label == label)
                    {
                        return actions[i];
                    }
                }

                return null;
            }

            public string[] LinkedSupportIds(IItemTemplate abilityOrb)
            {
                List<string> ids = new List<string>();
                foreach (IItemTemplate support in this.Party.LinkedSupportOrbs(abilityOrb))
                {
                    ids.Add(support.Id);
                }

                return ids.ToArray();
            }
        }
    }
}
