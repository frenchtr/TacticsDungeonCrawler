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
    public class OutfitHealthPotionLoadoutViewTests
    {
        [Test]
        public void GivenAdventureOutfitBeatAndSelectedPartyMemberBelowMaximumHealth_WhenHealthPotionDefaultActionIsUsed_ThenItemIsSpentAndCarriedHealthRises()
        {
            // Given
            OutfitHealthViewFixture fixture = OutfitHealthViewFixture.AdventureOutfitWithShortHealth();
            int potionsBefore = fixture.Party.AvailableCount(fixture.HealthPotion);
            int carriedBefore = fixture.Session.OutfitHealth(fixture.PartyMember);

            // When
            fixture.View.PerformDefault(fixture.InventoryConsumablePayload());

            // Then
            Assert.AreEqual(potionsBefore - 1, fixture.Party.AvailableCount(fixture.HealthPotion));
            Assert.Greater(fixture.Session.OutfitHealth(fixture.PartyMember), carriedBefore);
            Assert.AreEqual("Used Health Potion.", fixture.FeedbackText());
        }

        [Test]
        public void GivenAdventureOutfitBeatAndRestoredCarriedHealth_WhenOutfitHealthBarRefreshes_ThenItShowsThatCarriedHealth()
        {
            // Given
            OutfitHealthViewFixture fixture = OutfitHealthViewFixture.AdventureOutfitWithShortHealth();
            int maximumHealth = fixture.Party.Evaluate(fixture.PartyMember).MaxHealth;
            fixture.View.PerformDefault(fixture.InventoryConsumablePayload());
            int restoredHealth = fixture.Session.OutfitHealth(fixture.PartyMember);

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(restoredHealth + " / " + maximumHealth, fixture.ResourceBarValue("Health"));
        }

        [Test]
        public void GivenCampsiteAndSelectedPartyMemberBelowMaximumHealth_WhenHealthPotionIsUsedThroughTheLoadoutView_ThenCarriedHealthRestores()
        {
            // Given
            OutfitHealthViewFixture fixture = OutfitHealthViewFixture.CampsiteWithShortHealth();
            int carriedBefore = fixture.Session.OutfitHealth(fixture.PartyMember);

            // When
            fixture.View.PerformDefault(fixture.InventoryConsumablePayload());

            // Then
            Assert.AreEqual(carriedBefore + 6, fixture.Session.OutfitHealth(fixture.PartyMember));
        }

        [Test]
        public void GivenPrepareInTown_WhenPlayerTriesToUseHealthPotion_ThenUseIsRefusedAndTheItemStays()
        {
            // Given
            OutfitHealthViewFixture fixture = OutfitHealthViewFixture.PrepareInTown();
            int potionsBefore = fixture.Party.AvailableCount(fixture.HealthPotion);
            Assert.Greater(potionsBefore, 0);

            // When
            fixture.View.PerformDefault(fixture.InventoryConsumablePayload());

            // Then
            Assert.AreEqual(potionsBefore, fixture.Party.AvailableCount(fixture.HealthPotion));
            Assert.AreEqual("Consumables are used during the Adventure.", fixture.FeedbackText());
        }

        private sealed class OutfitHealthViewFixture
        {
            private OutfitHealthViewFixture(
                GameSession session,
                PartyLoadoutView view,
                VisualElement root,
                VisualElement resourceBars,
                ICharacterTemplate partyMember,
                IItemTemplate healthPotion)
            {
                this.Session = session;
                this.View = view;
                this.Root = root;
                this.ResourceBars = resourceBars;
                this.PartyMember = partyMember;
                this.HealthPotion = healthPotion;
            }

            public GameSession Session { get; }

            public PartyLoadoutView View { get; }

            public VisualElement Root { get; }

            public VisualElement ResourceBars { get; }

            public ICharacterTemplate PartyMember { get; }

            public IItemTemplate HealthPotion { get; }

            public PartyModel Party => this.Session.Party;

            public static OutfitHealthViewFixture AdventureOutfitWithShortHealth()
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                TakeHealthPotions(session, catalog);
                session.Embark();
                session.ChooseDoor(FirstSkirmishDoor(session));
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                Character combatMember = FindPartyMember(session.Adventure.CurrentCombat, partyMember);
                Assert.Greater(combatMember.MaxHealth, 8);
                combatMember.SetHealth(1);
                session.CompleteCombatEncounter(true);
                Assert.IsTrue(session.IsAwaitingOutfit);
                return CreateShown(session, partyMember, CatalogFind.Item(catalog, "health_potion"));
            }

            public static OutfitHealthViewFixture CampsiteWithShortHealth()
            {
                GameCatalog catalog = new GameCatalog();
                GameSession session = CreateSessionOfferingCampsite(catalog);
                TakeHealthPotions(session, catalog);
                session.Embark();
                session.ChooseDoor(FirstCampsiteDoor(session));
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                session.Party.RecordCarriedHealth(partyMember, 1);
                return CreateShown(session, partyMember, CatalogFind.Item(catalog, "health_potion"));
            }

            public static OutfitHealthViewFixture PrepareInTown()
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                TakeHealthPotions(session, catalog);
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                return CreateShown(session, partyMember, CatalogFind.Item(catalog, "health_potion"));
            }

            public HudIconPayload InventoryConsumablePayload()
            {
                return new HudIconPayload(
                    HudIconKind.Consumable,
                    "inventory",
                    true,
                    null,
                    this.HealthPotion.Name,
                    this.HealthPotion,
                    null,
                    null,
                    null,
                    null,
                    false,
                    this.Party.Inventory.FirstMatchingSlot(this.HealthPotion));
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

            private static OutfitHealthViewFixture CreateShown(
                GameSession session,
                ICharacterTemplate partyMember,
                IItemTemplate healthPotion)
            {
                Assert.IsNotNull(healthPotion, "Catalog is missing Health Potion.");
                var root = MakeLoadoutRoot(out VisualElement resourceBars);
                var view = new PartyLoadoutView(root, null, null, null);
                view.Show(session.Catalog, session.Party, session);
                view.Refresh();
                return new OutfitHealthViewFixture(
                    session,
                    view,
                    root,
                    resourceBars,
                    partyMember,
                    healthPotion);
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

            private static void TakeHealthPotions(GameSession session, GameCatalog catalog)
            {
                IItemTemplate healthPotion = CatalogFind.Item(catalog, "health_potion");
                Assert.IsNotNull(healthPotion, "Catalog is missing Health Potion.");
                Assert.IsTrue(session.TryTakeFromStash(healthPotion).IsCompatible);
                Assert.IsTrue(session.TryTakeFromStash(healthPotion).IsCompatible);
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
