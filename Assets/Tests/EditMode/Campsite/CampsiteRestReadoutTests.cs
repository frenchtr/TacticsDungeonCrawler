using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Presentation.Party;
using Tactics.Tests.EditMode.Party;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Campsite
{
    public class CampsiteRestReadoutTests
    {
        [Test]
        public void GivenRestIsFinished_WhenCampsiteScreenIsShown_ThenEachRemainingCharacterCurrentHealthAndMaximumHealthAreVisible()
        {
            // Given
            CampsiteReadoutFixture fixture = CampsiteReadoutFixture.ArriveMissing10Health();

            // When
            string restBody = CampsiteRestText.Describe(fixture.Party);

            // Then
            Assert.Greater(fixture.Party.PartyMembers.Count, 0);
            for (int i = 0; i < fixture.Party.PartyMembers.Count; i++)
            {
                ICharacterTemplate partyMember = fixture.Party.PartyMembers[i];
                int maxHealth = fixture.Party.Evaluate(partyMember).MaxHealth;
                int currentHealth = fixture.Party.TryGetCarriedHealth(partyMember, out int carriedHealth)
                    ? carriedHealth
                    : maxHealth;
                int maxMana = fixture.Party.Evaluate(partyMember).MaxMana;
                int currentMana = fixture.Party.TryGetCarriedMana(partyMember, out int carriedMana)
                    ? carriedMana
                    : maxMana;
                string displayName = fixture.Party.Evaluate(partyMember).DisplayName;
                StringAssert.Contains(displayName, restBody);
                StringAssert.Contains(currentHealth + "/" + maxHealth + " Health", restBody);
                StringAssert.Contains(currentMana + "/" + maxMana + " Mana", restBody);
            }
        }

        [Test]
        public void GivenRestIsFinished_WhenCampsiteScreenIsShown_ThenRestTextDoesNotClaimFullHealthRestore()
        {
            // Given
            CampsiteReadoutFixture fixture = CampsiteReadoutFixture.ArriveMissing10Health();

            // When
            string restBody = CampsiteRestText.Describe(fixture.Party);

            // Then
            StringAssert.DoesNotContain("full Health", restBody);
            StringAssert.DoesNotContain("restored full Health", restBody);
            StringAssert.Contains("half of missing Health", restBody);
            StringAssert.Contains("Mana", restBody);
        }

        private sealed class CampsiteReadoutFixture
        {
            private CampsiteReadoutFixture(GameSession session)
            {
                this.Session = session;
            }

            public GameSession Session { get; }

            public PartyModel Party => this.Session.Party;

            public static CampsiteReadoutFixture ArriveMissing10Health()
            {
                GameCatalog catalog = new GameCatalog();
                GameSession session = CreateSessionOfferingCampsite(catalog);
                session.Embark();
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                int maxHealth = session.Party.Evaluate(partyMember).MaxHealth;
                Assert.Greater(maxHealth, 10);
                session.Party.RecordCarriedHealth(partyMember, maxHealth - 10);
                session.ChooseDoor(FirstCampsiteDoor(session));
                Assert.IsNotNull(session.Adventure.CurrentCampsite);
                Assert.IsTrue(session.Party.TryGetCarriedHealth(partyMember, out int restedHealth));
                Assert.AreEqual(maxHealth - 10 + 5, restedHealth);
                return new CampsiteReadoutFixture(session);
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
                    if (FirstCampsiteDoorOrMissing(session) < 0)
                    {
                        continue;
                    }

                    var replay = new System.Random(seed);
                    return new GameSession(
                        catalog,
                        new CombatRandom((minInclusive, maxExclusive) => replay.Next(minInclusive, maxExclusive)));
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
