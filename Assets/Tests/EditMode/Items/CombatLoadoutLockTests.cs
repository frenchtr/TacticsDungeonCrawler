using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Presentation.ActionSlots;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using Tactics.Tests.EditMode.Combat;
using Tactics.Tests.EditMode.Party;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Items
{
    public class CombatLoadoutLockTests
    {
        [Test]
        public void GivenSkirmishInProgress_WhenPlayerTriesToMoveLoadoutItem_ThenItemStaysEquipped()
        {
            // Given
            CombatLoadoutLockFixture fixture = CombatLoadoutLockFixture.StartSkirmish();
            IItemTemplate equipped = fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon);
            Assert.IsNotNull(equipped);

            // When
            fixture.View.PerformDefault(fixture.EquippedWeaponPayload(equipped));
            fixture.View.ApplyDrop(
                fixture.EquippedWeaponPayload(equipped),
                fixture.InventoryTarget());

            // Then
            Assert.AreEqual(equipped.Id, fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(equipped));
        }

        [Test]
        public void GivenCombatEncounter_WhenPlayerMovesLoadoutItem_ThenItemStaysEquipped()
        {
            // Given
            CombatLoadoutLockFixture fixture = CombatLoadoutLockFixture.StartCombatEncounter();
            IItemTemplate equipped = fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon);
            Assert.IsNotNull(equipped);

            // When
            fixture.View.ApplyDrop(
                fixture.EquippedWeaponPayload(equipped),
                fixture.InventoryTarget());

            // Then
            Assert.AreEqual(equipped.Id, fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon).Id);
        }

        [Test]
        public void GivenCombatEncounter_WhenPlayerUsesInventoryConsumable_ThenConsumableIsSpent()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = StartingPartyFixture.CreateOutfitted(catalog);
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            int potionsBefore = party.AvailableCount(potion);
            Assert.Greater(potionsBefore, 0);
            var world = new CombatTestWorld("ridge_watch", catalog, party);
            Character actor = BeginPartyTurn(world);
            world.Ready(actor);
            world.Session.Select(actor.Uid);

            // When
            CombatCommandResult used = world.Session.UseItem(actor.Uid, potion);

            // Then
            Assert.IsTrue(used.IsOk, used.Reason);
            Assert.AreEqual(potionsBefore - 1, party.AvailableCount(potion));
        }

        [Test]
        public void GivenCombatEncounter_WhenPlayerPlacesActionBarShortcut_ThenShortcutMoves()
        {
            // Given
            CombatLoadoutLockFixture fixture = CombatLoadoutLockFixture.StartSkirmish();
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            Assert.Greater(fixture.Party.AvailableCount(potion), 0);
            fixture.Party.ActionBarSlots(fixture.Rowan);
            int emptySlot = FirstEmptyActionBarSlot(fixture.Party, fixture.Rowan);
            Assert.GreaterOrEqual(emptySlot, 0);
            var payload = fixture.InventoryConsumablePayload(potion);
            var target = new HudDropTarget("action-bar", true, fixture.Rowan, null, EquipmentSlot.Weapon, false, null, emptySlot);

            // When
            bool canPickUp = ActionButtonControls.CanPickUp(payload);
            bool canDrop = fixture.View.CanDrop(payload, target);
            fixture.View.ApplyDrop(payload, target);

            // Then
            Assert.IsFalse(payload.IsLocked);
            Assert.IsTrue(canPickUp);
            Assert.IsTrue(canDrop);
            Assert.AreEqual(potion.Id, fixture.Party.ActionBarSlots(fixture.Rowan)[emptySlot].Consumable.Id);
        }

        private static Character BeginPartyTurn(CombatTestWorld world)
        {
            world.BeginTurns();
            TurnEntry entry = world.AdvanceTurn();
            while (entry != null && entry.side != "party")
            {
                entry = world.AdvanceTurn();
            }

            Assert.IsNotNull(entry);
            foreach (int uid in world.AliveIn(entry))
            {
                world.BeginTurnOf(uid);
            }

            world.Session.OnPlayerTurn();
            Character character = world.SelectedCharacter();
            Assert.IsNotNull(character);
            character.SetActionPoints(character.MaxAp);
            return character;
        }

        private static int FirstEmptyActionBarSlot(PartyModel party, ICharacterTemplate partyMember)
        {
            var slots = party.ActionBarSlots(partyMember);
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] == null || slots[i].IsEmpty)
                {
                    return i;
                }
            }

            return -1;
        }

        [Test]
        public void GivenSkirmishVictoryThatDoesNotCompleteQuest_WhenPlayerChangesLoadout_ThenLoadoutUpdates()
        {
            // Given
            CombatLoadoutLockFixture fixture = CombatLoadoutLockFixture.StartSkirmish();
            IItemTemplate equipped = fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon);
            Assert.IsNotNull(equipped);
            fixture.Session.CompleteCombatEncounter(true);
            Assert.IsTrue(fixture.Session.IsAwaitingOutfit);
            Assert.IsFalse(fixture.Session.Adventure.Quest.IsCompleted);
            fixture.View.Show(fixture.Catalog, fixture.Party, fixture.Session);

            // When
            fixture.View.ApplyDrop(
                fixture.EquippedWeaponPayload(equipped),
                fixture.InventoryTarget());

            // Then
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Rowan, EquipmentSlot.Weapon));
            Assert.IsTrue(fixture.Party.ContainsInInventory(equipped));
        }

        private sealed class CombatLoadoutLockFixture
        {
            private CombatLoadoutLockFixture(
                GameCatalog catalog,
                GameSession session,
                PartyLoadoutView view,
                ICharacterTemplate rowan)
            {
                this.Catalog = catalog;
                this.Session = session;
                this.View = view;
                this.Rowan = rowan;
            }

            public GameCatalog Catalog { get; }

            public GameSession Session { get; }

            public PartyLoadoutView View { get; }

            public ICharacterTemplate Rowan { get; }

            public PartyModel Party => this.Session.Party;

            public static CombatLoadoutLockFixture StartSkirmish()
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                GameSessionPartyFixture.ClearLoadoutsToStash(session);
                ICharacterTemplate rowan = GameSessionPartyFixture.MemberAt(session.Party, 0);
                IItemTemplate hammer = CatalogFind.Item(catalog, "war_hammer");
                IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
                Assert.IsTrue(session.TryTakeFromStash(hammer).IsCompatible);
                Assert.IsTrue(session.TryTakeFromStash(potion).IsCompatible);
                Assert.IsTrue(session.Party.TryEquip(rowan, hammer).IsCompatible);
                session.Embark();
                session.ChooseDoor(FirstSkirmishDoor(session));
                Assert.IsTrue(session.IsCombatEncounterInProgress);
                var view = new PartyLoadoutView(new VisualElement(), null, null, null);
                view.Show(catalog, session.Party, session);
                return new CombatLoadoutLockFixture(catalog, session, view, rowan);
            }

            public static CombatLoadoutLockFixture StartCombatEncounter()
            {
                CombatLoadoutLockFixture fixture = StartSkirmish();
                fixture.View.SetCombatEncounterActive(true);
                return fixture;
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

            public HudIconPayload InventoryConsumablePayload(IItemTemplate consumable)
            {
                return new HudIconPayload(
                    HudIconKind.Consumable,
                    "inventory",
                    true,
                    null,
                    consumable.Name,
                    consumable);
            }

            public HudDropTarget InventoryTarget()
            {
                return new HudDropTarget("inventory", true);
            }

            private static int FirstSkirmishDoor(GameSession session)
            {
                for (int i = 0; i < session.Adventure.Doors.Count; i++)
                {
                    if (session.Adventure.Doors[i].Kind == AdventureStopKind.Skirmish)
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
