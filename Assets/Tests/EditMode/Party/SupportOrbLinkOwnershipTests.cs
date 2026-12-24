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
    public class SupportOrbLinkOwnershipTests
    {
        [Test]
        public void GivenEquippedAbilityOrbWithLinkedSupportOrbs_WhenUnequipped_ThenThoseSupportOrbsStayLinked()
        {
            // Given
            SupportLinkFixture fixture = SupportLinkFixture.CreateEquippedFireballWithSupports();

            // When
            CompatibilityResult unequipped = fixture.Party.TryUnequipAbilityOrb(fixture.Alden, fixture.Fireball);

            // Then
            Assert.IsTrue(unequipped.IsCompatible, unequipped.Reason);
            Assert.IsTrue(fixture.Party.ContainsInInventory(fixture.Fireball));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.IncreasedArea));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.Burning));
            CollectionAssert.AreEqual(
                new[] { fixture.IncreasedArea.Id, fixture.Burning.Id },
                fixture.LinkedSupportIds(fixture.Fireball));
            Assert.IsTrue(fixture.Party.HasItem(fixture.IncreasedArea));
            Assert.IsTrue(fixture.Party.HasItem(fixture.Burning));

            CompatibilityResult reequipped = fixture.Party.TryEquipAbilityOrb(fixture.Alden, fixture.Fireball);
            Assert.IsTrue(reequipped.IsCompatible, reequipped.Reason);
            Assert.AreEqual(2, fixture.Party.CharacterOrbs(fixture.Alden).FindAbility(fixture.Fireball).SupportOrbs.Count);
        }

        [Test]
        public void GivenEquippedAbilityOrbWithLinkedSupportOrbs_WhenMovedToAnotherActionSlot_ThenThoseSupportOrbsStayLinked()
        {
            // Given
            SupportLinkFixture fixture = SupportLinkFixture.CreateEquippedFireballWithSupports();
            fixture.Party.TryAddItem(fixture.FrostNova);
            Assert.IsTrue(fixture.Party.TryEquipAbilityOrb(fixture.Alden, fixture.FrostNova).IsCompatible);
            PartyLoadoutView view = fixture.CreateView();

            // When
            view.ApplyDrop(
                fixture.EquippedAbilityOrbPayload(fixture.Alden, fixture.Fireball),
                fixture.OccupiedAbilityOrbTarget(fixture.Alden, fixture.FrostNova));

            // Then
            CharacterLoadout loadout = fixture.Party.CharacterOrbs(fixture.Alden);
            Assert.AreEqual(fixture.FrostNova.Id, loadout.AbilityOrbs[0].AbilityOrb.Id);
            Assert.AreEqual(fixture.Fireball.Id, loadout.AbilityOrbs[1].AbilityOrb.Id);
            CollectionAssert.AreEqual(
                new[] { fixture.IncreasedArea.Id, fixture.Burning.Id },
                fixture.LinkedSupportIds(fixture.Fireball));
            Assert.AreEqual(2, loadout.FindAbility(fixture.Fireball).SupportOrbs.Count);
            Assert.AreEqual(0, loadout.FindAbility(fixture.FrostNova).SupportOrbs.Count);
        }

        [Test]
        public void GivenEquippedAbilityOrb_WhenSupportOrbIsLinkedOrUnlinked_ThenTheSupportContainerUpdates()
        {
            // Given
            SupportLinkFixture fixture = SupportLinkFixture.CreateEmptyParty();
            fixture.Party.TryAddItem(fixture.Fireball);
            fixture.Party.TryAddItem(fixture.IncreasedArea);
            Assert.IsTrue(fixture.Party.TryEquipAbilityOrb(fixture.Alden, fixture.Fireball).IsCompatible);

            // When
            CompatibilityResult linked = fixture.Party.TryLinkSupport(fixture.Alden, fixture.Fireball, fixture.IncreasedArea);

            // Then
            Assert.IsTrue(linked.IsCompatible, linked.Reason);
            CollectionAssert.AreEqual(new[] { fixture.IncreasedArea.Id }, fixture.LinkedSupportIds(fixture.Fireball));
            Assert.AreEqual(1, fixture.Party.CharacterOrbs(fixture.Alden).FindAbility(fixture.Fireball).SupportOrbs.Count);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.IncreasedArea));

            // When
            CompatibilityResult unlinked = fixture.Party.TryUnlinkSupport(fixture.Alden, fixture.Fireball, fixture.IncreasedArea);

            // Then
            Assert.IsTrue(unlinked.IsCompatible, unlinked.Reason);
            Assert.AreEqual(0, fixture.LinkedSupportIds(fixture.Fireball).Length);
            Assert.AreEqual(0, fixture.Party.CharacterOrbs(fixture.Alden).FindAbility(fixture.Fireball).SupportOrbs.Count);
            Assert.IsTrue(fixture.Party.ContainsInInventory(fixture.IncreasedArea));
        }

        [Test]
        public void GivenUnequippedAbilityOrb_WhenSupportLinksAreChanged_ThenTheLinksStayUnchanged()
        {
            // Given
            SupportLinkFixture fixture = SupportLinkFixture.CreateEquippedFireballWithSupports();
            Assert.IsTrue(fixture.Party.TryUnequipAbilityOrb(fixture.Alden, fixture.Fireball).IsCompatible);
            fixture.Party.TryAddItem(fixture.Multicast);

            // When
            CompatibilityResult linked = fixture.Party.TryLinkSupport(fixture.Alden, fixture.Fireball, fixture.Multicast);
            CompatibilityResult unlinked = fixture.Party.TryUnlinkSupport(fixture.Alden, fixture.Fireball, fixture.IncreasedArea);

            // Then
            Assert.IsFalse(linked.IsCompatible);
            Assert.IsFalse(unlinked.IsCompatible);
            CollectionAssert.AreEqual(
                new[] { fixture.IncreasedArea.Id, fixture.Burning.Id },
                fixture.LinkedSupportIds(fixture.Fireball));
            Assert.IsTrue(fixture.Party.ContainsInInventory(fixture.Multicast));
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.IncreasedArea));
        }

        [Test]
        public void GivenEquippedAbilityOrbWithLinkedSupportOrbs_WhenMovedToAnotherCharacter_ThenThoseSupportOrbsStayLinked()
        {
            // Given
            SupportLinkFixture fixture = SupportLinkFixture.CreateEquippedFireballWithSupports();
            // When
            CompatibilityResult unequipped = fixture.Party.TryUnequipAbilityOrb(fixture.Alden, fixture.Fireball);
            CompatibilityResult equipped = fixture.Party.TryEquipAbilityOrb(fixture.Nyx, fixture.Fireball);

            // Then
            Assert.IsTrue(unequipped.IsCompatible, unequipped.Reason);
            Assert.IsTrue(equipped.IsCompatible, equipped.Reason);
            Assert.IsNull(fixture.Party.CharacterOrbs(fixture.Alden).FindAbility(fixture.Fireball));
            Assert.IsNotNull(fixture.Party.CharacterOrbs(fixture.Nyx).FindAbility(fixture.Fireball));
            CollectionAssert.AreEqual(
                new[] { fixture.IncreasedArea.Id, fixture.Burning.Id },
                fixture.LinkedSupportIds(fixture.Fireball));
            Assert.AreEqual(2, fixture.Party.CharacterOrbs(fixture.Nyx).FindAbility(fixture.Fireball).SupportOrbs.Count);
        }

        private sealed class SupportLinkFixture
        {
            private SupportLinkFixture(GameCatalog catalog, PartyModel party)
            {
                this.Catalog = catalog;
                this.Party = party;
                this.Alden = CatalogFind.Character(catalog, "alden");
                this.Nyx = CatalogFind.Character(catalog, "nyx");
                this.Fireball = CatalogFind.Item(catalog, "orb_fireball");
                this.FrostNova = CatalogFind.Item(catalog, "orb_frost_nova");
                this.IncreasedArea = CatalogFind.Item(catalog, "support_increased_area");
                this.Burning = CatalogFind.Item(catalog, "support_burning");
                this.Multicast = CatalogFind.Item(catalog, "support_multicast");
            }

            public GameCatalog Catalog { get; }

            public PartyModel Party { get; }

            public ICharacterTemplate Alden { get; }

            public ICharacterTemplate Nyx { get; }

            public IItemTemplate Fireball { get; }

            public IItemTemplate FrostNova { get; }

            public IItemTemplate IncreasedArea { get; }

            public IItemTemplate Burning { get; }

            public IItemTemplate Multicast { get; }

            public static SupportLinkFixture CreateEmptyParty()
            {
                var catalog = new GameCatalog();
                return new SupportLinkFixture(catalog, PartyModel.CreateStartingParty(catalog));
            }

            public static SupportLinkFixture CreateEquippedFireballWithSupports()
            {
                SupportLinkFixture fixture = CreateEmptyParty();
                fixture.Party.TryAddItem(fixture.Fireball);
                fixture.Party.TryAddItem(fixture.IncreasedArea);
                fixture.Party.TryAddItem(fixture.Burning);
                Assert.IsTrue(fixture.Party.TryEquipAbilityOrb(fixture.Alden, fixture.Fireball).IsCompatible);
                Assert.IsTrue(fixture.Party.TryLinkSupport(fixture.Alden, fixture.Fireball, fixture.IncreasedArea).IsCompatible);
                Assert.IsTrue(fixture.Party.TryLinkSupport(fixture.Alden, fixture.Fireball, fixture.Burning).IsCompatible);
                return fixture;
            }

            public PartyLoadoutView CreateView()
            {
                var view = new PartyLoadoutView(new VisualElement(), null, null, null);
                view.Show(this.Catalog, this.Party);
                return view;
            }

            public HudIconPayload EquippedAbilityOrbPayload(ICharacterTemplate partyMember, IItemTemplate abilityOrb)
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

            public HudDropTarget OccupiedAbilityOrbTarget(ICharacterTemplate partyMember, IItemTemplate occupant)
            {
                return new HudDropTarget("ability-orb", false, partyMember, occupant);
            }

            public string[] LinkedSupportIds(IItemTemplate abilityOrb)
            {
                var ids = new System.Collections.Generic.List<string>();
                foreach (IItemTemplate support in this.Party.LinkedSupportOrbs(abilityOrb))
                {
                    ids.Add(support.Id);
                }

                return ids.ToArray();
            }
        }
    }
}
