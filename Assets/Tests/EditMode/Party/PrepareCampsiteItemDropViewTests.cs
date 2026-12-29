using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class PrepareCampsiteItemDropViewTests
    {
        [Test]
        public void GivenPrepare_WhenThePlayerDragsAStashItemOntoAMatchingLoadoutActionSlot_ThenTheViewDropSucceedsAndThePartyLoadoutShowsTheItem()
        {
            // Given
            PrepareViewFixture fixture = PrepareViewFixture.Create();
            int stashSlot = fixture.StashSlotOf(fixture.WarHammer);
            Assert.GreaterOrEqual(stashSlot, 0);

            // When
            fixture.View.ApplyDrop(
                fixture.StashPayload(fixture.WarHammer, stashSlot),
                fixture.EmptyWeaponTarget());

            // Then
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(fixture.Member, EquipmentSlot.Weapon).Id);
            Assert.IsNull(fixture.Session.Town.Stash.ItemAt(stashSlot));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WarHammer));
        }

        [Test]
        public void GivenPrepareAndEquippedItem_WhenThePlayerDragsThatItemOntoANamedInventoryActionSlot_ThenTheViewDropSucceedsAndTheItemOccupiesThatInventoryActionSlot()
        {
            // Given
            PrepareViewFixture fixture = PrepareViewFixture.Create();
            int stashSlot = fixture.StashSlotOf(fixture.WarHammer);
            fixture.View.ApplyDrop(
                fixture.StashPayload(fixture.WarHammer, stashSlot),
                fixture.EmptyWeaponTarget());
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(fixture.Member, EquipmentSlot.Weapon).Id);

            // When
            fixture.View.ApplyDrop(
                fixture.EquippedWeaponPayload(),
                fixture.EmptyInventoryTarget(4));

            // Then
            Assert.IsNull(fixture.Party.EquippedItem(fixture.Member, EquipmentSlot.Weapon));
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.Inventory.TemplateAt(4).Id);
        }

        [Test]
        public void GivenPrepareAndEquippedEquipment_WhenThePlayerDropsItOntoAnEmptyMatchingLoadoutActionSlotOnTheSameCharacter_ThenItOccupiesThatActionSlotAndIsNotLeftInTheInventory()
        {
            // Given
            PrepareViewFixture fixture = PrepareViewFixture.Create();
            int stashSlot = fixture.StashSlotOf(fixture.WarHammer);
            fixture.View.ApplyDrop(
                fixture.StashPayload(fixture.WarHammer, stashSlot),
                fixture.EmptyWeaponTarget());

            // When
            fixture.View.ApplyDrop(
                fixture.EquippedWeaponPayload(),
                fixture.EmptyWeaponTarget());

            // Then
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Party.EquippedItem(fixture.Member, EquipmentSlot.Weapon).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WarHammer));
        }

        [Test]
        public void GivenPrepareInventoryPassiveOrbAndOccupiedMatchingLoadoutActionSlot_WhenThePlayerDropsTheInventoryPassiveOrbThere_ThenTheViewDropSucceedsAndTheItemsSwap()
        {
            // Given
            PrepareViewFixture fixture = PrepareViewFixture.Create();
            Assert.IsTrue(fixture.Session.TryTakeFromStash(fixture.Focus).IsCompatible);
            Assert.IsTrue(fixture.Session.TryTakeFromStash(fixture.Vitality).IsCompatible);
            int focusSlot = fixture.Party.Inventory.FirstMatchingSlot(fixture.Focus);
            Assert.GreaterOrEqual(focusSlot, 0);
            fixture.View.ApplyDrop(
                fixture.InventoryPassivePayload(fixture.Focus, focusSlot),
                fixture.EmptyPassiveTarget(0));
            Assert.AreEqual(fixture.Focus.Id, fixture.Party.EnsureCharacter(fixture.Member).PassiveOrbAt(0).Template.Id);
            int vitalitySlot = fixture.Party.Inventory.FirstMatchingSlot(fixture.Vitality);
            Assert.GreaterOrEqual(vitalitySlot, 0);

            // When
            fixture.View.ApplyDrop(
                fixture.InventoryPassivePayload(fixture.Vitality, vitalitySlot),
                fixture.OccupiedPassiveTarget(0));

            // Then
            Assert.AreEqual(fixture.Vitality.Id, fixture.Party.EnsureCharacter(fixture.Member).PassiveOrbAt(0).Template.Id);
            Assert.IsTrue(fixture.Party.ContainsInInventory(fixture.Focus));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Vitality));
        }

        private sealed class PrepareViewFixture
        {
            private PrepareViewFixture(GameCatalog catalog, GameSession session, PartyLoadoutView view)
            {
                this.Session = session;
                this.View = view;
                this.Member = GameSessionPartyFixture.MemberAt(session.Party, 0);
                this.WarHammer = CatalogFind.Item(catalog, "war_hammer");
                this.Focus = CatalogFind.Item(catalog, "passive_focus");
                this.Vitality = CatalogFind.Item(catalog, "passive_vitality");
            }

            public GameSession Session { get; }

            public PartyLoadoutView View { get; }

            public PartyModel Party => this.Session.Party;

            public ICharacterTemplate Member { get; }

            public IItemTemplate WarHammer { get; }

            public IItemTemplate Focus { get; }

            public IItemTemplate Vitality { get; }

            public static PrepareViewFixture Create()
            {
                var catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                GameSessionPartyFixture.ClearLoadoutsToStash(session);
                var view = new PartyLoadoutView(new VisualElement(), null, null, null);
                view.Show(catalog, session.Party, session);
                view.SelectPartyMember(GameSessionPartyFixture.MemberAt(session.Party, 0));
                return new PrepareViewFixture(catalog, session, view);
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

            public HudIconPayload EquippedWeaponPayload()
            {
                return new HudIconPayload(
                    HudIconKind.Equipment,
                    EquipmentSlot.Weapon.ToString(),
                    false,
                    null,
                    this.WarHammer.Name,
                    this.WarHammer,
                    null,
                    null,
                    this.Member);
            }

            public HudDropTarget EmptyWeaponTarget()
            {
                return new HudDropTarget(
                    "equipment",
                    true,
                    this.Member,
                    null,
                    EquipmentSlot.Weapon);
            }

            public HudIconPayload InventoryPassivePayload(IItemTemplate item, int slotIndex)
            {
                return new HudIconPayload(
                    HudIconKind.Passive,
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

            public HudDropTarget EmptyPassiveTarget(int slotIndex)
            {
                return new HudDropTarget(
                    "passive",
                    true,
                    this.Member,
                    null,
                    EquipmentSlot.Weapon,
                    false,
                    null,
                    slotIndex);
            }

            public HudDropTarget OccupiedPassiveTarget(int slotIndex)
            {
                return new HudDropTarget(
                    "passive",
                    false,
                    this.Member,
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
