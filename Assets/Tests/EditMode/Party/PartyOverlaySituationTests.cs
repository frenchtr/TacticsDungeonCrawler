using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Presentation.ActionSlots;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEditor;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class PartyOverlaySituationTests
    {
        [Test]
        public void GivenOutsetParty_WhenOverlayIsShown_ThenRemainingCharactersCurrentHealthAndManaLoadoutLockedInventoryAndCloseAreVisible()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.OutsetParty();

            // When
            fixture.View.Refresh();

            // Then
            Assert.Greater(fixture.Party.PartyMembers.Count, 0);
            Assert.AreEqual(fixture.Party.PartyMembers.Count, fixture.PartyMemberRow.childCount);
            fixture.AssertRemainingCharacterShowsHealthAndMana(0);
            Assert.IsTrue(fixture.LoadoutLockedVisible());
            Assert.AreEqual("Loadout locked", fixture.LoadoutLockedLabel.text);
            Assert.AreEqual(DisplayStyle.Flex, fixture.InventoryColumn.style.display.value);
            Assert.IsNotNull(fixture.HudRoot.Q<Button>("build-close"));
        }

        [Test]
        public void GivenOutsetParty_WhenPlayerTriesLoadoutOrInventoryOutfitChange_ThenTheChangeDoesNotHappen()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.OutsetPartyWithHammerAndPotion();
            IItemTemplate equipped = fixture.Party.EquippedItem(fixture.PartyMember, EquipmentSlot.Weapon);
            Assert.IsNotNull(equipped);

            // When
            fixture.View.PerformDefault(fixture.EquippedWeaponPayload(equipped));
            fixture.View.ApplyDrop(fixture.EquippedWeaponPayload(equipped), fixture.InventoryTarget());
            fixture.View.PerformDefault(fixture.InventoryEquipmentPayload(equipped));

            // Then
            Assert.AreEqual(equipped.Id, fixture.Party.EquippedItem(fixture.PartyMember, EquipmentSlot.Weapon).Id);
            Assert.IsFalse(fixture.Party.ContainsInInventory(equipped));
        }

        [Test]
        public void GivenOutsetParty_WhenRemainingCharactersAreShown_ThenEachRemainingCharacterShowsCurrentHealthAndCurrentMana()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.OutsetParty();

            // When
            fixture.View.Refresh();

            // Then
            for (int i = 0; i < fixture.Party.PartyMembers.Count; i++)
            {
                fixture.AssertRemainingCharacterShowsHealthAndMana(i);
            }
        }

        [Test]
        public void GivenOutsetPartyAfterTownRestore_WhenCurrentHealthAndManaAreShown_ThenThoseValuesMatchTheRestoredPools()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.OutsetParty();
            EvaluatedLoadout build = fixture.Party.Evaluate(fixture.PartyMember);

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(build.MaxHealth, fixture.Session.OutfitHealth(fixture.PartyMember));
            Assert.AreEqual(build.MaxMana, fixture.Session.OutfitMana(fixture.PartyMember));
            Assert.AreEqual(build.MaxHealth + " / " + build.MaxHealth, fixture.RemainingHealthText(0));
            if (build.MaxMana > 0)
            {
                Assert.AreEqual(build.MaxMana + " / " + build.MaxMana, fixture.RemainingManaText(0));
            }
        }

        [Test]
        public void GivenLaterDoorBeatAfterSkirmish_WhenPartyIsOpen_ThenCurrentHealthAndManaMatchCarriedAdventureValuesRatherThanLoadoutMaxima()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.LaterDoorBeatWithCarriedShortage();
            EvaluatedLoadout build = fixture.Party.Evaluate(fixture.PartyMember);
            int carriedHealth = fixture.Session.OutfitHealth(fixture.PartyMember);
            int carriedMana = fixture.Session.OutfitMana(fixture.PartyMember);

            // When
            fixture.View.Show(fixture.Catalog, fixture.Party, fixture.Session);
            fixture.View.Refresh();

            // Then
            Assert.IsTrue(fixture.Session.IsAtOutset);
            Assert.Less(carriedHealth, build.MaxHealth);
            Assert.AreEqual(carriedHealth + " / " + build.MaxHealth, fixture.RemainingHealthText(0));
            Assert.AreEqual(carriedHealth + " / " + build.MaxHealth, fixture.PaperdollHealthText());
            if (build.MaxMana > 0)
            {
                Assert.Less(carriedMana, build.MaxMana);
                Assert.AreEqual(carriedMana + " / " + build.MaxMana, fixture.RemainingManaText(0));
                Assert.AreEqual(carriedMana + " / " + build.MaxMana, fixture.PaperdollManaText());
            }
        }

        [Test]
        public void GivenOutsetParty_WhenPlayerSelectsACharacter_ThenPaperdollInventoryAndAbilityLibraryAreShown()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.OutsetParty();
            ICharacterTemplate other = fixture.Party.PartyMembers[1];

            // When
            fixture.View.SelectPartyMember(other);

            // Then
            Assert.AreEqual(other.Id, fixture.View.SelectedPartyMember.Id);
            Assert.IsNotNull(fixture.PartyBuild.Q("build-paperdoll"));
            Assert.IsNotNull(fixture.InventoryColumn);
            Assert.IsNotNull(fixture.PartyBuild.Q("build-ability-slots"));
            Assert.AreEqual(other.DisplayName, fixture.PartyBuild.Q<Label>("build-partyMember-name").text);
        }

        [Test]
        public void GivenOutsetParty_WhenPlayerSearchesFiltersSortsOrInspectsInventory_ThenBrowseStillWorks()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.OutsetPartyWithHammerAndPotion();
            TextField search = fixture.HudRoot.Q<TextField>("build-inventory-search");
            Assert.IsNotNull(search);

            // When
            search.value = "potion";
            fixture.View.ChooseInventorySort(ContainerSortKey.Name, ContainerSortDirection.Ascending);
            fixture.View.ClickInventoryKindChip(ItemKindChip.Consumables);
            fixture.View.Refresh();
            IReadOnlyList<HudMenuAction> menu = fixture.View.MenuFor(
                fixture.InventoryConsumablePayload(fixture.Potion, fixture.PotionSlot()));

            // Then
            Assert.AreEqual("potion", search.value);
            Assert.AreEqual(ItemKindChip.Consumables, fixture.View.InventoryKindChip);
            CollectionAssert.Contains(fixture.MenuLabels(menu), "Use");
            Assert.IsTrue(fixture.Party.ContainsInInventory(fixture.Potion));
        }

        [Test]
        public void GivenOutsetParty_WhenPlayerTriesToRearrangeInventory_ThenInventoryStaysUnchanged()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.OutsetPartyWithHammerAndPotion();
            int fromSlot = fixture.PotionSlot();
            int toSlot = fixture.FirstEmptyInventorySlot();
            Assert.GreaterOrEqual(fromSlot, 0);
            Assert.GreaterOrEqual(toSlot, 0);
            IItemTemplate before = fixture.Party.Inventory.TemplateAt(fromSlot);

            // When
            fixture.View.ApplyDrop(
                fixture.InventoryConsumablePayload(fixture.Potion, fromSlot),
                fixture.EmptyInventoryTarget(toSlot));

            // Then
            Assert.AreEqual(before.Id, fixture.Party.Inventory.TemplateAt(fromSlot).Id);
            Assert.IsNull(fixture.Party.Inventory.ItemAt(toSlot));
        }

        [Test]
        public void GivenOutsetParty_WhenPlayerTriesToUseAConsumable_ThenTheConsumableStaysInTheInventory()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.OutsetPartyWithHammerAndPotion();
            int potionsBefore = fixture.Party.AvailableCount(fixture.Potion);
            fixture.Party.RecordCarriedHealth(fixture.PartyMember, fixture.Party.Evaluate(fixture.PartyMember).MaxHealth - 4);
            fixture.View.Show(fixture.Catalog, fixture.Party, fixture.Session);

            // When
            fixture.View.PerformDefault(fixture.InventoryConsumablePayload(fixture.Potion, fixture.PotionSlot()));

            // Then
            Assert.AreEqual(potionsBefore, fixture.Party.AvailableCount(fixture.Potion));
        }

        [Test]
        public void GivenOutsetParty_WhenPlayerTriesToDropAnInventoryItem_ThenTheItemStaysInTheInventory()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.OutsetPartyWithHammerAndPotion();
            int potionsBefore = fixture.Party.AvailableCount(fixture.Potion);
            IReadOnlyList<HudMenuAction> menu = fixture.View.MenuFor(
                fixture.InventoryConsumablePayload(fixture.Potion, fixture.PotionSlot()));

            // When
            foreach (HudMenuAction action in menu)
            {
                if (action.Label == "Drop")
                {
                    action.Invoke();
                }
            }

            // Then
            CollectionAssert.DoesNotContain(fixture.MenuLabels(menu), "Drop");
            Assert.AreEqual(potionsBefore, fixture.Party.AvailableCount(fixture.Potion));
        }

        [Test]
        public void GivenOutsetParty_WhenOverlayIsShown_ThenLoadoutLockedIsVisible()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.OutsetParty();

            // When
            fixture.View.Refresh();

            // Then
            Assert.IsTrue(fixture.LoadoutLockedVisible());
            Assert.AreEqual("Loadout locked", fixture.LoadoutLockedLabel.text);
        }

        [Test]
        public void GivenLaterDoorBeatAfterCampsiteContinue_WhenPartyIsOpen_ThenOutsetReviewOnlyRulesStillApply()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.LaterDoorBeatAfterCampsite();
            IItemTemplate equipped = fixture.Party.EquippedItem(fixture.PartyMember, EquipmentSlot.Weapon);
            Assert.IsTrue(fixture.Session.IsAtOutset);
            Assert.IsNotNull(equipped);

            // When
            fixture.View.ApplyDrop(fixture.EquippedWeaponPayload(equipped), fixture.InventoryTarget());

            // Then
            Assert.IsTrue(fixture.LoadoutLockedVisible());
            Assert.AreEqual(equipped.Id, fixture.Party.EquippedItem(fixture.PartyMember, EquipmentSlot.Weapon).Id);
            Assert.AreEqual(DisplayStyle.None, fixture.StashColumn.style.display.value);
        }

        [Test]
        public void GivenCampsiteParty_WhenOverlayIsShown_ThenLoadoutLockedIsNotShown()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.CampsiteParty();

            // When
            fixture.View.Refresh();

            // Then
            Assert.IsTrue(fixture.Session.IsAtCampsite);
            Assert.IsFalse(fixture.LoadoutLockedVisible());
        }

        [Test]
        public void GivenCampsite_WhenPlayerChangesLoadout_ThenTheLoadoutUpdates()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.CampsiteParty();
            IItemTemplate equipped = fixture.Party.EquippedItem(fixture.PartyMember, EquipmentSlot.Weapon);
            Assert.IsNotNull(equipped);

            // When
            fixture.View.ApplyDrop(fixture.EquippedWeaponPayload(equipped), fixture.InventoryTarget());

            // Then
            Assert.IsNull(fixture.Party.EquippedItem(fixture.PartyMember, EquipmentSlot.Weapon));
            Assert.IsTrue(fixture.Party.ContainsInInventory(equipped));
        }

        [Test]
        public void GivenCampsiteParty_WhenBagsAreShown_ThenStashIsNotShownAndPartyMembershipStaysUnchanged()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.CampsiteParty();
            int memberCount = fixture.Party.PartyMembers.Count;
            string[] ids = fixture.PartyMemberIds();

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(DisplayStyle.None, fixture.StashColumn.style.display.value);
            Assert.AreEqual(memberCount, fixture.Party.PartyMembers.Count);
            CollectionAssert.AreEqual(ids, fixture.PartyMemberIds());
        }

        [Test]
        public void GivenCombatParty_WhenOverlayIsShown_ThenLoadoutLockedIsVisible()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.CombatParty();

            // When
            fixture.View.Refresh();

            // Then
            Assert.IsTrue(fixture.Session.IsCombatEncounterInProgress);
            Assert.IsTrue(fixture.LoadoutLockedVisible());
        }

        [Test]
        public void GivenCombatParty_WhenPlayerTriesToChangeLoadout_ThenCombatLoadoutLockStillPreventsTheChange()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.CombatParty();
            IItemTemplate equipped = fixture.Party.EquippedItem(fixture.PartyMember, EquipmentSlot.Weapon);
            Assert.IsNotNull(equipped);

            // When
            fixture.View.ApplyDrop(fixture.EquippedWeaponPayload(equipped), fixture.InventoryTarget());

            // Then
            Assert.AreEqual(equipped.Id, fixture.Party.EquippedItem(fixture.PartyMember, EquipmentSlot.Weapon).Id);
        }

        [Test]
        public void GivenPartyOnTheAdventure_WhenBagsAreShown_ThenTheStashIsNotShown()
        {
            // Given
            PartyOverlaySituationFixture outset = PartyOverlaySituationFixture.OutsetParty();
            PartyOverlaySituationFixture campsite = PartyOverlaySituationFixture.CampsiteParty();
            PartyOverlaySituationFixture combat = PartyOverlaySituationFixture.CombatParty();

            // When
            outset.View.Refresh();
            campsite.View.Refresh();
            combat.View.Refresh();

            // Then
            Assert.AreEqual(DisplayStyle.None, outset.StashColumn.style.display.value);
            Assert.AreEqual(DisplayStyle.None, campsite.StashColumn.style.display.value);
            Assert.AreEqual(DisplayStyle.None, combat.StashColumn.style.display.value);
        }

        [Test]
        public void GivenCampsiteParty_WhenRemainingCharactersAreShown_ThenEachRemainingCharacterShowsCurrentHealthAndCurrentMana()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.CampsiteParty();

            // When
            fixture.View.Refresh();

            // Then
            for (int i = 0; i < fixture.Party.PartyMembers.Count; i++)
            {
                fixture.AssertRemainingCharacterShowsHealthAndMana(i);
            }
        }

        [Test]
        public void GivenCombatParty_WhenRemainingCharactersAreShown_ThenCurrentHealthAndManaMatchTheEncounterSnapshot()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.CombatParty();
            CombatEncounterSnapshot snapshot = fixture.Session.Adventure.CurrentCombat.EncounterSnapshot();

            // When
            fixture.View.Refresh();

            // Then
            CharacterSnapshot combatCharacter = null;
            for (int i = 0; i < snapshot.Characters.Count; i++)
            {
                CharacterSnapshot candidate = snapshot.Characters[i];
                if (candidate != null && candidate.TemplateId == fixture.PartyMember.Id)
                {
                    combatCharacter = candidate;
                    break;
                }
            }

            Assert.IsNotNull(combatCharacter);
            Assert.AreEqual(combatCharacter.Health + " / " + combatCharacter.MaxHealth, fixture.RemainingHealthText(0));
            if (combatCharacter.MaxMana > 0)
            {
                Assert.AreEqual(combatCharacter.Mana + " / " + combatCharacter.MaxMana, fixture.RemainingManaText(0));
            }
        }

        [Test]
        public void GivenKilledCharacter_WhenPartyOpensLaterOnTheAdventure_ThenThatCharacterDoesNotAppearAmongRemainingCharacters()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.OutsetParty();
            ICharacterTemplate killed = fixture.Party.PartyMembers[1];
            fixture.Party.RecordCarriedHealth(killed, 0);
            fixture.Party.RemoveKilledMembers();
            fixture.View.Show(fixture.Catalog, fixture.Party, fixture.Session);

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(fixture.Party.PartyMembers.Count, fixture.PartyMemberRow.childCount);
            CollectionAssert.DoesNotContain(fixture.RemainingCharacterNames(), killed.DisplayName);
        }

        [Test]
        public void GivenZeroMaximumMana_WhenOutsetPartyShowsRemainingCharacters_ThenManaStaysHidden()
        {
            // Given
            PartyOverlaySituationFixture fixture = PartyOverlaySituationFixture.OutsetPartyWithZeroMaximumMana();

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(0, fixture.Party.Evaluate(fixture.PartyMember).MaxMana);
            Assert.IsNull(fixture.RemainingManaLabel(0));
        }

        private sealed class PartyOverlaySituationFixture
        {
            public GameCatalog Catalog { get; }
            public GameSession Session { get; }
            public PartyLoadoutView View { get; }
            public VisualElement HudRoot { get; }
            public VisualElement PartyBuild { get; }
            public ICharacterTemplate PartyMember { get; }
            public IItemTemplate Hammer { get; }
            public IItemTemplate Potion { get; }
            public PartyModel Party => this.Session.Party;
            public VisualElement PartyMemberRow => this.PartyBuild.Q("build-partyMember-row");
            public VisualElement InventoryColumn => this.PartyBuild.Q("build-inventory-column");
            public VisualElement StashColumn => this.PartyBuild.Q("build-stash-column");
            public Label LoadoutLockedLabel => this.PartyBuild.Q<Label>("build-loadout-locked");

            private PartyOverlaySituationFixture(
                GameCatalog catalog,
                GameSession session,
                PartyLoadoutView view,
                VisualElement hudRoot,
                VisualElement partyBuild,
                ICharacterTemplate partyMember,
                IItemTemplate hammer,
                IItemTemplate potion)
            {
                this.Catalog = catalog;
                this.Session = session;
                this.View = view;
                this.HudRoot = hudRoot;
                this.PartyBuild = partyBuild;
                this.PartyMember = partyMember;
                this.Hammer = hammer;
                this.Potion = potion;
            }

            public static PartyOverlaySituationFixture OutsetParty()
            {
                return CreateEmbarked(false, false);
            }

            public static PartyOverlaySituationFixture OutsetPartyWithHammerAndPotion()
            {
                return CreateEmbarked(true, false);
            }

            public static PartyOverlaySituationFixture OutsetPartyWithZeroMaximumMana()
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                session.Party.ApplyMaximumManaChange(partyMember, 0);
                session.Embark();
                Assert.IsTrue(session.IsAtOutset);
                return Bind(catalog, session, partyMember, null, null, false);
            }

            public static PartyOverlaySituationFixture LaterDoorBeatWithCarriedShortage()
            {
                PartyOverlaySituationFixture fixture = CreateEmbarked(true, false);
                fixture.Session.ChooseDoor(FirstDoor(fixture.Session, AdventureStopKind.Skirmish));
                Character combatMember = FindCombatMember(fixture.Session.Adventure.CurrentCombat, fixture.PartyMember);
                combatMember.SetHealth(4);
                if (combatMember.MaxMana > 3)
                {
                    combatMember.SetMana(3);
                }

                fixture.Session.CompleteCombatEncounter(true);
                fixture.Session.ContinueAfterOutfit();
                Assert.IsTrue(fixture.Session.IsAtOutset);
                return fixture;
            }

            public static PartyOverlaySituationFixture LaterDoorBeatAfterCampsite()
            {
                GameCatalog catalog = new GameCatalog();
                GameSession session = CreateSessionOfferingCampsite(catalog);
                EquipHammerAndPotion(session, out ICharacterTemplate partyMember, out IItemTemplate hammer, out IItemTemplate potion);
                session.Embark();
                session.ChooseDoor(FirstDoor(session, AdventureStopKind.Campsite));
                session.ContinueAfterRest();
                Assert.IsTrue(session.Adventure.IsAtOutset);
                return Bind(catalog, session, partyMember, hammer, potion, false);
            }

            public static PartyOverlaySituationFixture CampsiteParty()
            {
                GameCatalog catalog = new GameCatalog();
                GameSession session = CreateSessionOfferingCampsite(catalog);
                EquipHammerAndPotion(session, out ICharacterTemplate partyMember, out IItemTemplate hammer, out IItemTemplate potion);
                session.Embark();
                session.ChooseDoor(FirstDoor(session, AdventureStopKind.Campsite));
                Assert.IsNotNull(session.Adventure.CurrentCampsite);
                return Bind(catalog, session, partyMember, hammer, potion, false);
            }

            public static PartyOverlaySituationFixture CombatParty()
            {
                PartyOverlaySituationFixture fixture = CreateEmbarked(true, false);
                fixture.Session.ChooseDoor(FirstDoor(fixture.Session, AdventureStopKind.Skirmish));
                Assert.IsTrue(fixture.Session.IsCombatEncounterInProgress);
                fixture.View.SetCombatEncounterActive(true);
                fixture.View.SetCombatEncounterSnapshot(fixture.Session.Adventure.CurrentCombat.EncounterSnapshot());
                fixture.View.Show(fixture.Catalog, fixture.Party, fixture.Session);
                return fixture;
            }

            public bool LoadoutLockedVisible()
            {
                Label label = this.LoadoutLockedLabel;
                return label != null
                    && label.style.display != DisplayStyle.None
                    && !string.IsNullOrEmpty(label.text);
            }

            public void AssertRemainingCharacterShowsHealthAndMana(int index)
            {
                ICharacterTemplate partyMember = this.Party.PartyMembers[index];
                EvaluatedLoadout build = this.Party.Evaluate(partyMember);
                Assert.AreEqual(this.Session.OutfitHealth(partyMember) + " / " + build.MaxHealth, this.RemainingHealthText(index));
                if (build.MaxMana > 0)
                {
                    Assert.AreEqual(this.Session.OutfitMana(partyMember) + " / " + build.MaxMana, this.RemainingManaText(index));
                }
            }

            public string RemainingHealthText(int index)
            {
                Label health = this.RemainingHealthLabel(index);
                Assert.IsNotNull(health);
                return health.text;
            }

            public string RemainingManaText(int index)
            {
                Label mana = this.RemainingManaLabel(index);
                Assert.IsNotNull(mana);
                return mana.text;
            }

            public Label RemainingManaLabel(int index)
            {
                return this.PartyMemberRow[index].Q<Label>("build-partyMember-mana");
            }

            public Label RemainingHealthLabel(int index)
            {
                return this.PartyMemberRow[index].Q<Label>("build-partyMember-health");
            }

            public string PaperdollHealthText()
            {
                VisualElement resourceBars = this.PartyBuild.Q("build-resource-bars");
                return resourceBars[0].Q<Label>(className: "build-resource-value").text;
            }

            public string PaperdollManaText()
            {
                VisualElement resourceBars = this.PartyBuild.Q("build-resource-bars");
                return resourceBars[1].Q<Label>(className: "build-resource-value").text;
            }

            public List<string> RemainingCharacterNames()
            {
                var names = new List<string>();
                for (int i = 0; i < this.PartyMemberRow.childCount; i++)
                {
                    Label name = this.PartyMemberRow[i].Q<Label>(className: "build-partyMember-name");
                    if (name != null)
                    {
                        names.Add(name.text);
                    }
                }

                return names;
            }

            public string[] PartyMemberIds()
            {
                var ids = new string[this.Party.PartyMembers.Count];
                for (int i = 0; i < this.Party.PartyMembers.Count; i++)
                {
                    ids[i] = this.Party.PartyMembers[i].Id;
                }

                return ids;
            }

            public int PotionSlot()
            {
                return this.Party.Inventory.FirstMatchingSlot(this.Potion);
            }

            public int FirstEmptyInventorySlot()
            {
                for (int i = 0; i < this.Party.Inventory.SlotCount; i++)
                {
                    if (this.Party.Inventory.ItemAt(i) == null)
                    {
                        return i;
                    }
                }

                return this.Party.Inventory.SlotCount;
            }

            public List<string> MenuLabels(IReadOnlyList<HudMenuAction> actions)
            {
                var labels = new List<string>();
                for (int i = 0; i < actions.Count; i++)
                {
                    labels.Add(actions[i].Label);
                }

                return labels;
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
                    this.PartyMember);
            }

            public HudIconPayload InventoryEquipmentPayload(IItemTemplate weapon)
            {
                return new HudIconPayload(
                    HudIconKind.Equipment,
                    "inventory",
                    true,
                    null,
                    weapon.Name,
                    weapon,
                    null,
                    null,
                    this.PartyMember);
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
                    this.PartyMember);
            }

            public HudIconPayload InventoryConsumablePayload(IItemTemplate consumable, int slotIndex)
            {
                return new HudIconPayload(
                    HudIconKind.Consumable,
                    "inventory",
                    true,
                    null,
                    consumable.Name,
                    consumable,
                    null,
                    null,
                    null,
                    null,
                    false,
                    slotIndex);
            }

            public HudDropTarget InventoryTarget()
            {
                return new HudDropTarget("inventory", true);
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

            private static PartyOverlaySituationFixture CreateEmbarked(bool outfit, bool combatLock)
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                IItemTemplate hammer = null;
                IItemTemplate potion = null;
                if (outfit)
                {
                    EquipHammerAndPotion(session, out partyMember, out hammer, out potion);
                }

                session.Embark();
                Assert.IsTrue(session.Adventure.IsAtOutset);
                return Bind(catalog, session, partyMember, hammer, potion, combatLock);
            }

            private static void EquipHammerAndPotion(
                GameSession session,
                out ICharacterTemplate partyMember,
                out IItemTemplate hammer,
                out IItemTemplate potion)
            {
                GameSessionPartyFixture.ClearLoadoutsToStash(session);
                partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                hammer = CatalogFind.Item(session.Catalog, "war_hammer");
                potion = CatalogFind.Item(session.Catalog, "health_potion");
                Assert.IsTrue(session.TryTakeFromStash(hammer).IsCompatible);
                Assert.IsTrue(session.TryTakeFromStash(potion).IsCompatible);
                Assert.IsTrue(session.Party.TryEquip(partyMember, hammer).IsCompatible);
            }

            private static PartyOverlaySituationFixture Bind(
                GameCatalog catalog,
                GameSession session,
                ICharacterTemplate partyMember,
                IItemTemplate hammer,
                IItemTemplate potion,
                bool combatLock)
            {
                VisualTreeAsset tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                    "Assets/Runtime/Presentation/Shell/CombatHud.uxml");
                Assert.IsNotNull(tree);
                TemplateContainer clone = tree.CloneTree();
                VisualElement partyBuild = clone.Q("party-build");
                Assert.IsNotNull(partyBuild);
                var view = new PartyLoadoutView(partyBuild, null, null, null);
                if (combatLock)
                {
                    view.SetCombatEncounterActive(true);
                }

                view.Show(catalog, session.Party, session);
                view.SelectPartyMember(partyMember);
                return new PartyOverlaySituationFixture(catalog, session, view, clone, partyBuild, partyMember, hammer, potion);
            }

            private static Character FindCombatMember(CombatSession combat, ICharacterTemplate partyMember)
            {
                for (int i = 0; i < combat.PartyMemberUids.Count; i++)
                {
                    Character character = combat.Characters[combat.PartyMemberUids[i]];
                    if (character != null && character.TemplateId == partyMember.Id)
                    {
                        return character;
                    }
                }

                Assert.Fail("Combat is missing " + partyMember.DisplayName + ".");
                return null;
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
