using NUnit.Framework;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class OccupiedAbilityOrbActionSlotDropTests
    {
        [Test]
        public void GivenTwoAbilityOrbsThatCanOccupyEachOthersActionSlots_WhenDroppedOntoTheOccupiedActionSlot_ThenTheAbilityOrbsSwap()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate frostNova = CatalogFind.Item(catalog, "orb_frost_nova");
            IItemTemplate increasedArea = CatalogFind.Item(catalog, "support_increased_area");
            party.TryAddItem(fireball);
            party.TryAddItem(frostNova);
            party.TryAddItem(increasedArea);
            Assert.IsTrue(party.TryEquipAbilityOrb(alden, fireball).IsCompatible);
            Assert.IsTrue(party.TryEquipAbilityOrb(alden, frostNova).IsCompatible);
            Assert.IsTrue(party.TryLinkSupport(alden, fireball, increasedArea).IsCompatible);
            PartyLoadoutView view = this.CreateView(catalog, party);

            // When
            view.ApplyDrop(
                this.EquippedAbilityOrbPayload(alden, fireball),
                this.OccupiedAbilityOrbTarget(alden, frostNova));

            // Then
            CharacterLoadout loadout = party.CharacterOrbs(alden);
            Assert.AreEqual(frostNova.Id, loadout.AbilityOrbs[0].AbilityOrb.Id);
            Assert.AreEqual(fireball.Id, loadout.AbilityOrbs[1].AbilityOrb.Id);
            Assert.AreEqual(1, loadout.FindAbility(fireball).SupportOrbs.Count);
            Assert.AreEqual(increasedArea.Id, loadout.FindAbility(fireball).SupportOrbs[0].Id);
            Assert.AreEqual(0, loadout.FindAbility(frostNova).SupportOrbs.Count);
        }

        [Test]
        public void GivenAnInventoryAbilityOrbAndAnOccupiedLoadoutActionSlot_WhenDropped_ThenTheAbilityOrbsSwap()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate frostNova = CatalogFind.Item(catalog, "orb_frost_nova");
            IItemTemplate healingLight = CatalogFind.Item(catalog, "orb_healing_light");
            party.TryAddItem(fireball);
            party.TryAddItem(frostNova);
            party.TryAddItem(healingLight);
            Assert.IsTrue(party.TryEquipAbilityOrb(alden, fireball).IsCompatible);
            Assert.IsTrue(party.TryEquipAbilityOrb(alden, frostNova).IsCompatible);
            PartyLoadoutView view = this.CreateView(catalog, party);

            // When
            view.ApplyDrop(
                this.InventoryAbilityOrbPayload(healingLight),
                this.OccupiedAbilityOrbTarget(alden, frostNova));

            // Then
            CharacterLoadout loadout = party.CharacterOrbs(alden);
            Assert.AreEqual(fireball.Id, loadout.AbilityOrbs[0].AbilityOrb.Id);
            Assert.AreEqual(healingLight.Id, loadout.AbilityOrbs[1].AbilityOrb.Id);
            Assert.IsTrue(this.PoolContains(party, frostNova));
            Assert.IsFalse(this.PoolContains(party, healingLight));
        }

        [Test]
        public void GivenASwapWhereTheIncomingAbilityOrbCannotOccupyTheDestinationActionSlot_WhenDropped_ThenBothAbilityOrbsReturnHome()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate frostNova = CatalogFind.Item(catalog, "orb_frost_nova");
            party.TryAddItem(fireball);
            party.TryAddItem(fireball);
            party.TryAddItem(frostNova);
            Assert.IsTrue(party.TryEquipAbilityOrb(alden, fireball).IsCompatible);
            Assert.IsTrue(party.TryEquipAbilityOrb(alden, frostNova).IsCompatible);
            PartyLoadoutView view = this.CreateView(catalog, party);
            HudIconPayload incoming = this.InventoryAbilityOrbPayload(fireball);
            HudDropTarget occupiedSlot = this.OccupiedAbilityOrbTarget(alden, frostNova);

            // When
            bool canDrop = view.CanDrop(incoming, occupiedSlot);
            view.ApplyDrop(incoming, occupiedSlot);

            // Then
            CharacterLoadout loadout = party.CharacterOrbs(alden);
            Assert.IsFalse(canDrop);
            Assert.AreEqual(fireball.Id, loadout.AbilityOrbs[0].AbilityOrb.Id);
            Assert.AreEqual(frostNova.Id, loadout.AbilityOrbs[1].AbilityOrb.Id);
            Assert.IsFalse(this.PoolContains(party, frostNova));
            Assert.AreEqual(2, loadout.AbilityOrbs.Count);
        }

        private PartyLoadoutView CreateView(GameCatalog catalog, PartyModel party)
        {
            var view = new PartyLoadoutView(new VisualElement(), null, null, null);
            view.Show(catalog, party);
            return view;
        }

        private HudIconPayload EquippedAbilityOrbPayload(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
        {
            return new HudIconPayload(
                HudIconKind.AbilityOrb,
                "assigned",
                false,
                null,
                abilityOrb.Name,
                abilityOrb,
                null,
                null,
                partyMember);
        }

        private HudIconPayload InventoryAbilityOrbPayload(IItemTemplate abilityOrb)
        {
            return new HudIconPayload(
                HudIconKind.AbilityOrb,
                "inventory",
                true,
                null,
                abilityOrb.Name,
                abilityOrb);
        }

        private HudDropTarget OccupiedAbilityOrbTarget(ICharacterTemplate partyMember, IItemTemplate occupant)
        {
            return new HudDropTarget("ability-orb", false, partyMember, occupant);
        }

        private bool PoolContains(PartyModel party, IItemTemplate abilityOrb)
        {
            for (int i = 0; i < party.AbilityOrbPool.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(party.AbilityOrbPool[i], abilityOrb))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
