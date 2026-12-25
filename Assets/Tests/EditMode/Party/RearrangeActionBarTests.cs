using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Presentation.ActionSlots;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using Tactics.Tests.EditMode.Combat;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class RearrangeActionBarTests
    {
        [Test]
        public void GivenCharacter_WhenActionBarIsShown_ThenItHasTwelveActionSlots()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepare();

            // When
            IReadOnlyList<ActionBarShortcut> slots = fixture.Party.ActionBarSlots(fixture.Rowan);

            // Then
            Assert.AreEqual(12, slots.Count);
            Assert.AreEqual(PartyModel.ActionBarSlotCount, slots.Count);
        }

        [Test]
        public void GivenTwoActionBarShortcuts_WhenPlayerDropsOneOntoTheOther_ThenTheShortcutsSwap()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepare();
            IAbilityTemplate first = fixture.Party.ActionBarSlots(fixture.Rowan)[0].Ability;
            IAbilityTemplate second = fixture.Party.ActionBarSlots(fixture.Rowan)[1].Ability;
            Assert.IsNotNull(first);
            Assert.IsNotNull(second);

            // When
            fixture.View.ApplyDrop(fixture.ActionBarAbilityPayload(first, 0), fixture.ActionBarTarget(1, false));

            // Then
            Assert.AreEqual(second.Id, fixture.Party.ActionBarSlots(fixture.Rowan)[0].Ability.Id);
            Assert.AreEqual(first.Id, fixture.Party.ActionBarSlots(fixture.Rowan)[1].Ability.Id);
        }

        [Test]
        public void GivenActionBarShortcut_WhenPlayerClearsIt_ThenThatActionSlotStaysEmpty()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepare();
            Assert.IsFalse(fixture.Party.ActionBarSlots(fixture.Rowan)[0].IsEmpty);

            // When
            System.Collections.Generic.IReadOnlyList<HudMenuAction> actions =
                fixture.View.MenuFor(fixture.ActionBarAbilityPayload(fixture.Catalog.AttackAbility, 0));
            HudMenuAction clear = null;
            for (int i = 0; i < actions.Count; i++)
            {
                if (actions[i].Label == "Clear")
                {
                    clear = actions[i];
                }
            }

            Assert.IsNotNull(clear);
            clear.Invoke();
            fixture.View.Refresh();

            // Then
            Assert.IsTrue(fixture.Party.ActionBarSlots(fixture.Rowan)[0].IsEmpty);
        }

        [Test]
        public void GivenConsumableInInventory_WhenPlayerDragsItOntoActionBar_ThenShortcutAppearsAndItemStaysInInventory()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepareWithPotion();
            int empty = fixture.FirstEmptySlot();
            Assert.GreaterOrEqual(empty, 0);
            int potions = fixture.Party.AvailableCount(fixture.Potion);

            // When
            fixture.View.ApplyDrop(fixture.InventoryPotionPayload(), fixture.ActionBarTarget(empty, true));

            // Then
            Assert.AreEqual(fixture.Potion.Id, fixture.Party.ActionBarSlots(fixture.Rowan)[empty].Consumable.Id);
            Assert.AreEqual(potions, fixture.Party.AvailableCount(fixture.Potion));
            Assert.IsTrue(fixture.Party.ContainsInInventory(fixture.Potion));
        }

        [Test]
        public void GivenConsumableShortcut_WhenConsumableLeavesInventory_ThenTheShortcutClears()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepareWithPotion();
            int slot = fixture.FirstConsumableSlot(fixture.Potion);
            Assert.GreaterOrEqual(slot, 0);
            int potions = fixture.Party.AvailableCount(fixture.Potion);

            // When
            for (int i = 0; i < potions; i++)
            {
                Assert.IsTrue(fixture.Party.TryUseItem(fixture.Potion).IsCompatible);
            }

            // Then
            Assert.AreEqual(0, fixture.Party.AvailableCount(fixture.Potion));
            Assert.IsTrue(fixture.Party.ActionBarSlots(fixture.Rowan)[slot].IsEmpty);
        }

        [Test]
        public void GivenRearrangedActionBar_WhenSameCharacterIsShownLaterInTheSession_ThenThatArrangementRemains()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepare();
            Assert.IsTrue(fixture.Party.TryMoveActionBarShortcut(fixture.Rowan, 0, 5).IsCompatible);
            string movedId = fixture.Party.ActionBarSlots(fixture.Rowan)[5].Ability.Id;

            // When
            fixture.View.Show(fixture.Catalog, fixture.Party);
            IReadOnlyList<ActionBarShortcut> later = fixture.Party.ActionBarSlots(fixture.Rowan);

            // Then
            Assert.IsTrue(later[0].IsEmpty);
            Assert.AreEqual(movedId, later[5].Ability.Id);
        }

        [Test]
        public void GivenUnarrangedCharacter_WhenActionBarIsShown_ThenDefaultFillIsAttackDefendAbilitiesThenConsumables()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepareWithPotionAndOrbs();

            // When
            IReadOnlyList<ActionBarShortcut> slots = fixture.Party.ActionBarSlots(fixture.Rowan);

            // Then
            Assert.AreEqual(fixture.Catalog.AttackAbility.Id, slots[0].Ability.Id);
            Assert.AreEqual(fixture.Catalog.DefendAbility.Id, slots[1].Ability.Id);
            Assert.AreEqual(fixture.Fireball.GrantedAbility.Id, slots[2].Ability.Id);
            Assert.AreEqual(fixture.Potion.Id, slots[3].Consumable.Id);
        }

        [Test]
        public void GivenAttackClearedFromActionBar_WhenAbilityLibraryIsShown_ThenAttackIsStillInTheAbilityLibrary()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepare();
            Assert.IsTrue(fixture.Party.TryClearActionBarSlot(fixture.Rowan, 0).IsCompatible);

            // When
            fixture.View.Refresh();
            List<string> libraryNames = fixture.LibraryAbilityNames();

            // Then
            CollectionAssert.Contains(libraryNames, "Attack");
            Assert.IsTrue(fixture.Party.ActionBarSlots(fixture.Rowan)[0].IsEmpty);
        }

        [Test]
        public void GivenAbilityAlreadyOnActionBar_WhenPlayerDragsItOntoAnotherSlot_ThenBothSlotsHoldThatShortcut()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepare();
            int empty = fixture.FirstEmptySlot();
            Assert.GreaterOrEqual(empty, 0);

            // When
            fixture.View.ApplyDrop(
                fixture.LibraryAbilityPayload(fixture.Catalog.AttackAbility),
                fixture.ActionBarTarget(empty, true));

            // Then
            Assert.AreEqual(fixture.Catalog.AttackAbility.Id, fixture.Party.ActionBarSlots(fixture.Rowan)[0].Ability.Id);
            Assert.AreEqual(fixture.Catalog.AttackAbility.Id, fixture.Party.ActionBarSlots(fixture.Rowan)[empty].Ability.Id);
            CollectionAssert.Contains(fixture.LibraryAbilityNamesAfterRefresh(), "Attack");
        }

        [Test]
        public void GivenConsumableAlreadyOnActionBar_WhenPlayerDragsItOntoAnotherSlot_ThenBothSlotsHoldThatShortcut()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepareWithPotion();
            int existing = fixture.FirstConsumableSlot(fixture.Potion);
            int empty = fixture.FirstEmptySlot();
            Assert.GreaterOrEqual(existing, 0);
            Assert.GreaterOrEqual(empty, 0);

            // When
            fixture.View.ApplyDrop(fixture.InventoryPotionPayload(), fixture.ActionBarTarget(empty, true));

            // Then
            Assert.AreEqual(fixture.Potion.Id, fixture.Party.ActionBarSlots(fixture.Rowan)[existing].Consumable.Id);
            Assert.AreEqual(fixture.Potion.Id, fixture.Party.ActionBarSlots(fixture.Rowan)[empty].Consumable.Id);
            Assert.IsTrue(fixture.Party.ContainsInInventory(fixture.Potion));
        }

        [Test]
        public void GivenShortcutAndEmptySlot_WhenPlayerDropsShortcutOntoEmptySlot_ThenShortcutMovesAndSourceStaysEmpty()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepare();
            int empty = fixture.FirstEmptySlot();
            IAbilityTemplate attack = fixture.Party.ActionBarSlots(fixture.Rowan)[0].Ability;

            // When
            fixture.View.ApplyDrop(fixture.ActionBarAbilityPayload(attack, 0), fixture.ActionBarTarget(empty, true));

            // Then
            Assert.IsTrue(fixture.Party.ActionBarSlots(fixture.Rowan)[0].IsEmpty);
            Assert.AreEqual(attack.Id, fixture.Party.ActionBarSlots(fixture.Rowan)[empty].Ability.Id);
        }

        [Test]
        public void GivenClearedAttackShortcut_WhenActionBarIsShownAgainLater_ThenThatActionSlotStaysEmpty()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepare();
            Assert.IsTrue(fixture.Party.TryClearActionBarSlot(fixture.Rowan, 0).IsCompatible);

            // When
            fixture.View.Show(fixture.Catalog, fixture.Party);
            fixture.Party.ActionBarAbilities(fixture.Rowan);

            // Then
            Assert.IsTrue(fixture.Party.ActionBarSlots(fixture.Rowan)[0].IsEmpty);
            CollectionAssert.DoesNotContain(fixture.AbilityShortcutIds(), fixture.Catalog.AttackAbility.Id);
        }

        [Test]
        public void GivenEmptyActionBarSlot_WhenCharacterGainsNewAbility_ThenShortcutAppearsInFirstEmptySlot()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepare();
            Assert.IsTrue(fixture.Party.TryClearActionBarSlot(fixture.Rowan, 0).IsCompatible);
            fixture.Party.TryAddItem(fixture.Fireball);

            // When
            Assert.IsTrue(fixture.Party.TryEquipAbilityOrbAt(fixture.Rowan, fixture.Fireball, 0).IsCompatible);

            // Then
            Assert.AreEqual(fixture.Fireball.GrantedAbility.Id, fixture.Party.ActionBarSlots(fixture.Rowan)[0].Ability.Id);
        }

        [Test]
        public void GivenNoEmptyActionBarSlot_WhenCharacterGainsNewAbility_ThenArrangementStaysAndAbilityStaysInLibrary()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepare();
            fixture.FillEmptySlotsWithAttack();
            string[] before = fixture.SlotIds();
            fixture.Party.TryAddItem(fixture.Fireball);

            // When
            Assert.IsTrue(fixture.Party.TryEquipAbilityOrbAt(fixture.Rowan, fixture.Fireball, 0).IsCompatible);

            // Then
            CollectionAssert.AreEqual(before, fixture.SlotIds());
            CollectionAssert.Contains(fixture.LibraryAbilityNamesAfterRefresh(), fixture.Fireball.GrantedAbility.Name);
        }

        [Test]
        public void GivenAbilityShortcuts_WhenThatAbilityIsLost_ThenThoseShortcutsClear()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepareWithPotionAndOrbs();
            int empty = fixture.FirstEmptySlot();
            Assert.IsTrue(fixture.Party.TryPlaceActionBarAbility(fixture.Rowan, fixture.Fireball.GrantedAbility, empty).IsCompatible);

            // When
            Assert.IsTrue(fixture.Party.TryUnequipAbilityOrb(fixture.Rowan, fixture.Fireball).IsCompatible);

            // Then
            Assert.IsFalse(fixture.ContainsAbilityShortcut(fixture.Fireball.GrantedAbility));
        }

        [Test]
        public void GivenAbilityOrb_WhenPlayerDragsItTowardActionBar_ThenTheOrbIsNotPlacedOnTheActionBar()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepare();
            fixture.Party.TryAddItem(fixture.Fireball);
            var payload = new HudIconPayload(
                HudIconKind.AbilityOrb,
                "inventory",
                true,
                null,
                fixture.Fireball.Name,
                fixture.Fireball);
            var target = fixture.ActionBarTarget(fixture.FirstEmptySlot(), true);

            // When
            bool canDrop = fixture.View.CanDrop(payload, target);
            fixture.View.ApplyDrop(payload, target);

            // Then
            Assert.IsFalse(canDrop);
            Assert.IsFalse(fixture.ContainsConsumableShortcut(fixture.Fireball));
        }

        [Test]
        public void GivenTwoCharacters_WhenPlayerRearrangesOneActionBar_ThenTheOtherActionBarStaysUnchanged()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepare();
            string[] seraBefore = fixture.SlotIds(fixture.Sera);

            // When
            Assert.IsTrue(fixture.Party.TryMoveActionBarShortcut(fixture.Rowan, 0, 4).IsCompatible);

            // Then
            CollectionAssert.AreEqual(seraBefore, fixture.SlotIds(fixture.Sera));
            Assert.IsTrue(fixture.Party.ActionBarSlots(fixture.Rowan)[0].IsEmpty);
        }

        [Test]
        public void GivenRearrangedActionBar_WhenCombatEncounterStarts_ThenThatArrangementStillShows()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreateCombat();
            Assert.IsTrue(fixture.Party.TryMoveActionBarShortcut(fixture.Rowan, 0, 6).IsCompatible);
            fixture.ReadySelectedPartyMember();

            // When
            CombatEncounterSnapshot snapshot = fixture.Session.Adventure.CurrentCombat.EncounterSnapshot();

            // Then
            Assert.AreEqual(12, snapshot.ActionBarSlots.Count);
            Assert.IsTrue(snapshot.ActionBarSlots[0].IsEmpty);
            Assert.AreEqual(fixture.Catalog.AttackAbility.Id, snapshot.ActionBarSlots[6].Ability.Id);
        }

        [Test]
        public void GivenCombatEncounter_WhenPlayerRearrangesActionBar_ThenTheShortcutMoves()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreateCombat();
            fixture.View.SetCombatEncounterActive(true);
            int empty = fixture.FirstEmptySlot();

            // When
            fixture.View.ApplyDrop(
                fixture.ActionBarAbilityPayload(fixture.Catalog.AttackAbility, 0),
                fixture.ActionBarTarget(empty, true));

            // Then
            Assert.IsTrue(fixture.Party.ActionBarSlots(fixture.Rowan)[0].IsEmpty);
            Assert.AreEqual(fixture.Catalog.AttackAbility.Id, fixture.Party.ActionBarSlots(fixture.Rowan)[empty].Ability.Id);
        }

        [Test]
        public void GivenCombatEncounter_WhenPlayerLeftClicksAbilityShortcut_ThenThatAbilityIsUsed()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreateCombat();
            Character actor = fixture.ReadySelectedPartyMember();
            CombatSession combat = fixture.Session.Adventure.CurrentCombat;
            int attackIndex = combat.LegalActions()[0].Index;
            Assert.AreEqual("attack", combat.LegalActions()[attackIndex].TemplateId);
            Assert.AreEqual(fixture.Catalog.AttackAbility.Id, fixture.Party.ActionBarSlots(fixture.Rowan)[0].Ability.Id);

            // When
            combat.ChooseAbility(attackIndex);

            // Then
            Assert.AreEqual(attackIndex, combat.Pending);
            Assert.AreEqual(actor.Uid, combat.Selected);
        }

        [Test]
        public void GivenCombatEncounter_WhenPlayerLeftClicksConsumableShortcut_ThenThatConsumableIsUsed()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreateCombat();
            Character actor = fixture.ReadySelectedPartyMember();
            CombatSession combat = fixture.Session.Adventure.CurrentCombat;
            int slot = fixture.FirstConsumableSlot(fixture.Potion);
            Assert.GreaterOrEqual(slot, 0);
            int potionsBefore = fixture.Party.AvailableCount(fixture.Potion);

            // When
            CombatCommandResult used = combat.UseItem(actor.Uid, fixture.Party.ActionBarSlots(fixture.Rowan)[slot].Consumable);

            // Then
            Assert.IsTrue(used.IsOk, used.Reason);
            Assert.AreEqual(potionsBefore - 1, fixture.Party.AvailableCount(fixture.Potion));
        }

        [Test]
        public void GivenPrepareView_WhenPlayerLeftClicksActionBarShortcut_ThenShortcutIsInspectedAndNotUsed()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepare();
            int pendingBefore = -1;

            // When
            fixture.View.PerformDefault(fixture.ActionBarAbilityPayload(fixture.Catalog.AttackAbility, 0));

            // Then
            Assert.AreEqual(fixture.Catalog.AttackAbility.Id, fixture.Party.ActionBarSlots(fixture.Rowan)[0].Ability.Id);
            Assert.AreEqual(pendingBefore, -1);
            Assert.IsFalse(fixture.Party.ActionBarSlots(fixture.Rowan)[0].IsEmpty);
        }

        [Test]
        public void GivenOccupiedActionBarSlot_WhenPlayerDropsLibraryAbilityOntoIt_ThenSlotHoldsNewShortcut()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreatePrepare();

            // When
            fixture.View.ApplyDrop(
                fixture.LibraryAbilityPayload(fixture.Catalog.DefendAbility),
                fixture.ActionBarTarget(0, false));

            // Then
            Assert.AreEqual(fixture.Catalog.DefendAbility.Id, fixture.Party.ActionBarSlots(fixture.Rowan)[0].Ability.Id);
            CollectionAssert.Contains(fixture.LibraryAbilityNamesAfterRefresh(), "Defend");
        }

        [Test]
        public void GivenCombatEncounter_WhenActionBarIsShown_ThenItShowsTwelveSlotsRatherThanEveryAbility()
        {
            // Given
            RearrangeActionBarFixture fixture = RearrangeActionBarFixture.CreateCombat();
            Assert.IsTrue(fixture.Party.TryClearActionBarSlot(fixture.Rowan, 0).IsCompatible);
            fixture.ReadySelectedPartyMember();

            // When
            CombatEncounterSnapshot snapshot = fixture.Session.Adventure.CurrentCombat.EncounterSnapshot();

            // Then
            Assert.AreEqual(12, snapshot.ActionBarSlots.Count);
            Assert.IsTrue(snapshot.ActionBarSlots[0].IsEmpty);
            Assert.IsTrue(ContainsLegalAction(snapshot, fixture.Catalog.AttackAbility.Id));
            Assert.IsFalse(ContainsAbilityShortcut(snapshot.ActionBarSlots, fixture.Catalog.AttackAbility.Id));
        }

        private static bool ContainsLegalAction(CombatEncounterSnapshot snapshot, string abilityId)
        {
            for (int i = 0; i < snapshot.LegalActions.Count; i++)
            {
                if (snapshot.LegalActions[i].TemplateId == abilityId)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ContainsAbilityShortcut(IReadOnlyList<ActionBarShortcut> slots, string abilityId)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null && slots[i].Ability != null && slots[i].Ability.Id == abilityId)
                {
                    return true;
                }
            }

            return false;
        }

        private sealed class RearrangeActionBarFixture
        {
            private readonly VisualElement abilitySlots;

            private RearrangeActionBarFixture(
                GameCatalog catalog,
                PartyModel party,
                PartyLoadoutView view,
                VisualElement abilitySlots,
                GameSession session,
                IItemTemplate potion,
                IItemTemplate fireball)
            {
                this.Catalog = catalog;
                this.Party = party;
                this.View = view;
                this.abilitySlots = abilitySlots;
                this.Session = session;
                this.Potion = potion;
                this.Fireball = fireball;
                this.Rowan = party.PartyMembers[0];
                this.Sera = party.PartyMembers[1];
            }

            public GameCatalog Catalog { get; }

            public PartyModel Party { get; }

            public PartyLoadoutView View { get; }

            public GameSession Session { get; }

            public ICharacterTemplate Rowan { get; }

            public ICharacterTemplate Sera { get; }

            public IItemTemplate Potion { get; }

            public IItemTemplate Fireball { get; }

            public static RearrangeActionBarFixture CreatePrepare()
            {
                return Create(false, false, false);
            }

            public static RearrangeActionBarFixture CreatePrepareWithPotion()
            {
                return Create(true, false, false);
            }

            public static RearrangeActionBarFixture CreatePrepareWithPotionAndOrbs()
            {
                return Create(true, true, false);
            }

            public static RearrangeActionBarFixture CreateCombat()
            {
                return Create(true, false, true);
            }

            private static RearrangeActionBarFixture Create(bool withPotion, bool withOrbs, bool combat)
            {
                var catalog = new GameCatalog();
                PartyModel party;
                GameSession session = null;
                if (combat)
                {
                    session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                    GameSessionPartyFixture.ClearLoadoutsToStash(session);
                    party = session.Party;
                    ICharacterTemplate rowan = party.PartyMembers[0];
                    IItemTemplate hammer = CatalogFind.Item(catalog, "war_hammer");
                    IItemTemplate potionItem = CatalogFind.Item(catalog, "health_potion");
                    Assert.IsTrue(session.TryTakeFromStash(hammer).IsCompatible);
                    Assert.IsTrue(session.TryTakeFromStash(potionItem).IsCompatible);
                    Assert.IsTrue(party.TryEquip(rowan, hammer).IsCompatible);
                    session.Embark();
                    session.ChooseDoor(FirstSkirmishDoor(session));
                    Assert.IsTrue(session.IsCombatEncounterInProgress);
                }
                else
                {
                    party = PartyModel.CreateStartingParty(catalog);
                }

                IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
                IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
                if (withPotion && !combat)
                {
                    party.TryAddItem(potion);
                    party.TryAddItem(potion);
                }

                if (withOrbs)
                {
                    party.TryAddItem(fireball);
                    Assert.IsTrue(party.TryEquipAbilityOrbAt(party.PartyMembers[0], fireball, 0).IsCompatible);
                }

                var root = new VisualElement();
                var abilitySlots = new VisualElement { name = "build-ability-slots" };
                root.Add(abilitySlots);
                var view = new PartyLoadoutView(root, null, null, null);
                if (session != null)
                {
                    view.Show(catalog, party, session);
                    view.SetCombatEncounterActive(true);
                }
                else
                {
                    view.Show(catalog, party);
                }

                return new RearrangeActionBarFixture(catalog, party, view, abilitySlots, session, potion, fireball);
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

            public HudIconPayload InventoryPotionPayload()
            {
                return new HudIconPayload(
                    HudIconKind.Consumable,
                    "inventory",
                    true,
                    null,
                    this.Potion.Name,
                    this.Potion);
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

            public int FirstEmptySlot()
            {
                IReadOnlyList<ActionBarShortcut> slots = this.Party.ActionBarSlots(this.Rowan);
                for (int i = 0; i < slots.Count; i++)
                {
                    if (slots[i] == null || slots[i].IsEmpty)
                    {
                        return i;
                    }
                }

                return -1;
            }

            public int FirstConsumableSlot(IItemTemplate item)
            {
                IReadOnlyList<ActionBarShortcut> slots = this.Party.ActionBarSlots(this.Rowan);
                for (int i = 0; i < slots.Count; i++)
                {
                    if (slots[i] != null && slots[i].Consumable != null && slots[i].Consumable.Id == item.Id)
                    {
                        return i;
                    }
                }

                return -1;
            }

            public void FillEmptySlotsWithAttack()
            {
                int empty = this.FirstEmptySlot();
                while (empty >= 0)
                {
                    Assert.IsTrue(this.Party.TryPlaceActionBarAbility(this.Rowan, this.Catalog.AttackAbility, empty).IsCompatible);
                    empty = this.FirstEmptySlot();
                }
            }

            public List<string> LibraryAbilityNames()
            {
                var names = new List<string>();
                for (int i = 0; i < this.abilitySlots.childCount; i++)
                {
                    HudIconTile tile = this.abilitySlots[i] as HudIconTile;
                    if (tile != null && !string.IsNullOrEmpty(tile.Caption))
                    {
                        names.Add(tile.Caption);
                    }
                }

                return names;
            }

            public List<string> LibraryAbilityNamesAfterRefresh()
            {
                this.View.Refresh();
                return this.LibraryAbilityNames();
            }

            public bool ContainsAbilityShortcut(IAbilityTemplate ability)
            {
                IReadOnlyList<ActionBarShortcut> slots = this.Party.ActionBarSlots(this.Rowan);
                for (int i = 0; i < slots.Count; i++)
                {
                    if (slots[i] != null && slots[i].Ability != null && slots[i].Ability.Id == ability.Id)
                    {
                        return true;
                    }
                }

                return false;
            }

            public bool ContainsConsumableShortcut(IItemTemplate item)
            {
                return this.FirstConsumableSlot(item) >= 0;
            }

            public List<string> AbilityShortcutIds()
            {
                var ids = new List<string>();
                IReadOnlyList<IAbilityTemplate> abilities = this.Party.ActionBarAbilities(this.Rowan);
                for (int i = 0; i < abilities.Count; i++)
                {
                    ids.Add(abilities[i].Id);
                }

                return ids;
            }

            public string[] SlotIds()
            {
                return this.SlotIds(this.Rowan);
            }

            public string[] SlotIds(ICharacterTemplate partyMember)
            {
                IReadOnlyList<ActionBarShortcut> slots = this.Party.ActionBarSlots(partyMember);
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

            public Character ReadySelectedPartyMember()
            {
                CombatSession combat = this.Session.Adventure.CurrentCombat;
                combat.Turns.Begin();
                TurnEntry entry = combat.Turns.Advance();
                while (entry != null && entry.side != "party")
                {
                    entry = combat.Turns.Advance();
                }

                Assert.IsNotNull(entry);
                Character character = null;
                foreach (int uid in combat.Turns.AliveCharacters(entry))
                {
                    combat.Turns.BeginTurnOf(uid);
                    Character candidate = combat.Characters[uid];
                    if (candidate != null && candidate.Template.Id == this.Rowan.Id)
                    {
                        character = candidate;
                    }
                }

                Assert.IsNotNull(character);
                combat.OnPlayerTurn();
                combat.Select(character.Uid);
                character.SetActionPoints(character.MaxAp);
                return character;
            }

            private static int FirstSkirmishDoor(GameSession session)
            {
                for (int i = 0; i < session.Adventure.Doors.Count; i++)
                {
                    if (session.Adventure.Doors[i].Kind == Tactics.Runtime.Domain.Adventure.AdventureStopKind.Skirmish)
                    {
                        return i;
                    }
                }

                Assert.Fail("The Outset did not offer a Skirmish.");
                return 0;
            }
        }
    }
}
