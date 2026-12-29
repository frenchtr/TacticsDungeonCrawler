using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;

namespace Tactics.Tests.EditMode.Combat
{
    public class SkirmishKitAbilityTests
    {
        [Test]
        public void GivenRidgeWatch_WhenAKitAbilityDefendOrPositionPlayIsUsed_ThenThatPlaySpendsLessPartyHealthOrFewerKillsThanAttackSpam()
        {
            this.AssertACheaperPlayExists("ridge_watch");
        }

        [Test]
        public void GivenStoneFord_WhenAKitAbilityDefendOrPositionPlayIsUsed_ThenThatPlaySpendsLessPartyHealthOrFewerKillsThanAttackSpam()
        {
            this.AssertACheaperPlayExists("stone_ford");
        }

        [Test]
        public void GivenCasterHollow_WhenAKitAbilityDefendOrPositionPlayIsUsed_ThenThatPlaySpendsLessPartyHealthOrFewerKillsThanAttackSpam()
        {
            this.AssertACheaperPlayExists("caster_hollow");
        }

        [Test]
        public void GivenCasterHollow_WhenThePartyClustersIntoCinderBurst_ThenSpreadingOrControlSpendsLessPartyHealthThanStayingClustered()
        {
            // Given
            var fixture = new SkirmishPlayFixture();

            // When
            SkirmishPlayResult clustered = fixture.Run("caster_hollow", SkirmishPlayKind.Clustered);
            SkirmishPlayResult spread = fixture.Run("caster_hollow", SkirmishPlayKind.Position);

            // Then
            Assert.IsTrue(clustered.IsVictory, "Clustered play should reach Victory. " + clustered);
            Assert.IsTrue(spread.IsVictory, "Position play should reach Victory. " + spread);
            Assert.LessOrEqual(
                clustered.MaxPartySpread,
                2,
                "Clustered play should keep Party Characters within Chebyshev 2 of the Party center. clustered=" + clustered);
            Assert.Less(
                spread.HealthSpent,
                clustered.HealthSpent,
                "Spreading or control should spend less Party Health than clustering. clustered=" + clustered + " spread=" + spread);
        }

        [Test]
        public void GivenRidgeWatch_WhenThePartyUsesOnlyMovementAttackAndDefend_ThenThatPartyTakesAKillOrDefeatOrSpendsClearlyMoreHealthThanKitPlay()
        {
            this.AssertMoveAttackDefendIsCostly("ridge_watch");
        }

        [Test]
        public void GivenStoneFord_WhenThePartyUsesOnlyMovementAttackAndDefend_ThenThatPartyTakesAKillOrDefeatOrSpendsClearlyMoreHealthThanKitPlay()
        {
            this.AssertMoveAttackDefendIsCostly("stone_ford");
        }

        [Test]
        public void GivenCasterHollow_WhenThePartyUsesOnlyMovementAttackAndDefend_ThenThatPartyTakesAKillOrDefeatOrSpendsClearlyMoreHealthThanKitPlay()
        {
            this.AssertMoveAttackDefendIsCostly("caster_hollow");
        }

        [Test]
        public void GivenASkirmishVictoryThatDoesNotCompleteTheQuest_WhenTheNextSkirmishStarts_ThenCurrentHealthStillCarries()
        {
            // Given
            var session = new GameSession(new GameCatalog(), new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            session.Embark();
            session.ChooseDoor(this.FirstSkirmishDoor(session));
            ICharacterTemplate partyMember = session.Party.PartyMembers[0];
            int combatUid = this.FindPartyUid(session.Adventure.CurrentCombat, partyMember);
            CharacterSnapshot combatMember = session.Adventure.CurrentCombat.Snapshot(combatUid);
            int shortHealth = combatMember.MaxHealth - 10;
            Assert.Greater(shortHealth, 0);
            session.Adventure.CurrentCombat.Characters[combatUid].SetHealth(shortHealth);
            session.CompleteCombatEncounter(true);
            Assert.IsTrue(session.IsAwaitingOutfit);
            Assert.IsFalse(session.Adventure.Quest.IsCompleted);
            Assert.IsTrue(session.Party.TryGetCarriedHealth(partyMember, out int carriedHealth));
            Assert.AreEqual(shortHealth, carriedHealth);

            // When
            session.ContinueAfterOutfit();
            session.ChooseDoor(this.FirstSkirmishDoor(session));
            CharacterSnapshot nextCombatMember = session.Adventure.CurrentCombat.Snapshot(
                this.FindPartyUid(session.Adventure.CurrentCombat, partyMember));

            // Then
            Assert.AreEqual(carriedHealth, nextCombatMember.Health);
            Assert.Less(nextCombatMember.Health, nextCombatMember.MaxHealth);
        }

        private void AssertACheaperPlayExists(string encounterId)
        {
            // Given
            var fixture = new SkirmishPlayFixture();

            // When
            SkirmishPlayResult attackSpam = fixture.Run(encounterId, SkirmishPlayKind.AttackSpam);
            SkirmishPlayResult kit = fixture.Run(encounterId, SkirmishPlayKind.Kit);
            SkirmishPlayResult defend = fixture.Run(encounterId, SkirmishPlayKind.Defend);
            SkirmishPlayResult position = fixture.Run(encounterId, SkirmishPlayKind.Position);

            // Then
            Assert.IsTrue(attackSpam.IsVictory, encounterId + " Attack spam should reach Victory. " + attackSpam);
            Assert.IsTrue(kit.IsVictory, encounterId + " kit play should reach Victory. " + kit);
            Assert.IsTrue(defend.IsVictory, encounterId + " Defend play should reach Victory. " + defend);
            Assert.IsTrue(position.IsVictory, encounterId + " position play should reach Victory. " + position);
            Assert.IsTrue(
                SkirmishPlayFixture.IsCheaper(kit, attackSpam)
                    || SkirmishPlayFixture.IsCheaper(defend, attackSpam)
                    || SkirmishPlayFixture.IsCheaper(position, attackSpam),
                encounterId + " should make kit, Defend, or position cheaper than Attack spam. spam="
                    + attackSpam + " kit=" + kit + " defend=" + defend + " position=" + position);
        }

        private void AssertMoveAttackDefendIsCostly(string encounterId)
        {
            // Given
            var fixture = new SkirmishPlayFixture();

            // When
            SkirmishPlayResult baseline = fixture.Run(encounterId, SkirmishPlayKind.MoveAttackDefend);
            SkirmishPlayResult kit = fixture.Run(encounterId, SkirmishPlayKind.Kit);

            // Then
            Assert.IsTrue(baseline.Finished, encounterId + " Movement, Attack, and Defend should finish. " + baseline);
            Assert.IsTrue(kit.IsVictory, encounterId + " kit play should reach Victory. " + kit);
            Assert.IsTrue(
                baseline.Kills > 0
                    || baseline.IsDefeat
                    || SkirmishPlayFixture.SpendsClearlyMoreHealth(baseline, kit),
                encounterId + " should make Movement, Attack, and Defend costly. baseline=" + baseline + " kit=" + kit);
        }

        private int FirstSkirmishDoor(GameSession session)
        {
            for (int i = 0; i < session.Adventure.Doors.Count; i++)
            {
                if (session.Adventure.Doors[i].Kind == AdventureStopKind.Skirmish)
                {
                    return i;
                }
            }

            Assert.Fail("The Adventure did not offer a Skirmish.");
            return 0;
        }

        private int FindPartyUid(Tactics.Runtime.Application.Adventure.Combat.CombatSession combat, ICharacterTemplate partyMember)
        {
            Assert.IsNotNull(combat);
            for (int i = 0; i < combat.PartyMemberUids.Count; i++)
            {
                CharacterSnapshot snapshot = combat.Snapshot(combat.PartyMemberUids[i]);
                if (snapshot != null && snapshot.TemplateId == partyMember.Id)
                {
                    return snapshot.Uid;
                }
            }

            Assert.Fail("The Combat Encounter is missing that Party member.");
            return 0;
        }
    }
}
