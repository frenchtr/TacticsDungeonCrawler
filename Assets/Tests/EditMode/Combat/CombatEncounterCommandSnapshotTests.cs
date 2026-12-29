using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Combat
{
    public class CombatEncounterCommandSnapshotTests
    {
        [Test]
        public void GivenBuiltCombatEncounter_WhenOpenCombatRunsAndTheFirstInitiativeGroupIsParty_ThenSnapshotSelectedIsAReadyPartyMemberAndPlayerCommandsAreAccepted()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");

            // When
            world.OpenCombat();
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();
            CombatCommandResult hover = world.Session.Submit(CombatCommand.Hover(new CellCoord(4, 4)));

            // Then
            Assert.IsTrue(snapshot.IsReady);
            Assert.AreEqual("party", snapshot.CurrentSide);
            Assert.Greater(snapshot.Selected, 0);
            CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
            Assert.IsNotNull(selected);
            Assert.AreEqual("party", selected.Side);
            Assert.IsTrue(snapshot.CanAct(snapshot.Selected));
            Assert.IsTrue(snapshot.CanActSelected);
            Assert.IsTrue(hover.IsOk, hover.Reason);
            Assert.AreEqual(new CellCoord(4, 4), world.Session.EncounterSnapshot().Hover);
        }

        [Test]
        public void GivenACombatEditModeTest_WhenItStartsACombatEncounter_ThenItCanSubmitPlayerCommandsAndReadEncounterSnapshotState()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();

            // When
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();
            CombatCommandResult selected = world.Session.Submit(CombatCommand.Select(snapshot.Selected));

            // Then
            Assert.IsTrue(snapshot.IsReady);
            Assert.IsTrue(selected.IsOk, selected.Reason);
            Assert.AreEqual(snapshot.Selected, world.Session.EncounterSnapshot().Selected);
            Assert.Greater(world.Session.EncounterSnapshot().ReadyUids.Count, 0);
        }
    }
}
