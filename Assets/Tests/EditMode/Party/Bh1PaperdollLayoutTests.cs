using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Presentation.ActionSlots;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEditor;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class Bh1PaperdollLayoutTests
    {
        [Test]
        public void GivenPrepare_WhenThePlayerSelectsACharacter_ThenThatCharacterShowsTheBh1PaperdollWithNamedEquipmentFrames()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.Prepare();

            // When
            fixture.View.SelectPartyMember(fixture.PartyMember);
            fixture.View.Refresh();

            // Then
            fixture.AssertBh1Paperdoll();
        }

        [Test]
        public void GivenParty_WhenThePlayerSelectsACharacter_ThenThatCharacterShowsTheSameBh1PaperdollWithNamedEquipmentFrames()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.PartyOnAdventure();

            // When
            fixture.View.SelectPartyMember(fixture.PartyMember);
            fixture.View.Refresh();

            // Then
            fixture.AssertBh1Paperdoll();
        }

        [Test]
        public void GivenAnEquippedAbilityOrb_WhenThePaperdollRefreshes_ThenThatAbilityOrbShowsUpToFourSupportActionSlots()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.PrepareWithClearedLoadout();
            IItemTemplate fireball = CatalogFind.Item(fixture.Catalog, "orb_fireball");
            fixture.Session.Town.Stash.Add(fireball);
            Assert.IsTrue(fixture.Session.TryTakeFromStash(fireball).IsCompatible);
            Assert.IsTrue(fixture.Session.Party.TryEquipAbilityOrbAt(fixture.PartyMember, fireball, 0).IsCompatible);

            // When
            fixture.View.Refresh();

            // Then
            VisualElement equippedRow = fixture.AbilityOrbRow(0);
            VisualElement supportLinks = equippedRow.Q(className: "build-support-links");
            Assert.IsNotNull(supportLinks);
            Assert.AreEqual(4, supportLinks.childCount);
            Assert.Greater(fixture.PaperdollOrder(supportLinks), fixture.PaperdollOrder(equippedRow.Q(className: "build-ability-link")));
        }

        [Test]
        public void GivenAnEmptyAbilityOrbActionSlot_WhenThePaperdollRefreshes_ThenThatEmptyActionSlotShowsNoSupportSockets()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.PrepareWithClearedLoadout();

            // When
            fixture.View.Refresh();

            // Then
            VisualElement emptyRow = fixture.AbilityOrbRow(0);
            Assert.IsNull(emptyRow.Q(className: "build-support-links"));
            Assert.AreEqual(0, emptyRow.Query(className: "build-support-link").ToList().Count);
        }

        [Test]
        public void GivenASelectedCharacter_WhenThePaperdollRefreshes_ThenPassiveOrbsSitInTheirOwnRow()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.Prepare();

            // When
            fixture.View.Refresh();

            // Then
            Assert.IsNotNull(fixture.PassiveSlots);
            Assert.AreEqual(4, fixture.PassiveSlots.childCount);
            Assert.AreNotSame(fixture.AbilityOrbSlots, fixture.PassiveSlots.parent);
            Assert.Greater(fixture.PaperdollOrder(fixture.PassiveSlots), fixture.PaperdollOrder(fixture.AbilityOrbSlots));
        }

        [Test]
        public void GivenASelectedCharacter_WhenThePaperdollRefreshes_ThenTheAbilitiesRowShowsIconSizedActionSlotsAcrossThePaperdollWidth()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.Prepare();

            // When
            fixture.View.Refresh();

            // Then
            Assert.IsNotNull(fixture.AbilitySlots);
            Assert.GreaterOrEqual(fixture.AbilitySlots.childCount, 5);
            Assert.IsTrue(fixture.AbilitySlots.ClassListContains("build-ability-slots"));
            Assert.IsTrue(fixture.IsDescendantOfPaperdoll(fixture.AbilitySlots));
            Assert.Greater(fixture.PaperdollOrder(fixture.AbilitySlots), fixture.PaperdollOrder(fixture.ResourceBars));
            string uss = fixture.ReadHudUss();
            StringAssert.Contains(".build-ability-slots {\n    width: 100%;\n}", uss);
            int occupied = 0;
            int emptyFill = 0;
            for (int i = 0; i < fixture.AbilitySlots.childCount; i++)
            {
                HudIconTile tile = fixture.AbilitySlots[i] as HudIconTile;
                Assert.IsNotNull(tile);
                Assert.IsTrue(tile.ClassListContains("icon-slot"));
                Assert.IsFalse(tile.ClassListContains("labeled"));
                Assert.IsNull(tile.Q(className: "icon-slot-caption"));
                if (string.IsNullOrEmpty(tile.Caption))
                {
                    emptyFill++;
                    Assert.IsTrue(tile.ClassListContains("empty"));
                }
                else
                {
                    occupied++;
                }
            }

            Assert.Greater(occupied, 0);
            if (occupied < 5)
            {
                Assert.Greater(emptyFill, 0);
            }
        }

        [Test]
        public void GivenPrepare_WhenTheBagsAreShown_ThenStashAndInventorySitSideBySide()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.Prepare();

            // When
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // Then
            Assert.AreNotEqual(DisplayStyle.None, fixture.StashColumn.style.display.value);
            Assert.AreSame(fixture.StashColumn.parent, fixture.InventoryColumn.parent);
            Assert.IsTrue(fixture.StashColumn.parent.ClassListContains("party-build-bags"));
            Assert.AreNotEqual(fixture.StashColumn.parent, fixture.Paperdoll);
            StringAssert.Contains(".party-build-bags {\n    flex-grow: 1;\n    flex-shrink: 1;\n    flex-basis: 0;\n    flex-direction: row;", fixture.ReadHudUss());
        }

        [Test]
        public void GivenParty_WhenTheBagsAreShown_ThenInventoryIsShownAndTheStashIsNotShown()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.PartyOnAdventure();

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(DisplayStyle.None, fixture.StashColumn.style.display.value);
            Assert.AreNotEqual(DisplayStyle.None, fixture.InventoryColumn.style.display.value);
        }

        [Test]
        public void GivenPrepare_WhenABagIsShown_ThenThatBagHasSearchKindChipsAndOneSortControl()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.Prepare();

            // When
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // Then
            fixture.AssertBagBrowseControls("build-stash-search", "build-stash-kind-chips", "build-stash-sort");
            fixture.AssertBagBrowseControls("build-inventory-search", "build-inventory-kind-chips", "build-inventory-sort");
            Assert.IsNull(fixture.PartyBuild.Q("build-stash-sort-key"));
            Assert.IsNull(fixture.PartyBuild.Q("build-stash-sort-direction"));
            Assert.IsNull(fixture.PartyBuild.Q("build-inventory-sort-key"));
            Assert.IsNull(fixture.PartyBuild.Q("build-inventory-sort-direction"));
        }

        [Test]
        public void GivenParty_WhenInventoryIsShown_ThenInventoryHasSearchKindChipsAndOneSortControl()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.PartyOnAdventure();

            // When
            fixture.View.Refresh();

            // Then
            fixture.AssertBagBrowseControls("build-inventory-search", "build-inventory-kind-chips", "build-inventory-sort");
            Assert.IsNull(fixture.PartyBuild.Q("build-inventory-sort-key"));
            Assert.IsNull(fixture.PartyBuild.Q("build-inventory-sort-direction"));
        }

        [Test]
        public void GivenAnInventoryThatNeedsMorePlacementSpace_WhenTheInventoryRefreshes_ThenEmptyInventoryActionSlotsGrow()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.PrepareWithClearedLoadout();
            fixture.Session.Party.Inventory.Clear();
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            for (int i = 0; i < 41; i++)
            {
                Assert.IsTrue(fixture.Session.Party.Inventory.TryPlaceAt(i, sword.Create()));
            }

            // When
            fixture.View.Refresh();

            // Then
            Assert.GreaterOrEqual(fixture.Session.Party.Inventory.SlotCount, 41);
            Assert.GreaterOrEqual(fixture.VisibleSlotCount("build-inventory"), fixture.Session.Party.Inventory.SlotCount);
        }

        [Test]
        public void GivenAStashThatNeedsMorePlacementSpace_WhenTheStashRefreshes_ThenEmptyStashActionSlotsGrow()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.PrepareWithClearedLoadout();
            fixture.Session.Town.Stash.Clear();
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            for (int i = 0; i < 41; i++)
            {
                Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(i, sword.Create()));
            }

            // When
            fixture.View.Refresh();

            // Then
            Assert.GreaterOrEqual(fixture.Session.Town.Stash.SlotCount, 41);
            Assert.GreaterOrEqual(fixture.VisibleSlotCount("build-stash"), fixture.Session.Town.Stash.SlotCount);
        }

        [Test]
        public void GivenALegalLoadoutChangeOnPrepare_WhenThePlayerEquipsAStashItem_ThenThatItemMovesIntoTheSelectedCharacterLoadout()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.PrepareWithClearedLoadout();
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(0, sword.Create()));
            fixture.View.Refresh();
            var payload = new HudIconPayload(
                HudIconKind.Equipment,
                "stash",
                true,
                null,
                sword.Name,
                sword,
                null,
                null,
                null,
                null,
                false,
                0);

            // When
            fixture.View.PerformDefault(payload);
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(sword.Id, fixture.Session.Party.EquippedItem(fixture.PartyMember, EquipmentSlot.Weapon).Id);
        }

        [Test]
        public void GivenACombatEncounter_WhenThePlayerTriesToChangeLoadout_ThenCombatLoadoutLockStillPreventsTheChange()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.CombatParty();
            IItemTemplate equipped = fixture.Session.Party.EquippedItem(fixture.PartyMember, EquipmentSlot.Weapon);
            Assert.IsNotNull(equipped);
            var payload = new HudIconPayload(
                HudIconKind.Equipment,
                EquipmentSlot.Weapon.ToString(),
                false,
                null,
                equipped.Name,
                equipped,
                null,
                null,
                fixture.PartyMember);

            // When
            fixture.View.PerformDefault(payload);
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(equipped.Id, fixture.Session.Party.EquippedItem(fixture.PartyMember, EquipmentSlot.Weapon).Id);
            fixture.AssertBh1Paperdoll();
        }

        [Test]
        public void GivenPrepare_WhenTheScreenIsShown_ThenTheActionBarRemainsOnTheHudBelowPrepare()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.Prepare();

            // When
            VisualElement actionBar = fixture.HudRoot.Q("action-bar");
            VisualElement partyBuild = fixture.HudRoot.Q("party-build");

            // Then
            Assert.IsNotNull(actionBar);
            Assert.IsNotNull(partyBuild);
            Assert.IsNull(partyBuild.Q("action-bar"));
            Assert.AreNotSame(actionBar.parent, partyBuild);
            Assert.IsNull(fixture.Paperdoll.Q("action-bar"));
            StringAssert.Contains(".party-build {\n    bottom: 0;", fixture.ReadHudUss());
        }

        [Test]
        public void GivenParty_WhenTheOverlayIsShown_ThenTheActionBarRemainsOnTheHudBelowParty()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.PartyOnAdventure();

            // When
            VisualElement actionBar = fixture.HudRoot.Q("action-bar");
            VisualElement partyBuild = fixture.HudRoot.Q("party-build");

            // Then
            Assert.IsNotNull(actionBar);
            Assert.IsNotNull(partyBuild);
            Assert.IsNull(partyBuild.Q("action-bar"));
            Assert.IsNull(fixture.Paperdoll.Q("action-bar"));
            StringAssert.Contains(".party-build {\n    bottom: 0;", fixture.ReadHudUss());
        }

        [Test]
        public void GivenASelectedCharacter_WhenThePaperdollRefreshes_ThenTheCharacterNameSitsAtTheTop()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.Prepare();

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(fixture.PartyMember.DisplayName, fixture.CharacterName.text);
            Assert.Less(fixture.PaperdollOrder(fixture.CharacterName), fixture.PaperdollOrder(fixture.Portrait));
            Assert.Less(fixture.PaperdollOrder(fixture.CharacterName), fixture.PaperdollOrder(fixture.EquipmentSlots));
        }

        [Test]
        public void GivenASelectedCharacter_WhenThePaperdollRefreshes_ThenACharacterModelPlaceholderIsShown()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.Prepare();

            // When
            fixture.View.Refresh();

            // Then
            Assert.IsNotNull(fixture.Portrait);
            Assert.IsTrue(fixture.Portrait.ClassListContains("build-character-placeholder"));
            Assert.Greater(fixture.PaperdollOrder(fixture.Portrait), fixture.PaperdollOrder(fixture.CharacterName));
            Assert.Less(fixture.PaperdollOrder(fixture.Portrait), fixture.PaperdollOrder(fixture.EquipmentSlots));
            StringAssert.Contains(".build-portrait.build-character-placeholder {\n    align-self: center;\n    width: 128px;\n    height: 160px;", fixture.ReadHudUss());
        }

        [Test]
        public void GivenASelectedCharacter_WhenThePaperdollRefreshes_ThenHealthAndManaSitAtTheBottomOfThePaperdoll()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.Prepare();

            // When
            fixture.View.Refresh();

            // Then
            Assert.Greater(fixture.PaperdollOrder(fixture.ResourceBars), fixture.PaperdollOrder(fixture.StatRow));
            Assert.Greater(fixture.PaperdollOrder(fixture.ResourceBars), fixture.PaperdollOrder(fixture.PassiveSlots));
            Assert.Less(fixture.PaperdollOrder(fixture.ResourceBars), fixture.PaperdollOrder(fixture.AbilitySlots));
            Assert.GreaterOrEqual(fixture.ResourceBarIndex("Health"), 0);
            Assert.GreaterOrEqual(fixture.ResourceBarIndex("Mana"), 0);
            StringAssert.Contains(".build-paperdoll {\n    flex-direction: column;\n    align-items: stretch;\n    margin-bottom: 8px;\n    flex-grow: 1;\n    flex-shrink: 1;\n    min-width: 280px;\n    min-height: 0;\n    overflow: scroll;", fixture.ReadHudUss());
        }

        [Test]
        public void GivenASelectedCharacter_WhenThePaperdollRefreshes_ThenStatsAreShownOnThatSheet()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.Prepare();

            // When
            fixture.View.Refresh();

            // Then
            Assert.IsNotNull(fixture.StatRow);
            Assert.Greater(fixture.StatRow.childCount, 0);
            Assert.IsTrue(fixture.HasStatLabel("Power"));
            Assert.IsTrue(fixture.HasStatLabel("Toughness"));
            Assert.IsTrue(fixture.HasStatLabel("Speed"));
        }

        [Test]
        public void GivenASelectedCharacter_WhenThePaperdollRefreshes_ThenCurrentPresetAndRoleStayReadableOnThatSheet()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.Prepare();

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(fixture.PartyMember.PresetName, fixture.PresetLabel.text);
            Assert.Greater(fixture.Roles.childCount, 0);
        }

        [Test]
        public void GivenASelectedCharacter_WhenThePaperdollRefreshes_ThenArmorAndActionPointsStayWithTheBottomHealthAndManaGroup()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.Prepare();

            // When
            fixture.View.Refresh();

            // Then
            int healthIndex = fixture.ResourceBarIndex("Health");
            int manaIndex = fixture.ResourceBarIndex("Mana");
            int armorIndex = fixture.ResourceBarIndex("Armor");
            int actionPointIndex = fixture.ResourceBarIndex("Action Points");
            Assert.AreEqual(healthIndex + 1, manaIndex);
            Assert.AreEqual(manaIndex + 1, armorIndex);
            Assert.AreEqual(armorIndex + 1, actionPointIndex);
            Assert.Greater(fixture.PaperdollOrder(fixture.ResourceBars), fixture.PaperdollOrder(fixture.StatRow));
        }

        [Test]
        public void GivenNamedWeaponArmorAndAccessoryFrames_WhenAFrameIsEmpty_ThenTheFrameNameStaysVisibleAndTheActionSlotSitsInsideTheFrame()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.PrepareWithClearedLoadout();

            // When
            fixture.View.Refresh();

            // Then
            fixture.AssertEmptyNamedFrame("Weapon");
            fixture.AssertEmptyNamedFrame("Armor");
            fixture.AssertEmptyNamedFrame("Accessory");
        }

        [Test]
        public void GivenAnOccupiedWeaponFrame_WhenThePlayerInspectsThatActionSlot_ThenTheTooltipShowsTheItemDetail()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.Prepare();
            IItemTemplate weapon = fixture.Session.Party.EquippedItem(fixture.PartyMember, EquipmentSlot.Weapon);
            if (weapon == null)
            {
                weapon = CatalogFind.Item(fixture.Catalog, "iron_sword");
                Assert.IsTrue(fixture.Session.TryTakeFromStash(weapon).IsCompatible);
                Assert.IsTrue(fixture.Session.Party.TryEquip(fixture.PartyMember, weapon).IsCompatible);
                fixture.View.Refresh();
            }

            Assert.IsNotNull(weapon);
            var payload = new HudIconPayload(
                HudIconKind.Equipment,
                EquipmentSlot.Weapon.ToString(),
                false,
                null,
                weapon.Name,
                weapon,
                null,
                null,
                fixture.PartyMember);

            // When
            string tooltip = fixture.View.TooltipFor(payload);

            // Then
            StringAssert.Contains(weapon.Name, tooltip);
        }

        [Test]
        public void GivenAnEquippedAbilityOrbWithALinkedSupportOrb_WhenThePlayerInspectsThatSupportActionSlot_ThenTheTooltipShowsTheSupportOrbDetail()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.PrepareWithClearedLoadout();
            IItemTemplate fireball = CatalogFind.Item(fixture.Catalog, "orb_fireball");
            IItemTemplate increasedArea = CatalogFind.Item(fixture.Catalog, "support_increased_area");
            fixture.Session.Town.Stash.Add(fireball);
            fixture.Session.Town.Stash.Add(increasedArea);
            Assert.IsTrue(fixture.Session.TryTakeFromStash(fireball).IsCompatible);
            Assert.IsTrue(fixture.Session.TryTakeFromStash(increasedArea).IsCompatible);
            Assert.IsTrue(fixture.Session.Party.TryEquipAbilityOrbAt(fixture.PartyMember, fireball, 0).IsCompatible);
            Assert.IsTrue(fixture.Session.Party.TryLinkSupport(fixture.PartyMember, fireball, increasedArea).IsCompatible);
            fixture.View.Refresh();
            var payload = new HudIconPayload(
                HudIconKind.SupportOrb,
                "assigned",
                false,
                null,
                increasedArea.Name,
                increasedArea,
                null,
                fireball,
                fixture.PartyMember);

            // When
            string tooltip = fixture.View.TooltipFor(payload);

            // Then
            StringAssert.Contains(increasedArea.Name, tooltip);
        }

        [Test]
        public void GivenAnAbilityInTheAbilitiesRow_WhenThePlayerInspectsThatActionSlot_ThenTheTooltipShowsTheAbilityDetail()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.Prepare();
            fixture.View.Refresh();
            HudIconTile attackTile = fixture.FirstLibraryTileNamed("Attack");
            Assert.IsNotNull(attackTile);
            var payload = new HudIconPayload(
                HudIconKind.Ability,
                "ability-library",
                false,
                null,
                "Attack",
                null,
                fixture.Catalog.AttackAbility,
                null,
                fixture.PartyMember);

            // When
            string tooltip = fixture.View.TooltipFor(payload);

            // Then
            StringAssert.Contains("Attack", tooltip);
        }

        [Test]
        public void GivenAbilityOrbsInTheFirstAndFourthActionSlots_WhenTheAbilitiesRowIsShown_ThenLibraryOrderSkipsEmptyAbilityOrbActionSlots()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.PrepareWithClearedLoadout();
            IItemTemplate fireball = CatalogFind.Item(fixture.Catalog, "orb_fireball");
            IItemTemplate frostNova = CatalogFind.Item(fixture.Catalog, "orb_frost_nova");
            fixture.Session.Town.Stash.Add(fireball);
            fixture.Session.Town.Stash.Add(frostNova);
            Assert.IsTrue(fixture.Session.TryTakeFromStash(fireball).IsCompatible);
            Assert.IsTrue(fixture.Session.TryTakeFromStash(frostNova).IsCompatible);
            Assert.IsTrue(fixture.Session.Party.TryEquipAbilityOrbAt(fixture.PartyMember, fireball, 0).IsCompatible);
            Assert.IsTrue(fixture.Session.Party.TryEquipAbilityOrbAt(fixture.PartyMember, frostNova, 3).IsCompatible);

            // When
            fixture.View.Refresh();
            List<string> libraryNames = fixture.LibraryAbilityNames();

            // Then
            Assert.AreEqual("Attack", libraryNames[0]);
            Assert.AreEqual("Defend", libraryNames[1]);
            Assert.AreEqual(fireball.GrantedAbility.Name, libraryNames[2]);
            Assert.AreEqual(frostNova.GrantedAbility.Name, libraryNames[3]);
            Assert.AreEqual(4, libraryNames.Count);
        }

        [Test]
        public void GivenASelectedCharacter_WhenThePaperdollRefreshes_ThenStashAndInventoryActionSlotsAreIconSized()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.Prepare();

            // When
            fixture.View.Refresh();

            // Then
            fixture.AssertIconSizedBagSlots("build-stash");
            fixture.AssertIconSizedBagSlots("build-inventory");
        }

        [Test]
        public void GivenPrepare_WhenABagOpens_ThenThatBagSortControlShowsKindAndAscendingUntilThePlayerChoosesASort()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.PrepareWithClearedLoadout();
            IItemTemplate vitality = CatalogFind.Item(fixture.Catalog, "passive_vitality");
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(0, vitality.Create()));
            Assert.IsTrue(fixture.Session.Town.Stash.TryPlaceAt(2, sword.Create()));

            // When
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // Then
            Assert.AreEqual("Kind, Ascending", fixture.StashSortControl.value);
            Assert.AreEqual("Kind, Ascending", fixture.InventorySortControl.value);
            Assert.AreEqual(vitality.Id, fixture.Session.Town.Stash.TemplateAt(0).Id);
            Assert.IsNull(fixture.Session.Town.Stash.ItemAt(1));
            Assert.AreEqual(sword.Id, fixture.Session.Town.Stash.TemplateAt(2).Id);
        }

        [Test]
        public void GivenABagWithMixedItemKinds_WhenThePlayerChoosesKindAscendingFromTheOneSortControl_ThenThatBagActionSlotsRearrangeInKindOrder()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.PrepareWithClearedLoadout();
            IItemTemplate vitality = CatalogFind.Item(fixture.Catalog, "passive_vitality");
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            fixture.Session.Town.Stash.Add(vitality);
            fixture.Session.Town.Stash.Add(potion);
            fixture.Session.Town.Stash.Add(sword);
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // When
            fixture.StashSortControl.value = "Kind, Ascending";
            fixture.View.ChooseStashSort(ContainerSortKey.Kind, ContainerSortDirection.Ascending);

            // Then
            Assert.AreEqual(sword.Id, fixture.Session.Town.Stash.TemplateAt(0).Id);
            Assert.AreEqual(potion.Id, fixture.Session.Town.Stash.TemplateAt(1).Id);
            Assert.AreEqual(vitality.Id, fixture.Session.Town.Stash.TemplateAt(2).Id);
        }

        [Test]
        public void GivenABag_WhenThePlayerChoosesNameDescendingFromTheOneSortControl_ThenThatBagActionSlotsRearrangeInNameDescendingOrder()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.PrepareWithClearedLoadout();
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            IItemTemplate sword = CatalogFind.Item(fixture.Catalog, "iron_sword");
            fixture.Session.Party.Inventory.Clear();
            fixture.Session.Party.TryAddItem(potion);
            fixture.Session.Party.TryAddItem(sword);
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);

            // When
            fixture.View.ChooseInventorySort(ContainerSortKey.Name, ContainerSortDirection.Descending);

            // Then
            Assert.AreEqual(sword.Id, fixture.Session.Party.Inventory.TemplateAt(0).Id);
            Assert.AreEqual(potion.Id, fixture.Session.Party.Inventory.TemplateAt(1).Id);
            Assert.AreEqual("Name, Descending", fixture.InventorySortControl.value);
        }

        [Test]
        public void GivenAStashSortChoice_WhenThePlayerSortsInventory_ThenTheStashSortChoiceStaysUnchanged()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.PrepareWithClearedLoadout();
            fixture.View.Show(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.View.ChooseStashSort(ContainerSortKey.Name, ContainerSortDirection.Descending);

            // When
            fixture.View.ChooseInventorySort(ContainerSortKey.Kind, ContainerSortDirection.Ascending);

            // Then
            Assert.AreEqual("Name, Descending", fixture.StashSortControl.value);
            Assert.AreEqual(ContainerSortKey.Name, fixture.View.StashSortKey);
            Assert.AreEqual(ContainerSortDirection.Descending, fixture.View.StashSortDirection);
        }

        [Test]
        public void GivenPartyOnACampsite_WhenTheBagsAreShown_ThenTheStashIsNotShown()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.CampsiteParty();

            // When
            fixture.View.Refresh();

            // Then
            Assert.IsTrue(fixture.Session.IsAtCampsite);
            Assert.AreEqual(DisplayStyle.None, fixture.StashColumn.style.display.value);
            fixture.AssertBh1Paperdoll();
        }

        [Test]
        public void GivenThePostVictoryOutfitBeat_WhenPartyIsShown_ThenThePaperdollAndInventoryAreShownAndTheStashIsNotShown()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.OutfitBeat();

            // When
            fixture.View.Refresh();

            // Then
            Assert.IsTrue(fixture.Session.IsAwaitingOutfit);
            fixture.AssertBh1Paperdoll();
            Assert.AreEqual(DisplayStyle.None, fixture.StashColumn.style.display.value);
            Assert.IsNotNull(fixture.InventoryColumn);
        }

        [Test]
        public void GivenCombat_WhenPartyIsOpen_ThenLoadoutStaysReadableInventoryConsumableUseStillWorksAndLoadoutChangesStayLocked()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.CombatParty();
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            Assert.Greater(fixture.Session.Party.AvailableCount(potion), 0);
            fixture.View.Refresh();
            int potionsBefore = fixture.Session.Party.AvailableCount(potion);
            IItemTemplate equipped = fixture.Session.Party.EquippedItem(fixture.PartyMember, EquipmentSlot.Weapon);

            // When
            fixture.View.PerformDefault(new HudIconPayload(
                HudIconKind.Consumable,
                "inventory",
                true,
                null,
                potion.Name,
                potion));
            fixture.View.PerformDefault(new HudIconPayload(
                HudIconKind.Equipment,
                EquipmentSlot.Weapon.ToString(),
                false,
                null,
                equipped.Name,
                equipped,
                null,
                null,
                fixture.PartyMember));
            fixture.View.Refresh();

            // Then
            fixture.AssertBh1Paperdoll();
            Assert.AreEqual(equipped.Id, fixture.Session.Party.EquippedItem(fixture.PartyMember, EquipmentSlot.Weapon).Id);
            Assert.Less(fixture.Session.Party.AvailableCount(potion), potionsBefore);
        }

        [Test]
        public void GivenPrepareOrParty_WhenThoseScreensAreShown_ThenTheActionBarIsNotRepeatedOnThePaperdollOrBags()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.Prepare();

            // When
            fixture.View.Refresh();

            // Then
            Assert.IsNull(fixture.PartyBuild.Q("action-bar"));
            Assert.IsNull(fixture.Paperdoll.Q("abilities"));
            Assert.IsNotNull(fixture.HudRoot.Q("action-bar"));
        }

        [Test]
        public void GivenPrepare_WhenTheScreenIsShown_ThenAPrepareSeatCanStillSelectACharacter()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.Prepare();
            ICharacterTemplate other = fixture.Session.Party.PartyMembers[1];

            // When
            Assert.IsNotNull(fixture.PartyBuild.Q<Button>("prepare-seat-1"));
            Assert.AreEqual(other.DisplayName, fixture.PartyBuild.Q("prepare-seat-1").Q<Label>("prepare-seat-name").text);
            fixture.View.SelectPartyMember(other);
            fixture.View.Refresh();

            // Then
            Assert.IsNotNull(fixture.PartyBuild.Q("prepare-seats"));
            Assert.AreEqual(4, fixture.PartyBuild.Q("prepare-seats").childCount);
            Assert.AreEqual(other.Id, fixture.View.SelectedPartyMember.Id);
            Assert.AreEqual(other.DisplayName, fixture.CharacterName.text);
        }

        [Test]
        public void GivenPrepare_WhenTheScreenIsShown_ThenEmbarkReturnToTownAndReturnToTitleChromeStay()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.Prepare();

            // When
            Button embark = fixture.HudRoot.Q<Button>("prepare-start-combat");
            Button town = fixture.HudRoot.Q<Button>("prepare-return-town");
            Button title = fixture.HudRoot.Q<Button>("prepare-title");

            // Then
            Assert.IsNotNull(embark);
            Assert.AreEqual("Embark", embark.text);
            Assert.IsNotNull(town);
            Assert.AreEqual("Return to Town", town.text);
            Assert.IsTrue(
                town.style.display.value == DisplayStyle.None
                || town.resolvedStyle.display == DisplayStyle.None
                || town.style.display.keyword == StyleKeyword.Null);
            Assert.IsNotNull(title);
            Assert.AreEqual("Return to Title", title.text);
            Assert.IsNotNull(fixture.HudRoot.Q("prepare-seats"));
            Assert.IsNotNull(fixture.HudRoot.Q("town-party"));
            Assert.IsNotNull(fixture.HudRoot.Q("town-embark"));
        }

        [Test]
        public void GivenALegalSupportLinkOnAnEquippedAbilityOrb_WhenThePlayerDropsAMatchingSupportOrbOntoAnEmptySupportActionSlot_ThenThatSupportOrbStaysInThatActionSlot()
        {
            // Given
            Bh1Fixture fixture = Bh1Fixture.PrepareWithClearedLoadout();
            IItemTemplate fireball = CatalogFind.Item(fixture.Catalog, "orb_fireball");
            IItemTemplate increasedArea = CatalogFind.Item(fixture.Catalog, "support_increased_area");
            fixture.Session.Town.Stash.Add(fireball);
            fixture.Session.Town.Stash.Add(increasedArea);
            Assert.IsTrue(fixture.Session.TryTakeFromStash(fireball).IsCompatible);
            Assert.IsTrue(fixture.Session.TryTakeFromStash(increasedArea).IsCompatible);
            Assert.IsTrue(fixture.Session.Party.TryEquipAbilityOrbAt(fixture.PartyMember, fireball, 0).IsCompatible);
            fixture.View.Refresh();
            int supportSlot = fixture.Session.Party.Inventory.FirstMatchingSlot(increasedArea);
            var payload = new HudIconPayload(
                HudIconKind.SupportOrb,
                "inventory",
                true,
                null,
                increasedArea.Name,
                increasedArea,
                null,
                null,
                null,
                null,
                false,
                supportSlot);
            var target = new HudDropTarget(
                "support-orb",
                true,
                fixture.PartyMember,
                fireball,
                EquipmentSlot.Weapon,
                false,
                ActionButtonKinds.SupportOrbOnly,
                0);

            // When
            fixture.View.ApplyDrop(payload, target);
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(
                increasedArea.Id,
                fixture.Session.Party.CharacterOrbs(fixture.PartyMember).FindAbility(fireball).SupportOrbAt(0).Id);
        }

        private sealed class Bh1Fixture
        {
            private Bh1Fixture(
                GameCatalog catalog,
                GameSession session,
                PartyLoadoutView view,
                VisualElement hudRoot,
                VisualElement partyBuild,
                ICharacterTemplate partyMember)
            {
                this.Catalog = catalog;
                this.Session = session;
                this.View = view;
                this.HudRoot = hudRoot;
                this.PartyBuild = partyBuild;
                this.PartyMember = partyMember;
            }

            public GameCatalog Catalog { get; }

            public GameSession Session { get; }

            public PartyLoadoutView View { get; }

            public VisualElement HudRoot { get; }

            public VisualElement PartyBuild { get; }

            public ICharacterTemplate PartyMember { get; }

            public VisualElement Paperdoll
            {
                get
                {
                    VisualElement paperdoll = this.PartyBuild.Q("build-paperdoll");
                    Assert.IsNotNull(paperdoll);
                    return paperdoll;
                }
            }

            public Label CharacterName => this.PartyBuild.Q<Label>("build-partyMember-name");

            public Label PresetLabel => this.PartyBuild.Q<Label>("build-partyMember-class");

            public VisualElement Roles => this.PartyBuild.Q("build-partyMember-roles");

            public VisualElement Portrait => this.PartyBuild.Q("build-portrait");

            public VisualElement EquipmentSlots => this.PartyBuild.Q("build-equipment-slots");

            public VisualElement AbilityOrbSlots => this.PartyBuild.Q("build-ability-orb-slots");

            public VisualElement PassiveSlots => this.PartyBuild.Q("build-passive-slots");

            public VisualElement AbilitySlots => this.PartyBuild.Q("build-ability-slots");

            public VisualElement ResourceBars => this.PartyBuild.Q("build-resource-bars");

            public VisualElement StatRow => this.PartyBuild.Q("build-stat-row");

            public VisualElement StashColumn => this.PartyBuild.Q("build-stash-column");

            public VisualElement InventoryColumn => this.PartyBuild.Q("build-inventory-column");

            public BrowseSortDropdownField StashSortControl => this.PartyBuild.Q<BrowseSortDropdownField>("build-stash-sort");

            public BrowseSortDropdownField InventorySortControl => this.PartyBuild.Q<BrowseSortDropdownField>("build-inventory-sort");

            public static Bh1Fixture Prepare()
            {
                return Create(session => { }, true, false);
            }

            public static Bh1Fixture PrepareWithClearedLoadout()
            {
                return Create(
                    session =>
                    {
                        GameSessionPartyFixture.ClearLoadoutsToStash(session);
                        session.Town.Stash.Clear();
                        session.Party.Inventory.Clear();
                    },
                    true,
                    false);
            }

            public static Bh1Fixture PartyOnAdventure()
            {
                return Create(
                    session =>
                    {
                        session.Embark();
                    },
                    false,
                    false);
            }

            public static Bh1Fixture OutfitBeat()
            {
                return Create(
                    session =>
                    {
                        session.Embark();
                        session.ChooseDoor(FirstDoor(session, AdventureStopKind.Skirmish));
                        session.CompleteCombatEncounter(true);
                        Assert.IsTrue(session.IsAwaitingOutfit);
                    },
                    true,
                    false);
            }

            public static Bh1Fixture CampsiteParty()
            {
                GameCatalog catalog = new GameCatalog();
                GameSession session = CreateSessionOfferingCampsite(catalog);
                session.Embark();
                session.ChooseDoor(FirstDoor(session, AdventureStopKind.Campsite));
                Assert.IsNotNull(session.Adventure.CurrentCampsite);
                return Bind(catalog, session, true, false);
            }

            public static Bh1Fixture CombatParty()
            {
                return Create(
                    session =>
                    {
                        GameSessionPartyFixture.ClearLoadoutsToStash(session);
                        ICharacterTemplate rowan = GameSessionPartyFixture.MemberAt(session.Party, 0);
                        IItemTemplate hammer = CatalogFind.Item(session.Catalog, "war_hammer");
                        IItemTemplate potion = CatalogFind.Item(session.Catalog, "health_potion");
                        Assert.IsTrue(session.TryTakeFromStash(hammer).IsCompatible);
                        Assert.IsTrue(session.TryTakeFromStash(potion).IsCompatible);
                        Assert.IsTrue(session.Party.TryEquip(rowan, hammer).IsCompatible);
                        session.Embark();
                        session.ChooseDoor(FirstDoor(session, AdventureStopKind.Skirmish));
                        Assert.IsTrue(session.IsCombatEncounterInProgress);
                    },
                    true,
                    true);
            }

            public void AssertBh1Paperdoll()
            {
                Assert.IsNotNull(this.Paperdoll);
                Assert.IsNotNull(this.CharacterName);
                Assert.IsNotNull(this.Portrait);
                this.AssertNamedFrame("Weapon");
                this.AssertNamedFrame("Armor");
                this.AssertNamedFrame("Accessory");
                Assert.IsNotNull(this.AbilityOrbSlots);
                Assert.IsNotNull(this.PassiveSlots);
                Assert.IsNotNull(this.AbilitySlots);
                Assert.Less(this.PaperdollOrder(this.CharacterName), this.PaperdollOrder(this.Portrait));
                Assert.Less(this.PaperdollOrder(this.Portrait), this.PaperdollOrder(this.EquipmentSlots));
                Assert.Less(this.PaperdollOrder(this.EquipmentSlots), this.PaperdollOrder(this.AbilityOrbSlots));
                Assert.Less(this.PaperdollOrder(this.AbilityOrbSlots), this.PaperdollOrder(this.PassiveSlots));
                Assert.Less(this.PaperdollOrder(this.PassiveSlots), this.PaperdollOrder(this.StatRow));
                Assert.Less(this.PaperdollOrder(this.StatRow), this.PaperdollOrder(this.ResourceBars));
                Assert.Less(this.PaperdollOrder(this.ResourceBars), this.PaperdollOrder(this.AbilitySlots));
            }

            public void AssertNamedFrame(string frameName)
            {
                VisualElement frame = this.FindEquipmentFrame(frameName);
                Assert.IsNotNull(frame, "Missing named " + frameName + " frame.");
                Label name = frame.Q<Label>(className: "build-equipment-frame-name");
                Assert.IsNotNull(name);
                Assert.AreEqual(frameName, name.text);
                Assert.IsNotNull(frame.Q(className: "icon-slot"));
            }

            public void AssertEmptyNamedFrame(string frameName)
            {
                this.AssertNamedFrame(frameName);
                VisualElement frame = this.FindEquipmentFrame(frameName);
                VisualElement slot = frame.Q(className: "icon-slot");
                Assert.IsTrue(slot.ClassListContains("empty"));
            }

            public void AssertBagBrowseControls(string searchName, string chipsName, string sortName)
            {
                Assert.IsNotNull(this.PartyBuild.Q<TextField>(searchName));
                Assert.IsNotNull(this.PartyBuild.Q(chipsName));
                BrowseSortDropdownField sort = this.PartyBuild.Q<BrowseSortDropdownField>(sortName);
                Assert.IsNotNull(sort);
                CollectionAssert.Contains(sort.choices, "Kind, Ascending");
                CollectionAssert.Contains(sort.choices, "Kind, Descending");
                CollectionAssert.Contains(sort.choices, "Name, Ascending");
                CollectionAssert.Contains(sort.choices, "Name, Descending");
            }

            public void AssertIconSizedBagSlots(string listName)
            {
                VisualElement grid = this.BagGrid(listName);
                Assert.IsNotNull(grid);
                Assert.Greater(grid.childCount, 0);
                HudIconTile tile = grid[0] as HudIconTile;
                Assert.IsNotNull(tile);
                Assert.IsTrue(tile.ClassListContains("icon-slot"));
                Assert.IsFalse(tile.ClassListContains("labeled"));
            }

            public string ReadHudUss()
            {
                return System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath, "Runtime/Presentation/Shell/CombatHud.uss"));
            }

            public VisualElement AbilityOrbRow(int index)
            {
                Assert.Greater(this.AbilityOrbSlots.childCount, index);
                return this.AbilityOrbSlots[index];
            }

            public int PaperdollOrder(VisualElement element)
            {
                Assert.IsNotNull(element);
                int order = 0;
                int found = FindOrder(this.Paperdoll, element, ref order);
                Assert.GreaterOrEqual(found, 0, "Element is not on the paperdoll.");
                return found;
            }

            public bool IsDescendantOfPaperdoll(VisualElement element)
            {
                VisualElement current = element;
                while (current != null)
                {
                    if (current == this.Paperdoll)
                    {
                        return true;
                    }

                    current = current.parent;
                }

                return false;
            }

            public int ResourceBarIndex(string label)
            {
                for (int i = 0; i < this.ResourceBars.childCount; i++)
                {
                    Label caption = this.ResourceBars[i].Q<Label>(className: "build-resource-label");
                    if (caption != null && caption.text == label)
                    {
                        return i;
                    }
                }

                return -1;
            }

            public bool HasStatLabel(string label)
            {
                List<Label> labels = this.StatRow.Query<Label>(className: "build-stat-label").ToList();
                for (int i = 0; i < labels.Count; i++)
                {
                    if (labels[i].text == label)
                    {
                        return true;
                    }
                }

                return false;
            }

            public int VisibleSlotCount(string listName)
            {
                VisualElement grid = this.BagGrid(listName);
                return grid != null ? grid.childCount : 0;
            }

            public HudIconTile FirstLibraryTileNamed(string abilityName)
            {
                for (int i = 0; i < this.AbilitySlots.childCount; i++)
                {
                    HudIconTile tile = this.AbilitySlots[i] as HudIconTile;
                    if (tile != null && tile.Caption == abilityName)
                    {
                        return tile;
                    }
                }

                return null;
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

            private VisualElement FindEquipmentFrame(string frameName)
            {
                for (int i = 0; i < this.EquipmentSlots.childCount; i++)
                {
                    VisualElement frame = this.EquipmentSlots[i];
                    Label name = frame.Q<Label>(className: "build-equipment-frame-name");
                    if (name != null && name.text == frameName)
                    {
                        return frame;
                    }
                }

                return null;
            }

            private VisualElement BagGrid(string listName)
            {
                ScrollView list = this.PartyBuild.Q<ScrollView>(listName);
                return list != null ? list.Q(className: "build-inventory-grid") : null;
            }

            private static Bh1Fixture Create(System.Action<GameSession> setup, bool passSession, bool combatLock)
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                setup(session);
                return Bind(catalog, session, passSession, combatLock);
            }

            private static Bh1Fixture Bind(GameCatalog catalog, GameSession session, bool passSession, bool combatLock)
            {
                VisualTreeAsset tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                    "Assets/Runtime/Presentation/Shell/CombatHud.uxml");
                Assert.IsNotNull(tree);
                TemplateContainer clone = tree.CloneTree();
                VisualElement partyBuild = clone.Q("party-build");
                Assert.IsNotNull(partyBuild);
                var view = new PartyLoadoutView(partyBuild, null, null, null);
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                if (combatLock)
                {
                    view.SetCombatEncounterActive(true);
                }

                if (passSession)
                {
                    view.Show(catalog, session.Party, session);
                }
                else
                {
                    view.Show(catalog, session.Party);
                }

                view.SelectPartyMember(partyMember);
                return new Bh1Fixture(catalog, session, view, clone, partyBuild, partyMember);
            }

            private static int FindOrder(VisualElement current, VisualElement target, ref int order)
            {
                if (current == target)
                {
                    return order;
                }

                order++;
                for (int i = 0; i < current.childCount; i++)
                {
                    int found = FindOrder(current[i], target, ref order);
                    if (found >= 0)
                    {
                        return found;
                    }
                }

                return -1;
            }

            private static int FirstDoor(GameSession session, AdventureStopKind kind)
            {
                for (int i = 0; i < session.Adventure.Doors.Count; i++)
                {
                    if (session.Adventure.Doors[i].Kind == kind)
                    {
                        return i;
                    }
                }

                Assert.Fail("The Outset did not offer a " + kind + ".");
                return 0;
            }

            private static GameSession CreateSessionOfferingCampsite(GameCatalog catalog)
            {
                for (int seed = 1; seed <= 80; seed++)
                {
                    var random = new System.Random(seed);
                    var session = new GameSession(
                        catalog,
                        new CombatRandom((minInclusive, maxExclusive) => random.Next(minInclusive, maxExclusive)));
                    session.Embark();
                    if (FirstCampsiteDoorOrMissing(session) >= 0)
                    {
                        var replay = new System.Random(seed);
                        return new GameSession(
                            catalog,
                            new CombatRandom((minInclusive, maxExclusive) => replay.Next(minInclusive, maxExclusive)));
                    }
                }

                Assert.Fail("No seed offered a Campsite door.");
                return null;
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
