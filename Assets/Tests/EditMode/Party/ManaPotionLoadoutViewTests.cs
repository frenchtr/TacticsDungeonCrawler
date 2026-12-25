using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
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
    public class ManaPotionLoadoutViewTests
    {
        [Test]
        public void GivenAdventureOutfitBeatAndCarriedManaBelowMaximum_WhenManaPotionIsUsed_ThenOutfitManaBarShowsRestoredCarriedMana()
        {
            // Given
            ManaPotionViewFixture fixture = ManaPotionViewFixture.AdventureOutfitWithShortMana();
            int maximumMana = fixture.Party.Evaluate(fixture.PartyMember).MaxMana;

            // When
            fixture.View.PerformDefault(fixture.InventoryConsumablePayload());
            fixture.View.Refresh();

            // Then
            Assert.AreEqual((fixture.CarriedMana + 8) + " / " + maximumMana, fixture.ResourceBarValue("Mana"));
        }

        [Test]
        public void GivenCampsiteAndSelectedPartyMemberBelowMaximumMana_WhenManaPotionIsUsedThroughTheLoadoutView_ThenCarriedManaRestores()
        {
            // Given
            ManaPotionViewFixture fixture = ManaPotionViewFixture.CampsiteWithShortMana();

            // When
            fixture.View.PerformDefault(fixture.InventoryConsumablePayload());

            // Then
            Assert.AreEqual(fixture.CarriedMana + 8, fixture.Session.OutfitMana(fixture.PartyMember));
        }

        [Test]
        public void GivenPrepareInTown_WhenPlayerTriesToUseManaPotion_ThenUseIsRefusedAndTheItemStays()
        {
            // Given
            ManaPotionViewFixture fixture = ManaPotionViewFixture.PrepareInTown();
            int potionsBefore = fixture.Party.AvailableCount(fixture.ManaPotion);
            Assert.Greater(potionsBefore, 0);

            // When
            fixture.View.PerformDefault(fixture.InventoryConsumablePayload());

            // Then
            Assert.AreEqual(potionsBefore, fixture.Party.AvailableCount(fixture.ManaPotion));
            Assert.AreEqual("Consumables are used during the Adventure.", fixture.FeedbackText());
        }

        private sealed class ManaPotionViewFixture
        {
            private ManaPotionViewFixture(
                GameSession session,
                PartyLoadoutView view,
                VisualElement root,
                VisualElement resourceBars,
                ICharacterTemplate partyMember,
                IItemTemplate manaPotion,
                int carriedMana)
            {
                this.Session = session;
                this.View = view;
                this.Root = root;
                this.ResourceBars = resourceBars;
                this.PartyMember = partyMember;
                this.ManaPotion = manaPotion;
                this.CarriedMana = carriedMana;
            }

            public GameSession Session { get; }

            public PartyLoadoutView View { get; }

            public VisualElement Root { get; }

            public VisualElement ResourceBars { get; }

            public ICharacterTemplate PartyMember { get; }

            public IItemTemplate ManaPotion { get; }

            public int CarriedMana { get; }

            public PartyModel Party => this.Session.Party;

            public static ManaPotionViewFixture AdventureOutfitWithShortMana()
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                TakeManaPotions(session, catalog);
                session.Embark();
                session.ChooseDoor(FirstSkirmishDoor(session));
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                Character combatMember = FindPartyMember(session.Adventure.CurrentCombat, partyMember);
                Assert.Greater(combatMember.MaxMana, 8);
                combatMember.SetMana(1);
                session.CompleteCombatEncounter(true);
                Assert.IsTrue(session.IsAwaitingOutfit);
                return CreateShown(session, partyMember, CatalogFind.Item(catalog, "mana_potion"), 1);
            }

            public static ManaPotionViewFixture CampsiteWithShortMana()
            {
                GameCatalog catalog = new GameCatalog();
                GameSession session = CreateSessionOfferingCampsite(catalog);
                TakeManaPotions(session, catalog);
                session.Embark();
                session.ChooseDoor(FirstCampsiteDoor(session));
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                session.Party.RecordCarriedMana(partyMember, 1);
                return CreateShown(session, partyMember, CatalogFind.Item(catalog, "mana_potion"), 1);
            }

            public static ManaPotionViewFixture PrepareInTown()
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                TakeManaPotions(session, catalog);
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                return CreateShown(session, partyMember, CatalogFind.Item(catalog, "mana_potion"), partyMember.MaxMana);
            }

            public HudIconPayload InventoryConsumablePayload()
            {
                return new HudIconPayload(
                    HudIconKind.Consumable,
                    "inventory",
                    true,
                    null,
                    this.ManaPotion.Name,
                    this.ManaPotion,
                    null,
                    null,
                    null,
                    null,
                    false,
                    this.Party.Inventory.FirstMatchingSlot(this.ManaPotion));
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

                Assert.Fail("Outfit is missing the " + label + " bar.");
                return string.Empty;
            }

            public string FeedbackText()
            {
                Label feedback = this.Root.Q<Label>("build-feedback");
                Assert.IsNotNull(feedback);
                return feedback.text;
            }

            private static ManaPotionViewFixture CreateShown(
                GameSession session,
                ICharacterTemplate partyMember,
                IItemTemplate manaPotion,
                int carriedMana)
            {
                Assert.IsNotNull(manaPotion, "Catalog is missing Mana Potion.");
                var root = MakeLoadoutRoot(out VisualElement resourceBars);
                var view = new PartyLoadoutView(root, null, null, null);
                view.Show(session.Catalog, session.Party, session);
                view.Refresh();
                return new ManaPotionViewFixture(
                    session,
                    view,
                    root,
                    resourceBars,
                    partyMember,
                    manaPotion,
                    carriedMana);
            }

            private static VisualElement MakeLoadoutRoot(out VisualElement resourceBars)
            {
                var root = new VisualElement();
                resourceBars = new VisualElement { name = "build-resource-bars" };
                root.Add(resourceBars);
                root.Add(new VisualElement { name = "build-stat-row" });
                root.Add(new Label { name = "build-feedback" });
                return root;
            }

            private static void TakeManaPotions(GameSession session, GameCatalog catalog)
            {
                IItemTemplate manaPotion = CatalogFind.Item(catalog, "mana_potion");
                Assert.IsNotNull(manaPotion, "Catalog is missing Mana Potion.");
                Assert.IsTrue(session.TryTakeFromStash(manaPotion).IsCompatible);
                Assert.IsTrue(session.TryTakeFromStash(manaPotion).IsCompatible);
            }

            private static Character FindPartyMember(CombatSession combat, ICharacterTemplate partyMember)
            {
                for (int i = 0; i < combat.PartyMemberUids.Count; i++)
                {
                    Character character = combat.Characters[combat.PartyMemberUids[i]];
                    if (character != null && character.Template == partyMember)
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

            private static int FirstCampsiteDoor(GameSession session)
            {
                int door = FirstCampsiteDoorOrMissing(session);
                Assert.GreaterOrEqual(door, 0, "The Outset did not offer a Campsite.");
                return door;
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
