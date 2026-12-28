using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Presentation.ActionSlots;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class AbilityLibraryActionBarTests
    {
        [Test]
        public void GivenCharacterWithAttackDefendAndEquippedAbilityOrbs_WhenAbilityLibraryIsShown_ThenThoseAbilitiesAppearInThatOrder()
        {
            // Given
            AbilityLibraryFixture fixture = AbilityLibraryFixture.CreateWithAbilityOrbsInFirstAndFourthSlots();

            // When
            fixture.View.Refresh();
            List<string> libraryNames = fixture.LibraryAbilityNames();

            // Then
            Assert.AreEqual(4, libraryNames.Count);
            Assert.AreEqual("Attack", libraryNames[0]);
            Assert.AreEqual("Defend", libraryNames[1]);
            Assert.AreEqual(fixture.Fireball.GrantedAbility.Name, libraryNames[2]);
            Assert.AreEqual(fixture.FrostNova.GrantedAbility.Name, libraryNames[3]);
        }

        [Test]
        public void GivenEmptyAbilityOrbActionSlot_WhenAbilityLibraryIsShown_ThenThatEmptyActionSlotDoesNotAppear()
        {
            // Given
            AbilityLibraryFixture fixture = AbilityLibraryFixture.CreateWithAbilityOrbsInFirstAndFourthSlots();

            // When
            fixture.View.Refresh();
            List<string> libraryNames = fixture.LibraryAbilityNames();

            // Then
            Assert.AreEqual(4, libraryNames.Count);
            Assert.IsFalse(libraryNames.Contains(string.Empty));
            Assert.AreEqual(fixture.Fireball.GrantedAbility.Name, libraryNames[2]);
            Assert.AreEqual(fixture.FrostNova.GrantedAbility.Name, libraryNames[3]);
        }

        [Test]
        public void GivenAbilityInAbilityLibrary_WhenDraggedOntoActionBar_ThenShortcutAppearsAndAbilityStaysInLibrary()
        {
            // Given
            AbilityLibraryFixture fixture = AbilityLibraryFixture.CreateWithAbilityOrbsInFirstAndFourthSlots();
            IAbilityTemplate fireballAbility = fixture.Fireball.GrantedAbility;
            var payload = new HudIconPayload(
                HudIconKind.Ability,
                "ability-library",
                false,
                null,
                fireballAbility.Name,
                null,
                fireballAbility,
                null,
                fixture.Character);
            var target = new HudDropTarget(
                "action-bar",
                true,
                fixture.Character,
                null,
                EquipmentSlot.Weapon,
                false,
                ActionButtonKinds.ActionBarKinds);

            // When
            fixture.View.ApplyDrop(payload, target);
            fixture.View.Refresh();

            // Then
            Assert.IsTrue(fixture.ContainsActionBarAbility(fireballAbility));
            CollectionAssert.Contains(fixture.LibraryAbilityNames(), fireballAbility.Name);
        }

        [Test]
        public void GivenActionBarShortcut_WhenThatAbilityIsLost_ThenTheShortcutClears()
        {
            // Given
            AbilityLibraryFixture fixture = AbilityLibraryFixture.CreateWithAbilityOrbsInFirstAndFourthSlots();
            IAbilityTemplate fireballAbility = fixture.Fireball.GrantedAbility;
            Assert.IsTrue(fixture.ContainsActionBarAbility(fireballAbility));

            // When
            Assert.IsTrue(fixture.Party.TryUnequipAbilityOrb(fixture.Character, fixture.Fireball).IsCompatible);

            // Then
            Assert.IsFalse(fixture.ContainsActionBarAbility(fireballAbility));
            CollectionAssert.DoesNotContain(fixture.LibraryAbilityNamesAfterRefresh(), fireballAbility.Name);
            Assert.IsTrue(fixture.ContainsActionBarAbility(fixture.Catalog.AttackAbility));
            Assert.IsTrue(fixture.ContainsActionBarAbility(fixture.Catalog.DefendAbility));
        }

        private sealed class AbilityLibraryFixture
        {
            private readonly VisualElement abilitySlots;

            private AbilityLibraryFixture(
                GameCatalog catalog,
                PartyModel party,
                PartyLoadoutView view,
                VisualElement abilitySlots,
                ICharacterTemplate character,
                IItemTemplate fireball,
                IItemTemplate frostNova)
            {
                this.Catalog = catalog;
                this.Party = party;
                this.View = view;
                this.abilitySlots = abilitySlots;
                this.Character = character;
                this.Fireball = fireball;
                this.FrostNova = frostNova;
            }

            public GameCatalog Catalog { get; }

            public PartyModel Party { get; }

            public PartyLoadoutView View { get; }

            public ICharacterTemplate Character { get; }

            public IItemTemplate Fireball { get; }

            public IItemTemplate FrostNova { get; }

            public static AbilityLibraryFixture CreateWithAbilityOrbsInFirstAndFourthSlots()
            {
                var catalog = new GameCatalog();
                PartyModel party = PartyModel.CreateStartingParty(catalog);
                ICharacterTemplate character = party.PartyMembers[0];
                IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
                IItemTemplate frostNova = CatalogFind.Item(catalog, "orb_frost_nova");
                party.TryAddItem(fireball);
                party.TryAddItem(frostNova);
                Assert.IsTrue(party.TryEquipAbilityOrbAt(character, fireball, 0).IsCompatible);
                Assert.IsTrue(party.TryEquipAbilityOrbAt(character, frostNova, 3).IsCompatible);

                var root = new VisualElement();
                var abilitySlots = new VisualElement { name = "build-ability-slots" };
                root.Add(abilitySlots);
                var view = new PartyLoadoutView(root, null, null, null);
                view.Show(catalog, party);
                return new AbilityLibraryFixture(catalog, party, view, abilitySlots, character, fireball, frostNova);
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

            public bool ContainsActionBarAbility(IAbilityTemplate ability)
            {
                IReadOnlyList<IAbilityTemplate> shortcuts = this.Party.ActionBarAbilities(this.Character);
                for (int i = 0; i < shortcuts.Count; i++)
                {
                    if (shortcuts[i] != null && shortcuts[i].Id == ability.Id)
                    {
                        return true;
                    }
                }

                return false;
            }
        }
    }
}
