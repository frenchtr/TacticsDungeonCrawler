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
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Presentation.Party;
using Tactics.Tests.EditMode.Combat;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;
using CombatSession = Tactics.Runtime.Application.Adventure.Combat.CombatSession;

namespace Tactics.Tests.EditMode.Party
{
    public class LoadoutManaReadoutTests
    {
        [Test]
        public void GivenAdventureOutfitBeatAndWellspringCharmEquipped_WhenOutfitRefreshes_ThenManaBarMaximumIncludesTheEquipmentGrant()
        {
            // Given
            OutfitManaFixture fixture = OutfitManaFixture.AdventureOutfitWithCharm();
            int maximumMana = fixture.Party.Evaluate(fixture.PartyMember).MaxMana;

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(fixture.UnequippedMaximum + 6, maximumMana);
            Assert.AreEqual(fixture.CarriedMana + " / " + maximumMana, fixture.ResourceBarValue("Mana"));
        }

        [Test]
        public void GivenWellspringCharm_WhenTheEquipmentTooltipIsShown_ThenItShowsTheMaximumManaGrant()
        {
            // Given
            var catalog = new GameCatalog();
            IItemTemplate charm = CatalogFind.Item(catalog, "wellspring_charm");

            // When
            string tooltip = LoadoutInspector.DescribeItem(charm, null);

            // Then
            StringAssert.Contains("Wellspring Charm", tooltip);
            StringAssert.Contains("+6 maximum Mana", tooltip);
            StringAssert.Contains("Max Mana +6", tooltip);
        }

        [Test]
        public void GivenWellspring_WhenThePassiveOrbTooltipIsShown_ThenItShowsTheMaximumManaGrant()
        {
            // Given
            var catalog = new GameCatalog();
            IItemTemplate wellspring = CatalogFind.Item(catalog, "passive_wellspring");

            // When
            string tooltip = LoadoutInspector.DescribePassiveOrb(wellspring);

            // Then
            StringAssert.Contains("Wellspring", tooltip);
            StringAssert.Contains("Increases maximum Mana by 6.", tooltip);
        }

        [Test]
        public void GivenComposedManaAbilityWithEfficientCasting_WhenAbilityLibraryTooltipInspectOrActionBarIsShown_ThenTheComposedManaCostIsVisible()
        {
            // Given
            var catalog = new GameCatalog();
            PartyModel party = StartingPartyFixture.CreateOutfitted(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate fireballOrb = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate efficientCasting = CatalogFind.Item(catalog, "support_efficient_casting");
            Assert.IsTrue(party.TryAddItem(efficientCasting).IsCompatible);
            Assert.IsTrue(party.TryLinkSupport(alden, fireballOrb, efficientCasting).IsCompatible);
            ModifiedAbility composed = party.Compose(alden, fireballOrb);
            var world = new CombatTestWorld("ridge_watch", catalog, party);
            world.BeginTurns();
            TurnEntry opening = world.AdvanceTurn();
            foreach (int uid in world.AliveIn(opening))
            {
                world.BeginTurnOf(uid);
            }

            world.Session.OnPlayerTurn();
            Character mage = SelectManaCaster(world);
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();

            // When
            string library = LoadoutInspector.DescribeAbility(composed);
            string tooltip = LoadoutInspector.DescribeAbility(composed.Runtime, composed);
            string inspect = AbilityInspector.Describe(catalog, composed.BaseTemplate, composed);
            CombatLegalAction fireball = FindLegalAction(snapshot, "s3_fireball");

            // Then
            Assert.AreEqual(8, composed.Runtime.ManaCost);
            StringAssert.Contains("8 Mana", library);
            StringAssert.Contains("8 Mana", tooltip);
            StringAssert.Contains("8 Mana", inspect);
            Assert.IsNotNull(fireball);
            Assert.AreEqual(8, fireball.ManaCost);
            Assert.AreEqual(mage.Uid, world.Session.Selected);
        }

        [Test]
        public void GivenWellspringCharmEquipped_WhenManaInspectIsShown_ThenTheMaximumManaContributionIsListed()
        {
            // Given
            OutfitManaFixture fixture = OutfitManaFixture.AdventureOutfitWithCharm();
            EvaluatedLoadout build = fixture.Party.Evaluate(fixture.PartyMember);

            // When
            string inspect = LoadoutInspector.DescribeStat(build, "Mana");
            fixture.View.Refresh();

            // Then
            StringAssert.Contains("Mana " + build.MaxMana, inspect);
            StringAssert.Contains("Wellspring Charm", inspect);
            StringAssert.Contains("+6", inspect);
            Assert.AreEqual(fixture.CarriedMana + " / " + build.MaxMana, fixture.ResourceBarValue("Mana"));
        }

        [Test]
        public void GivenEfficientCasting_WhenTheSupportTooltipIsShown_ThenItShowsThatTheSupportRequiresManaAndLowersManaCost()
        {
            // Given
            var catalog = new GameCatalog();
            IItemTemplate efficientCasting = CatalogFind.Item(catalog, "support_efficient_casting");

            // When
            string tooltip = LoadoutInspector.DescribeSupportOrb(efficientCasting);

            // Then
            StringAssert.Contains("Efficient Casting", tooltip);
            StringAssert.Contains("Reduces Mana cost by 2.", tooltip);
            StringAssert.Contains("Requires", tooltip);
            StringAssert.Contains("mana", tooltip);
            StringAssert.Contains("Mana", tooltip);
        }

        private static Character SelectManaCaster(CombatTestWorld world)
        {
            Character mage = world.PartyMember("alden");
            for (int step = 0; step < 16; step++)
            {
                if (world.Session.CanAct(mage.Uid))
                {
                    world.Ready(mage);
                    world.Session.Select(mage.Uid);
                    return mage;
                }

                if (world.Session.Selected > 0 && world.Session.CanAct(world.Session.Selected))
                {
                    world.Session.EndTurn();
                }

                TurnEntry entry = world.AdvanceTurn();
                foreach (int uid in world.AliveIn(entry))
                {
                    world.BeginTurnOf(uid);
                }

                world.Session.OnPlayerTurn();
            }

            Assert.Fail("The Mage could not act.");
            return mage;
        }

        private static CombatLegalAction FindLegalAction(CombatEncounterSnapshot snapshot, string abilityId)
        {
            for (int i = 0; i < snapshot.LegalActions.Count; i++)
            {
                if (snapshot.LegalActions[i] != null && snapshot.LegalActions[i].TemplateId == abilityId)
                {
                    return snapshot.LegalActions[i];
                }
            }

            return null;
        }

        private sealed class OutfitManaFixture
        {
            private OutfitManaFixture(
                PartyLoadoutView view,
                VisualElement resourceBars,
                PartyModel party,
                ICharacterTemplate partyMember,
                int carriedMana,
                int unequippedMaximum)
            {
                this.View = view;
                this.ResourceBars = resourceBars;
                this.Party = party;
                this.PartyMember = partyMember;
                this.CarriedMana = carriedMana;
                this.UnequippedMaximum = unequippedMaximum;
            }

            public PartyLoadoutView View { get; }

            public VisualElement ResourceBars { get; }

            public PartyModel Party { get; }

            public ICharacterTemplate PartyMember { get; }

            public int CarriedMana { get; }

            public int UnequippedMaximum { get; }

            public static OutfitManaFixture AdventureOutfitWithCharm()
            {
                var catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                session.Embark();
                session.ChooseDoor(FirstSkirmishDoor(session));
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                Character combatMember = FindPartyMember(session.Adventure.CurrentCombat, partyMember);
                Assert.Greater(combatMember.MaxMana, 4);
                combatMember.SetMana(4);
                session.CompleteCombatEncounter(true);
                Assert.IsTrue(session.IsAwaitingOutfit);
                int unequippedMaximum = session.Party.Evaluate(partyMember).MaxMana;
                IItemTemplate charm = CatalogFind.Item(catalog, "wellspring_charm");
                Assert.IsTrue(session.Party.TryAddItem(charm).IsCompatible);
                Assert.IsTrue(session.Party.TryEquip(partyMember, charm).IsCompatible);
                var root = new VisualElement();
                var resourceBars = new VisualElement { name = "build-resource-bars" };
                root.Add(resourceBars);
                root.Add(new VisualElement { name = "build-stat-row" });
                var view = new PartyLoadoutView(root, null, null, null);
                view.Show(catalog, session.Party, session);
                return new OutfitManaFixture(view, resourceBars, session.Party, partyMember, 4, unequippedMaximum);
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
        }
    }
}
