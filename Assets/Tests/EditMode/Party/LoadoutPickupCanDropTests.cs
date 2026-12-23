using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Presentation.ActionSlots;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class LoadoutPickupCanDropTests
    {
        [Test]
        public void GivenHemorrhageSupportOrb_WhenPickedUp_ThenShieldWallSupportActionSlotsRejectTheDrop()
        {
            // Given
            LoadoutDropFixture fixture = LoadoutDropFixture.CreateWithShieldWallAndFireball();
            HudIconPayload hemorrhage = fixture.InventorySupportPayload(fixture.Hemorrhage);
            HudDropTarget shieldWallSupport = fixture.EmptySupportTarget(fixture.Alden, fixture.ShieldWall, 0);

            // When
            bool canDrop = fixture.View.CanDrop(hemorrhage, shieldWallSupport);

            // Then
            Assert.IsFalse(canDrop);
        }

        [Test]
        public void GivenHemorrhageSupportOrb_WhenPickedUp_ThenFireballSupportActionSlotsAcceptTheDrop()
        {
            // Given
            LoadoutDropFixture fixture = LoadoutDropFixture.CreateWithShieldWallAndFireball();
            HudIconPayload hemorrhage = fixture.InventorySupportPayload(fixture.Hemorrhage);
            HudDropTarget fireballSupport = fixture.EmptySupportTarget(fixture.Alden, fixture.Fireball, 0);

            // When
            bool canDrop = fixture.View.CanDrop(hemorrhage, fireballSupport);

            // Then
            Assert.IsTrue(canDrop);
        }

        [Test]
        public void GivenStashWarHammer_WhenPickedUp_ThenArmorActionSlotRejectsTheDrop()
        {
            // Given
            LoadoutDropFixture fixture = LoadoutDropFixture.CreatePrepare();
            HudIconPayload warHammer = fixture.StashPayload(fixture.WarHammer);
            HudDropTarget armorSlot = fixture.EquipmentTarget(fixture.Alden, EquipmentSlot.Armor, true);

            // When
            bool canDrop = fixture.View.CanDrop(warHammer, armorSlot);

            // Then
            Assert.IsFalse(canDrop);
        }

        [Test]
        public void GivenStashWarHammer_WhenPickedUp_ThenWeaponActionSlotAcceptsTheDrop()
        {
            // Given
            LoadoutDropFixture fixture = LoadoutDropFixture.CreatePrepare();
            HudIconPayload warHammer = fixture.StashPayload(fixture.WarHammer);
            HudDropTarget weaponSlot = fixture.EquipmentTarget(fixture.Alden, EquipmentSlot.Weapon, true);

            // When
            bool canDrop = fixture.View.CanDrop(warHammer, weaponSlot);

            // Then
            Assert.IsTrue(canDrop);
        }

        [Test]
        public void GivenStashHemorrhage_WhenPickedUp_ThenShieldWallSupportActionSlotsRejectTheDrop()
        {
            // Given
            LoadoutDropFixture fixture = LoadoutDropFixture.CreatePrepareWithShieldWallAndFireball();
            HudIconPayload hemorrhage = fixture.StashPayload(fixture.Hemorrhage);
            HudDropTarget shieldWallSupport = fixture.EmptySupportTarget(fixture.Alden, fixture.ShieldWall, 0);

            // When
            bool canDrop = fixture.View.CanDrop(hemorrhage, shieldWallSupport);

            // Then
            Assert.IsFalse(canDrop);
        }

        [Test]
        public void GivenTwoEquippedPassiveOrbs_WhenPickedUp_ThenOccupiedPassiveActionSlotAcceptsTheSwap()
        {
            // Given
            LoadoutDropFixture fixture = LoadoutDropFixture.CreateWithTwoPassives();
            HudIconPayload ironhide = fixture.EquippedPassivePayload(fixture.Alden, fixture.Ironhide);
            HudDropTarget occupiedPassive = fixture.PassiveTarget(fixture.Alden, 1, false);

            // When
            bool canDrop = fixture.View.CanDrop(ironhide, occupiedPassive);

            // Then
            Assert.IsTrue(canDrop);
        }

        [Test]
        public void GivenTwoCompatibleLinkedSupportOrbs_WhenPickedUp_ThenOccupiedSupportActionSlotAcceptsTheSwap()
        {
            // Given
            LoadoutDropFixture fixture = LoadoutDropFixture.CreateWithCompatibleFireballSupports();
            HudIconPayload increasedArea = fixture.LinkedSupportPayload(fixture.Alden, fixture.Fireball, fixture.IncreasedArea);
            HudDropTarget occupiedBurning = fixture.OccupiedSupportTarget(fixture.Alden, fixture.Fireball, 1);

            // When
            bool canDrop = fixture.View.CanDrop(increasedArea, occupiedBurning);

            // Then
            Assert.IsTrue(canDrop);
        }

        [Test]
        public void GivenLinkedSupportOrb_WhenPickedUp_ThenIncompatibleOccupiedSupportActionSlotRejectsTheSwap()
        {
            // Given
            LoadoutDropFixture fixture = LoadoutDropFixture.CreateWithIncompatibleOccupiedSupports();
            HudIconPayload widerBurst = fixture.LinkedSupportPayload(fixture.Alden, fixture.Fireball, fixture.WiderBurst);
            HudDropTarget occupiedFrostSupport = fixture.OccupiedSupportTarget(fixture.Alden, fixture.FrostNova, 0);

            // When
            bool canDrop = fixture.View.CanDrop(widerBurst, occupiedFrostSupport);

            // Then
            Assert.IsFalse(canDrop);
        }

        [Test]
        public void GivenAbilityOrbAlreadyEquipped_WhenPickedUpFromInventory_ThenEmptyAbilityActionSlotRejectsTheDuplicate()
        {
            // Given
            LoadoutDropFixture fixture = LoadoutDropFixture.CreateWithDuplicateFireball();
            HudIconPayload duplicateFireball = fixture.InventoryAbilityPayload(fixture.Fireball);
            HudDropTarget emptyAbilitySlot = fixture.EmptyAbilityTarget(fixture.Alden, 1);

            // When
            bool canDrop = fixture.View.CanDrop(duplicateFireball, emptyAbilitySlot);

            // Then
            Assert.IsFalse(canDrop);
        }

        [Test]
        public void GivenUniqueSupportOrbAlreadyLinked_WhenPickedUp_ThenAnotherSupportActionSlotOnThatAbilityRejectsTheDrop()
        {
            // Given
            LoadoutDropFixture fixture = LoadoutDropFixture.CreateWithLinkedHemorrhage();
            HudIconPayload secondHemorrhage = fixture.InventorySupportPayload(fixture.Hemorrhage);
            HudDropTarget emptyFireballSupport = fixture.EmptySupportTarget(fixture.Alden, fixture.Fireball, 1);

            // When
            bool canDrop = fixture.View.CanDrop(secondHemorrhage, emptyFireballSupport);

            // Then
            Assert.IsFalse(canDrop);
        }

        private sealed class LoadoutDropFixture
        {
            private LoadoutDropFixture(GameCatalog catalog, PartyModel party, PartyLoadoutView view)
            {
                this.Catalog = catalog;
                this.Party = party;
                this.View = view;
                this.Alden = ResolveAlden(catalog, party);
                this.Fireball = CatalogFind.Item(catalog, "orb_fireball");
                this.FrostNova = CatalogFind.Item(catalog, "orb_frost_nova");
                this.ShieldWall = CatalogFind.Item(catalog, "orb_shield_wall");
                this.Hemorrhage = CatalogFind.Item(catalog, "support_hemorrhage");
                this.IncreasedArea = CatalogFind.Item(catalog, "support_increased_area");
                this.Burning = CatalogFind.Item(catalog, "support_burning");
                this.WiderBurst = CatalogFind.Item(catalog, "support_fireball_meteor_heart");
                this.Permafrost = CatalogFind.Item(catalog, "support_frost_nova_permafrost");
                this.WarHammer = CatalogFind.Item(catalog, "war_hammer");
                this.Ironhide = CatalogFind.Item(catalog, "passive_ironhide");
                this.Bulwark = CatalogFind.Item(catalog, "passive_bulwark");
            }

            public GameCatalog Catalog { get; }

            public PartyModel Party { get; }

            public PartyLoadoutView View { get; }

            public ICharacterTemplate Alden { get; }

            public IItemTemplate Fireball { get; }

            public IItemTemplate FrostNova { get; }

            public IItemTemplate ShieldWall { get; }

            public IItemTemplate Hemorrhage { get; }

            public IItemTemplate IncreasedArea { get; }

            public IItemTemplate Burning { get; }

            public IItemTemplate WiderBurst { get; }

            public IItemTemplate Permafrost { get; }

            public IItemTemplate WarHammer { get; }

            public IItemTemplate Ironhide { get; }

            public IItemTemplate Bulwark { get; }

            public static LoadoutDropFixture CreateWithShieldWallAndFireball()
            {
                LoadoutDropFixture fixture = CreateEmpty();
                fixture.Party.TryAddItem(fixture.Fireball);
                fixture.Party.TryAddItem(fixture.ShieldWall);
                fixture.Party.TryAddItem(fixture.Hemorrhage);
                Assert.IsTrue(fixture.Party.TryEquipAbilityOrb(fixture.Alden, fixture.Fireball).IsCompatible);
                Assert.IsTrue(fixture.Party.TryEquipAbilityOrb(fixture.Alden, fixture.ShieldWall).IsCompatible);
                fixture.View.Show(fixture.Catalog, fixture.Party);
                return fixture;
            }

            public static LoadoutDropFixture CreatePrepare()
            {
                var catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                GameSessionPartyFixture.ClearLoadoutsToStash(session);
                var view = new PartyLoadoutView(new VisualElement(), null, null, null);
                view.Show(catalog, session.Party, session);
                var fixture = new LoadoutDropFixture(catalog, session.Party, view);
                fixture.Session = session;
                return fixture;
            }

            public static LoadoutDropFixture CreatePrepareWithShieldWallAndFireball()
            {
                LoadoutDropFixture fixture = CreatePrepare();
                Assert.IsTrue(fixture.SessionTakeAndEquip(fixture.Fireball));
                Assert.IsTrue(fixture.SessionTakeAndEquip(fixture.ShieldWall));
                fixture.View.Show(fixture.Catalog, fixture.Party, fixture.Session);
                return fixture;
            }

            public static LoadoutDropFixture CreateWithTwoPassives()
            {
                LoadoutDropFixture fixture = CreateEmpty();
                fixture.Party.TryAddItem(fixture.Ironhide);
                fixture.Party.TryAddItem(fixture.Bulwark);
                Assert.IsTrue(fixture.Party.TryEquipPassiveOrbAt(fixture.Alden, fixture.Ironhide, 0).IsCompatible);
                Assert.IsTrue(fixture.Party.TryEquipPassiveOrbAt(fixture.Alden, fixture.Bulwark, 1).IsCompatible);
                fixture.View.Show(fixture.Catalog, fixture.Party);
                return fixture;
            }

            public static LoadoutDropFixture CreateWithCompatibleFireballSupports()
            {
                LoadoutDropFixture fixture = CreateEmpty();
                fixture.Party.TryAddItem(fixture.Fireball);
                fixture.Party.TryAddItem(fixture.IncreasedArea);
                fixture.Party.TryAddItem(fixture.Burning);
                Assert.IsTrue(fixture.Party.TryEquipAbilityOrbAt(fixture.Alden, fixture.Fireball, 0).IsCompatible);
                Assert.IsTrue(fixture.Party.TryLinkSupportAt(fixture.Alden, fixture.Fireball, fixture.IncreasedArea, 0).IsCompatible);
                Assert.IsTrue(fixture.Party.TryLinkSupportAt(fixture.Alden, fixture.Fireball, fixture.Burning, 1).IsCompatible);
                fixture.View.Show(fixture.Catalog, fixture.Party);
                return fixture;
            }

            public static LoadoutDropFixture CreateWithIncompatibleOccupiedSupports()
            {
                LoadoutDropFixture fixture = CreateEmpty();
                fixture.Party.TryAddItem(fixture.Fireball);
                fixture.Party.TryAddItem(fixture.FrostNova);
                fixture.Party.TryAddItem(fixture.WiderBurst);
                fixture.Party.TryAddItem(fixture.Permafrost);
                Assert.IsTrue(fixture.Party.TryEquipAbilityOrb(fixture.Alden, fixture.Fireball).IsCompatible);
                Assert.IsTrue(fixture.Party.TryEquipAbilityOrb(fixture.Alden, fixture.FrostNova).IsCompatible);
                Assert.IsTrue(fixture.Party.TryLinkSupportAt(fixture.Alden, fixture.Fireball, fixture.WiderBurst, 0).IsCompatible);
                Assert.IsTrue(fixture.Party.TryLinkSupportAt(fixture.Alden, fixture.FrostNova, fixture.Permafrost, 0).IsCompatible);
                fixture.View.Show(fixture.Catalog, fixture.Party);
                return fixture;
            }

            public static LoadoutDropFixture CreateWithDuplicateFireball()
            {
                LoadoutDropFixture fixture = CreateEmpty();
                fixture.Party.TryAddItem(fixture.Fireball);
                fixture.Party.TryAddItem(fixture.Fireball);
                Assert.IsTrue(fixture.Party.TryEquipAbilityOrb(fixture.Alden, fixture.Fireball).IsCompatible);
                fixture.View.Show(fixture.Catalog, fixture.Party);
                return fixture;
            }

            public static LoadoutDropFixture CreateWithLinkedHemorrhage()
            {
                LoadoutDropFixture fixture = CreateEmpty();
                fixture.Party.TryAddItem(fixture.Fireball);
                fixture.Party.TryAddItem(fixture.Hemorrhage);
                fixture.Party.TryAddItem(fixture.Hemorrhage);
                Assert.IsTrue(fixture.Party.TryEquipAbilityOrb(fixture.Alden, fixture.Fireball).IsCompatible);
                Assert.IsTrue(fixture.Party.TryLinkSupport(fixture.Alden, fixture.Fireball, fixture.Hemorrhage).IsCompatible);
                fixture.View.Show(fixture.Catalog, fixture.Party);
                return fixture;
            }

            public HudIconPayload InventorySupportPayload(IItemTemplate supportOrb)
            {
                return new HudIconPayload(HudIconKind.SupportOrb, "inventory", true, null, supportOrb.Name, supportOrb);
            }

            public HudIconPayload InventoryAbilityPayload(IItemTemplate abilityOrb)
            {
                return new HudIconPayload(HudIconKind.AbilityOrb, "inventory", true, null, abilityOrb.Name, abilityOrb);
            }

            public HudIconPayload StashPayload(IItemTemplate item)
            {
                HudIconKind kind = HudIconKind.Equipment;
                if (item.IsConsumable)
                {
                    kind = HudIconKind.Consumable;
                }
                else if (item.Kind == ItemKind.PassiveOrb)
                {
                    kind = HudIconKind.Passive;
                }
                else if (item.Kind == ItemKind.AbilityOrb)
                {
                    kind = HudIconKind.AbilityOrb;
                }
                else if (item.Kind == ItemKind.SupportOrb)
                {
                    kind = HudIconKind.SupportOrb;
                }

                return new HudIconPayload(kind, "stash", true, null, item.Name, item);
            }

            public HudIconPayload EquippedPassivePayload(ICharacterTemplate partyMember, IItemTemplate passiveOrb)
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
                    partyMember);
            }

            public HudIconPayload LinkedSupportPayload(
                ICharacterTemplate partyMember,
                IItemTemplate abilityOrb,
                IItemTemplate supportOrb)
            {
                return new HudIconPayload(
                    HudIconKind.SupportOrb,
                    "assigned",
                    false,
                    null,
                    supportOrb.Name,
                    supportOrb,
                    null,
                    abilityOrb,
                    partyMember);
            }

            public HudDropTarget EmptySupportTarget(ICharacterTemplate partyMember, IItemTemplate abilityOrb, int slotIndex)
            {
                return new HudDropTarget(
                    "support-orb",
                    true,
                    partyMember,
                    abilityOrb,
                    EquipmentSlot.Weapon,
                    false,
                    ActionButtonKinds.SupportOrbOnly,
                    slotIndex);
            }

            public HudDropTarget OccupiedSupportTarget(ICharacterTemplate partyMember, IItemTemplate abilityOrb, int slotIndex)
            {
                return new HudDropTarget(
                    "support-orb",
                    false,
                    partyMember,
                    abilityOrb,
                    EquipmentSlot.Weapon,
                    false,
                    ActionButtonKinds.SupportOrbOnly,
                    slotIndex);
            }

            public HudDropTarget EmptyAbilityTarget(ICharacterTemplate partyMember, int slotIndex)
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

            public HudDropTarget PassiveTarget(ICharacterTemplate partyMember, int slotIndex, bool isEmpty)
            {
                return new HudDropTarget(
                    "passive",
                    isEmpty,
                    partyMember,
                    null,
                    EquipmentSlot.Weapon,
                    false,
                    ActionButtonKinds.PassiveOrbOnly,
                    slotIndex);
            }

            public HudDropTarget EquipmentTarget(ICharacterTemplate partyMember, EquipmentSlot slot, bool isEmpty)
            {
                return new HudDropTarget(
                    "equipment",
                    isEmpty,
                    partyMember,
                    null,
                    slot,
                    false,
                    ActionButtonKinds.EquipmentOnly);
            }

            private GameSession Session { get; set; }

            private static LoadoutDropFixture CreateEmpty()
            {
                var catalog = new GameCatalog();
                PartyModel party = PartyModel.CreateStartingParty(catalog);
                var view = new PartyLoadoutView(new VisualElement(), null, null, null);
                view.Show(catalog, party);
                return new LoadoutDropFixture(catalog, party, view);
            }

            private static ICharacterTemplate ResolveAlden(GameCatalog catalog, PartyModel party)
            {
                ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
                for (int i = 0; i < party.PartyMembers.Count; i++)
                {
                    if (party.PartyMembers[i] != null && party.PartyMembers[i].Id == alden.Id)
                    {
                        return party.PartyMembers[i];
                    }
                }

                return party.PartyMembers.Count > 0 ? party.PartyMembers[0] : alden;
            }

            private bool SessionTakeAndEquip(IItemTemplate abilityOrb)
            {
                if (this.Session == null)
                {
                    return false;
                }

                CompatibilityResult taken = this.Session.TryTakeFromStash(abilityOrb);
                if (!taken.IsCompatible)
                {
                    return false;
                }

                return this.Party.TryEquipAbilityOrb(this.Alden, abilityOrb).IsCompatible;
            }
        }
    }
}
