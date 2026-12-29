using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Presentation.Party;
using UnityEditor;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class PartyLoadoutManaViewTests
    {
        [Test]
        public void GivenAdventureOutfitBeat_WhenPartyLoadoutViewRefreshes_ThenManaBarSitsUnderHealthThenArmorAndActionPoints()
        {
            // Given
            PartyLoadoutManaFixture fixture = PartyLoadoutManaFixture.AdventureOutfitWithShortMana();

            // When
            fixture.View.Refresh();

            // Then
            int healthIndex = fixture.ResourceBarIndex("Health");
            int manaIndex = fixture.ResourceBarIndex("Mana");
            int armorIndex = fixture.ResourceBarIndex("Armor");
            int actionPointIndex = fixture.ResourceBarIndex("Action Points");
            Assert.GreaterOrEqual(healthIndex, 0);
            Assert.AreEqual(healthIndex + 1, manaIndex);
            Assert.AreEqual(manaIndex + 1, armorIndex);
            Assert.AreEqual(armorIndex + 1, actionPointIndex);
            VisualElement paperdoll = fixture.Root.Q("build-paperdoll");
            Assert.IsNotNull(paperdoll);
            VisualElement abilitySlots = fixture.Root.Q("build-ability-slots");
            VisualElement statRow = fixture.Root.Q("build-stat-row");
            Assert.IsNotNull(abilitySlots);
            Assert.IsNotNull(statRow);
            Assert.Greater(fixture.PaperdollOrder(fixture.ResourceBars), fixture.PaperdollOrder(statRow));
            Assert.Less(fixture.PaperdollOrder(fixture.ResourceBars), fixture.PaperdollOrder(abilitySlots));
            Assert.IsTrue(IsInside(paperdoll, fixture.ResourceBars));
        }

        private static bool IsInside(VisualElement ancestor, VisualElement element)
        {
            VisualElement current = element;
            while (current != null)
            {
                if (current == ancestor)
                {
                    return true;
                }

                current = current.parent;
            }

            return false;
        }

        [Test]
        public void GivenCharacterWithZeroMaximumMana_WhenOutfitRefreshes_ThenOutfitManaUiIsHidden()
        {
            // Given
            PartyLoadoutManaFixture fixture = PartyLoadoutManaFixture.PrepareWithZeroMaximumMana();

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(0, fixture.Party.Evaluate(fixture.PartyMember).MaxMana);
            Assert.AreEqual(-1, fixture.ResourceBarIndex("Mana"));
            Assert.GreaterOrEqual(fixture.ResourceBarIndex("Health"), 0);
        }

        [Test]
        public void GivenAdventureOutfitBeatAndCarriedManaBelowMaximum_WhenOutfitRefreshes_ThenManaBarShowsCarriedMana()
        {
            // Given
            PartyLoadoutManaFixture fixture = PartyLoadoutManaFixture.AdventureOutfitWithShortMana();
            int maximumMana = fixture.Party.Evaluate(fixture.PartyMember).MaxMana;

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(fixture.CarriedMana + " / " + maximumMana, fixture.ResourceBarValue("Mana"));
        }

        [Test]
        public void GivenPrepareInTown_WhenPartyLoadoutViewRefreshes_ThenManaShowsFullCurrentManaUnderHealth()
        {
            // Given
            PartyLoadoutManaFixture fixture = PartyLoadoutManaFixture.PrepareInTown();
            int maximumMana = fixture.Party.Evaluate(fixture.PartyMember).MaxMana;

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(fixture.ResourceBarIndex("Health") + 1, fixture.ResourceBarIndex("Mana"));
            Assert.AreEqual(maximumMana + " / " + maximumMana, fixture.ResourceBarValue("Mana"));
        }

        [Test]
        public void GivenRestAtCampsite_WhenCampsiteScreenIsShown_ThenRestTextNamesManaBesideCurrentAndMaximumHealth()
        {
            // Given
            PartyLoadoutManaFixture fixture = PartyLoadoutManaFixture.CampsiteAfterRest();
            int maxHealth = fixture.Party.Evaluate(fixture.PartyMember).MaxHealth;
            int currentHealth = fixture.Party.TryGetCarriedHealth(fixture.PartyMember, out int carriedHealth)
                ? carriedHealth
                : maxHealth;
            int maxMana = fixture.Party.Evaluate(fixture.PartyMember).MaxMana;
            int currentMana = fixture.Party.TryGetCarriedMana(fixture.PartyMember, out int carriedMana)
                ? carriedMana
                : maxMana;

            // When
            string restText = CampsiteRestText.Describe(fixture.Session.Party);

            // Then
            StringAssert.Contains(currentHealth + "/" + maxHealth + " Health", restText);
            StringAssert.Contains(currentMana + "/" + maxMana + " Mana", restText);
            StringAssert.DoesNotContain("full Health", restText);
        }

        private sealed class PartyLoadoutManaFixture
        {
            private PartyLoadoutManaFixture(
                GameCatalog catalog,
                GameSession session,
                PartyLoadoutView view,
                VisualElement root,
                VisualElement resourceBars,
                PartyModel party,
                ICharacterTemplate partyMember,
                int carriedMana)
            {
                this.Catalog = catalog;
                this.Session = session;
                this.Party = party;
                this.View = view;
                this.Root = root;
                this.ResourceBars = resourceBars;
                this.PartyMember = partyMember;
                this.CarriedMana = carriedMana;
            }

            public GameCatalog Catalog { get; }

            public GameSession Session { get; }

            public PartyLoadoutView View { get; }

            public VisualElement Root { get; }

            public VisualElement ResourceBars { get; }

            public ICharacterTemplate PartyMember { get; }

            public int CarriedMana { get; }

            public PartyModel Party { get; }

            public static PartyLoadoutManaFixture AdventureOutfitWithShortMana()
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                session.Embark();
                session.ChooseDoor(FirstSkirmishDoor(session));
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                Character combatMember = FindPartyMember(session.Adventure.CurrentCombat, partyMember);
                Assert.Greater(combatMember.MaxMana, 4);
                combatMember.SetMana(4);
                session.CompleteCombatEncounter(true);
                Assert.IsTrue(session.IsAwaitingOutfit);
                return CreateShown(catalog, session, partyMember, 4);
            }

            public static PartyLoadoutManaFixture PrepareInTown()
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                return CreateShown(catalog, session, partyMember, partyMember.MaxMana);
            }

            public static PartyLoadoutManaFixture PrepareWithZeroMaximumMana()
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                ICharacterTemplate original = GameSessionPartyFixture.MemberAt(session.Party, 0);
                var zeroMana = new CatalogCharacterTemplate(
                    original.Id,
                    original.DisplayName,
                    original.PresetName,
                    original.Roles,
                    original.Ai,
                    original.Color,
                    original.BodyScale,
                    original.BaseHealth,
                    0,
                    original.Power,
                    original.Toughness,
                    original.Speed,
                    original.Armor,
                    original.MoveRange,
                    original.Initiative,
                    original.AttackRange,
                    original.Equipment,
                    original.Conditions,
                    original.StartingAbilityOrbs,
                    original.Abilities);
                PartyModel party = PartyModel.CreateEmpty(catalog);
                Assert.IsTrue(party.TryRecruit(zeroMana).IsCompatible);
                var root = MakeLoadoutRoot(out VisualElement resourceBars);
                var view = new PartyLoadoutView(root, null, null, null);
                view.Show(catalog, party, session);
                return new PartyLoadoutManaFixture(
                    catalog,
                    session,
                    view,
                    root,
                    resourceBars,
                    party,
                    zeroMana,
                    0);
            }

            public static PartyLoadoutManaFixture CampsiteAfterRest()
            {
                GameCatalog catalog = new GameCatalog();
                GameSession session = CreateSessionOfferingCampsite(catalog);
                session.Embark();
                session.ChooseDoor(FirstCampsiteDoor(session));
                Assert.IsNotNull(session.Adventure.CurrentCampsite);
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                return CreateShown(catalog, session, partyMember, partyMember.MaxMana);
            }

            public int ResourceBarIndex(string label)
            {
                for (int i = 0; i < this.ResourceBars.childCount; i++)
                {
                    Label caption = this.ResourceBars[i].Q<Label>(className: "build-resource-label");
                    if (caption != null && caption.text == label)
                    {
                        return i;
                    }
                }

                return -1;
            }

            public string ResourceBarValue(string label)
            {
                int index = this.ResourceBarIndex(label);
                Assert.GreaterOrEqual(index, 0, "Outfit is missing the " + label + " bar.");
                Label amount = this.ResourceBars[index].Q<Label>(className: "build-resource-value");
                Assert.IsNotNull(amount);
                return amount.text;
            }

            public int PaperdollOrder(VisualElement element)
            {
                VisualElement paperdoll = this.Root.Q("build-paperdoll") ?? this.Root;
                int order = 0;
                int found = FindOrder(paperdoll, element, ref order);
                Assert.GreaterOrEqual(found, 0);
                return found;
            }

            private static int FindOrder(VisualElement current, VisualElement target, ref int order)
            {
                if (current == target)
                {
                    return order;
                }

                order++;
                for (int i = 0; i < current.childCount; i++)
                {
                    int found = FindOrder(current[i], target, ref order);
                    if (found >= 0)
                    {
                        return found;
                    }
                }

                return -1;
            }

            private static PartyLoadoutManaFixture CreateShown(
                GameCatalog catalog,
                GameSession session,
                ICharacterTemplate partyMember,
                int carriedMana)
            {
                var root = MakeLoadoutRoot(out VisualElement resourceBars);
                var view = new PartyLoadoutView(root, null, null, null);
                view.Show(catalog, session.Party, session);
                return new PartyLoadoutManaFixture(
                    catalog,
                    session,
                    view,
                    root,
                    resourceBars,
                    session.Party,
                    partyMember,
                    carriedMana);
            }

            private static VisualElement MakeLoadoutRoot(out VisualElement resourceBars)
            {
                VisualTreeAsset tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                    "Assets/Runtime/Presentation/Shell/CombatHud.uxml");
                Assert.IsNotNull(tree);
                TemplateContainer clone = tree.CloneTree();
                VisualElement root = clone.Q("party-build");
                Assert.IsNotNull(root);
                resourceBars = root.Q("build-resource-bars");
                Assert.IsNotNull(resourceBars);
                return root;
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
