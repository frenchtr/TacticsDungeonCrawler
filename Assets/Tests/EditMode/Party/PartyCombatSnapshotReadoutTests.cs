using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Presentation.ActionSlots;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using Tactics.Tests.EditMode.Combat;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class PartyCombatSnapshotReadoutTests
    {
        [Test]
        public void GivenCombat_WhenPartyOverlayShowsRemainingCharacter_ThenCurrentHealthAndManaMatchEncounterSnapshot()
        {
            // Given
            PartyCombatSnapshotFixture fixture = PartyCombatSnapshotFixture.StartCombat();
            CharacterSnapshot remaining = fixture.DamageSelectedPartyMember();
            fixture.ShowCombatSnapshot();

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(remaining.Health + " / " + remaining.MaxHealth, fixture.ResourceBarValue("Health"));
            Assert.AreEqual(remaining.Mana + " / " + remaining.MaxMana, fixture.ResourceBarValue("Mana"));
            Assert.AreNotEqual(remaining.MaxHealth, remaining.Health);
            Assert.AreNotEqual(remaining.MaxMana, remaining.Mana);
        }

        [Test]
        public void GivenCombat_WhenPartyOverlayIsOpen_ThenLoadoutStaysLockedAndConsumableUseStaysAvailable()
        {
            // Given
            PartyCombatSnapshotFixture fixture = PartyCombatSnapshotFixture.StartCombat();
            fixture.ShowCombatSnapshot();
            IItemTemplate equipped = fixture.Party.EquippedItem(fixture.PartyMember, EquipmentSlot.Weapon);
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            int potionsBefore = fixture.Party.AvailableCount(potion);
            Assert.IsNotNull(equipped);
            Assert.Greater(potionsBefore, 0);

            // When
            fixture.View.ApplyDrop(
                fixture.EquippedWeaponPayload(equipped),
                fixture.InventoryTarget());
            fixture.ReadyCombatActor();
            CombatCommandResult used = fixture.Combat.UseItem(fixture.CombatCharacter.Uid, potion);

            // Then
            Assert.AreEqual(equipped.Id, fixture.Party.EquippedItem(fixture.PartyMember, EquipmentSlot.Weapon).Id);
            Assert.IsTrue(used.IsOk, used.Reason);
            Assert.AreEqual(potionsBefore - 1, fixture.Party.AvailableCount(potion));
        }

        [Test]
        public void GivenCombatPartyOverlayOpen_WhenEncounterHealthAndManaChange_ThenOverlayRefreshReadsCurrentSnapshot()
        {
            // Given
            PartyCombatSnapshotFixture fixture = PartyCombatSnapshotFixture.StartCombat();
            fixture.DamageSelectedPartyMember();
            fixture.ShowCombatSnapshot();
            fixture.View.Refresh();
            fixture.CombatCharacter.SetHealth(3);
            fixture.CombatCharacter.SetMana(2);

            // When
            fixture.ShowCombatSnapshot();
            fixture.View.Refresh();
            CharacterSnapshot remaining = fixture.Combat.EncounterSnapshot().Character(fixture.CombatCharacter.Uid);

            // Then
            Assert.AreEqual(3, remaining.Health);
            Assert.AreEqual(2, remaining.Mana);
            Assert.AreEqual("3 / " + remaining.MaxHealth, fixture.ResourceBarValue("Health"));
            Assert.AreEqual("2 / " + remaining.MaxMana, fixture.ResourceBarValue("Mana"));
        }

        [Test]
        public void GivenHoveredAbility_WhenCombatHudRefreshes_ThenPartyOverlayReadsEncounterSnapshotHealthAndMana()
        {
            // Given
            PartyCombatSnapshotFixture fixture = PartyCombatSnapshotFixture.StartCombat();
            fixture.ReadyCombatActor();
            CharacterSnapshot remaining = fixture.DamageSelectedPartyMember();
            int attack = fixture.AbilityIndex("attack");
            fixture.Combat.Submit(CombatCommand.HoverAction(attack));
            fixture.ShowCombatSnapshot();

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(attack, fixture.Combat.EncounterSnapshot().HoverAction);
            Assert.AreEqual(remaining.Health + " / " + remaining.MaxHealth, fixture.ResourceBarValue("Health"));
            Assert.AreEqual(remaining.Mana + " / " + remaining.MaxMana, fixture.ResourceBarValue("Mana"));
        }

        private sealed class PartyCombatSnapshotFixture
        {
            public GameCatalog Catalog { get; }
            public GameSession Session { get; }
            public PartyLoadoutView View { get; }
            public VisualElement ResourceBars { get; }
            public ICharacterTemplate PartyMember { get; }
            public PartyModel Party => this.Session.Party;
            public CombatSession Combat => this.Session.Adventure.CurrentCombat;
            public Character CombatCharacter { get; }

            private PartyCombatSnapshotFixture(
                GameCatalog catalog,
                GameSession session,
                PartyLoadoutView view,
                VisualElement resourceBars,
                ICharacterTemplate partyMember,
                Character combatCharacter)
            {
                this.Catalog = catalog;
                this.Session = session;
                this.View = view;
                this.ResourceBars = resourceBars;
                this.PartyMember = partyMember;
                this.CombatCharacter = combatCharacter;
            }

            public static PartyCombatSnapshotFixture StartCombat()
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                GameSessionPartyFixture.ClearLoadoutsToStash(session);
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                IItemTemplate hammer = CatalogFind.Item(catalog, "war_hammer");
                IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
                Assert.IsTrue(session.TryTakeFromStash(hammer).IsCompatible);
                Assert.IsTrue(session.TryTakeFromStash(potion).IsCompatible);
                Assert.IsTrue(session.Party.TryEquip(partyMember, hammer).IsCompatible);
                session.Embark();
                session.ChooseDoor(FirstSkirmishDoor(session));
                Assert.IsTrue(session.IsCombatEncounterInProgress);
                CombatSession combat = session.Adventure.CurrentCombat;
                Character combatCharacter = FindPartyMember(combat, partyMember);
                var root = MakeLoadoutRoot(out VisualElement resourceBars);
                var view = new PartyLoadoutView(root, null, null, null);
                view.Show(catalog, session.Party, session);
                view.SetCombatEncounterActive(true);
                view.SelectPartyMember(partyMember);
                return new PartyCombatSnapshotFixture(catalog, session, view, resourceBars, partyMember, combatCharacter);
            }

            public CharacterSnapshot DamageSelectedPartyMember()
            {
                Assert.Greater(this.CombatCharacter.MaxHealth, 4);
                Assert.Greater(this.CombatCharacter.MaxMana, 3);
                this.CombatCharacter.SetHealth(4);
                this.CombatCharacter.SetMana(3);
                return this.Combat.EncounterSnapshot().Character(this.CombatCharacter.Uid);
            }

            public void ShowCombatSnapshot()
            {
                this.View.SetCombatEncounterSnapshot(this.Combat.EncounterSnapshot());
            }

            public int AbilityIndex(string abilityId)
            {
                var abilities = this.Combat.Snapshot(this.CombatCharacter.Uid).Abilities;
                for (int i = 0; i < abilities.Count; i++)
                {
                    if (abilities[i] != null && abilities[i].TemplateId == abilityId)
                    {
                        return i;
                    }
                }

                Assert.Fail("The acting Party member is missing " + abilityId + ".");
                return -1;
            }

            public void ReadyCombatActor()
            {
                this.Combat.Turns.Begin();
                TurnEntry entry = this.Combat.Turns.Advance();
                while (entry != null && entry.side != "party")
                {
                    entry = this.Combat.Turns.Advance();
                }

                Assert.IsNotNull(entry);
                foreach (int uid in this.Combat.Turns.AliveCharacters(entry))
                {
                    this.Combat.Turns.BeginTurnOf(uid);
                }

                this.Combat.OnPlayerTurn();
                this.CombatCharacter.SetActionPoints(this.CombatCharacter.MaxAp);
                this.Combat.Select(this.CombatCharacter.Uid);
            }

            public string ResourceBarValue(string label)
            {
                for (int i = 0; i < this.ResourceBars.childCount; i++)
                {
                    Label caption = this.ResourceBars[i].Q<Label>(className: "build-resource-label");
                    if (caption != null && caption.text == label)
                    {
                        Label amount = this.ResourceBars[i].Q<Label>(className: "build-resource-value");
                        Assert.IsNotNull(amount);
                        return amount.text;
                    }
                }

                Assert.Fail("Party overlay is missing the " + label + " bar.");
                return "";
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

            public HudDropTarget InventoryTarget()
            {
                return new HudDropTarget("inventory", true);
            }

            private static VisualElement MakeLoadoutRoot(out VisualElement resourceBars)
            {
                var root = new VisualElement();
                resourceBars = new VisualElement { name = "build-resource-bars" };
                root.Add(resourceBars);
                root.Add(new VisualElement { name = "build-stat-row" });
                root.Add(new VisualElement { name = "build-partyMember-row" });
                root.Add(new Label { name = "build-feedback" });
                return root;
            }

            private static Character FindPartyMember(CombatSession combat, ICharacterTemplate partyMember)
            {
                for (int i = 0; i < combat.PartyMemberUids.Count; i++)
                {
                    Character character = combat.Characters[combat.PartyMemberUids[i]];
                    if (character != null && character.TemplateId == partyMember.Id)
                    {
                        return character;
                    }
                }

                Assert.Fail("The Combat Encounter is missing that Party member.");
                return null;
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
