using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Presentation.ActionSlots;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using Tactics.Tests.EditMode.Combat;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class PartyOwnedLoadoutMutationTests
    {
        [Test]
        public void GivenAbilityOrbInKnownInventoryActionSlot_WhenPartyPlacesItOnOccupiedLoadoutActionSlot_ThenPlaceFailsAndAbilityOrbStaysInThatInventoryActionSlot()
        {
            // Given
            PartyMutationFixture fixture = PartyMutationFixture.CreateEmptyParty();
            Assert.IsTrue(fixture.Party.TryAddItem(fixture.Fireball).IsCompatible);
            Assert.IsTrue(fixture.Party.TryAddItem(fixture.FrostNova).IsCompatible);
            Assert.IsTrue(fixture.Party.TryEquipAbilityOrbAt(fixture.Alden, fixture.Fireball, 0).IsCompatible);
            int inventorySlot = fixture.Party.Inventory.FirstMatchingSlot(fixture.FrostNova);
            Assert.GreaterOrEqual(inventorySlot, 0);

            // When
            CompatibilityResult placed = fixture.Party.TryEquipAbilityOrbAt(
                fixture.Alden,
                fixture.FrostNova,
                0,
                inventorySlot);

            // Then
            Assert.IsFalse(placed.IsCompatible);
            Assert.AreEqual(fixture.FrostNova.Id, fixture.Party.Inventory.TemplateAt(inventorySlot).Id);
            Assert.AreEqual(fixture.Fireball.Id, fixture.Party.CharacterOrbs(fixture.Alden).AbilityOrbAt(0).AbilityOrb.Id);
            Assert.IsNull(fixture.Party.CharacterOrbs(fixture.Alden).FindAbility(fixture.FrostNova));
        }

        [Test]
        public void GivenSupportOrbInKnownInventoryActionSlot_WhenPartyLinksItWhereRequiresRejectsThePlace_ThenPlaceFailsAndSupportOrbStaysInThatInventoryActionSlot()
        {
            // Given
            PartyMutationFixture fixture = PartyMutationFixture.CreateEmptyParty();
            Assert.IsTrue(fixture.Party.TryAddItem(fixture.HealingLight).IsCompatible);
            Assert.IsTrue(fixture.Party.TryAddItem(fixture.Burning).IsCompatible);
            Assert.IsTrue(fixture.Party.TryEquipAbilityOrb(fixture.Sera, fixture.HealingLight).IsCompatible);
            int inventorySlot = fixture.Party.Inventory.FirstMatchingSlot(fixture.Burning);
            Assert.GreaterOrEqual(inventorySlot, 0);

            // When
            CompatibilityResult linked = fixture.Party.TryLinkSupportAt(
                fixture.Sera,
                fixture.HealingLight,
                fixture.Burning,
                0,
                inventorySlot);

            // Then
            Assert.IsFalse(linked.IsCompatible);
            Assert.AreEqual(fixture.Burning.Id, fixture.Party.Inventory.TemplateAt(inventorySlot).Id);
            Assert.AreEqual(0, fixture.Party.CharacterOrbs(fixture.Sera).FindAbility(fixture.HealingLight).SupportOrbs.Count);
        }

        [Test]
        public void GivenCarriedManaAboveUnequippedMaximum_WhenPartyLoadoutMutationFails_ThenCurrentManaStaysUnchanged()
        {
            // Given
            PartyMutationFixture fixture = PartyMutationFixture.CreateEmptyParty();
            Assert.IsTrue(fixture.Party.TryAddItem(fixture.WellspringCharm).IsCompatible);
            Assert.IsTrue(fixture.Party.TryAddItem(fixture.Fireball).IsCompatible);
            Assert.IsTrue(fixture.Party.TryAddItem(fixture.FrostNova).IsCompatible);
            Assert.IsTrue(fixture.Party.TryEquip(fixture.Alden, fixture.WellspringCharm).IsCompatible);
            Assert.IsTrue(fixture.Party.TryEquipAbilityOrbAt(fixture.Alden, fixture.Fireball, 0).IsCompatible);
            int unequippedMaximum = fixture.UnequippedMaximumMana();
            int raisedCurrent = unequippedMaximum + 3;
            fixture.Party.RecordCarriedMana(fixture.Alden, raisedCurrent);
            Assert.Less(raisedCurrent, fixture.Party.Evaluate(fixture.Alden).MaxMana);
            int inventorySlot = fixture.Party.Inventory.FirstMatchingSlot(fixture.FrostNova);

            // When
            CompatibilityResult placed = fixture.Party.TryEquipAbilityOrbAt(
                fixture.Alden,
                fixture.FrostNova,
                0,
                inventorySlot);

            // Then
            Assert.IsFalse(placed.IsCompatible);
            Assert.IsTrue(fixture.Party.TryGetCarriedMana(fixture.Alden, out int carriedMana));
            Assert.AreEqual(raisedCurrent, carriedMana);
            Assert.AreEqual(fixture.WellspringCharm.Id, fixture.Party.EquippedItem(fixture.Alden, EquipmentSlot.Accessory).Id);
        }

        [Test]
        public void GivenPrepare_WhenPlayerEquipsAbilityOrbFromInventory_ThenLoadoutAndInventoryShowTheResult()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            GameSessionPartyFixture.ClearLoadoutsToStash(session);
            session.Town.Stash.Clear();
            session.Party.Inventory.Clear();
            ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            session.Town.Stash.Add(fireball);
            Assert.IsTrue(session.TryTakeFromStash(fireball).IsCompatible);
            int inventorySlot = session.Party.Inventory.FirstMatchingSlot(fireball);
            PartyLoadoutView view = CreateView(catalog, session);

            // When
            view.ApplyDrop(
                InventoryAbilityOrbPayload(fireball, inventorySlot),
                EmptyAbilityOrbTarget(partyMember, 0));

            // Then
            Assert.AreEqual(fireball.Id, session.Party.CharacterOrbs(partyMember).AbilityOrbAt(0).AbilityOrb.Id);
            Assert.IsFalse(session.Party.ContainsInInventory(fireball));
        }

        [Test]
        public void GivenOutfittedParty_WhenCompositionIsReadThroughParty_ThenComposedAbilityMatchesLinkedSupports()
        {
            // Given
            var catalog = new GameCatalog();
            PartyModel party = StartingPartyFixture.CreateOutfitted(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");

            // When
            ModifiedAbility composed = party.Compose(alden, fireball);

            // Then
            Assert.AreEqual(2, composed.Runtime.AreaRadius);
            Assert.AreEqual(2, composed.LinkedSupports.Count);
            Assert.AreEqual(fireball.Id, party.CharacterOrbs(alden).FindAbility(fireball).AbilityOrb.Id);
        }

        private static PartyLoadoutView CreateView(GameCatalog catalog, GameSession session)
        {
            var view = new PartyLoadoutView(new VisualElement(), null, null, null);
            view.Show(catalog, session.Party, session);
            view.SelectPartyMember(GameSessionPartyFixture.MemberAt(session.Party, 0));
            return view;
        }

        private static HudIconPayload InventoryAbilityOrbPayload(IItemTemplate abilityOrb, int slotIndex)
        {
            return new HudIconPayload(
                HudIconKind.AbilityOrb,
                "inventory",
                true,
                null,
                abilityOrb.Name,
                abilityOrb,
                null,
                null,
                null,
                null,
                false,
                slotIndex);
        }

        private static HudDropTarget EmptyAbilityOrbTarget(ICharacterTemplate partyMember, int slotIndex)
        {
            return new HudDropTarget(
                "ability-orb",
                true,
                partyMember,
                null,
                EquipmentSlot.Weapon,
                false,
                ActionButtonKinds.AbilityOrbOnly,
                slotIndex);
        }

        private sealed class PartyMutationFixture
        {
            private PartyMutationFixture(GameCatalog catalog, PartyModel party)
            {
                this.Catalog = catalog;
                this.Party = party;
                this.Alden = CatalogFind.Character(catalog, "alden");
                this.Sera = CatalogFind.Character(catalog, "sera");
                this.Fireball = CatalogFind.Item(catalog, "orb_fireball");
                this.FrostNova = CatalogFind.Item(catalog, "orb_frost_nova");
                this.HealingLight = CatalogFind.Item(catalog, "orb_healing_light");
                this.Burning = CatalogFind.Item(catalog, "support_burning");
                this.WellspringCharm = CatalogFind.Item(catalog, "wellspring_charm");
            }

            public GameCatalog Catalog { get; }

            public PartyModel Party { get; }

            public ICharacterTemplate Alden { get; }

            public ICharacterTemplate Sera { get; }

            public IItemTemplate Fireball { get; }

            public IItemTemplate FrostNova { get; }

            public IItemTemplate HealingLight { get; }

            public IItemTemplate Burning { get; }

            public IItemTemplate WellspringCharm { get; }

            public static PartyMutationFixture CreateEmptyParty()
            {
                var catalog = new GameCatalog();
                return new PartyMutationFixture(catalog, PartyModel.CreateStartingParty(catalog));
            }

            public int UnequippedMaximumMana()
            {
                Assert.IsTrue(this.Party.TryUnequip(this.Alden, EquipmentSlot.Accessory).IsCompatible);
                int maximumMana = this.Party.Evaluate(this.Alden).MaxMana;
                Assert.IsTrue(this.Party.TryEquip(this.Alden, this.WellspringCharm).IsCompatible);
                return maximumMana;
            }
        }
    }
}
