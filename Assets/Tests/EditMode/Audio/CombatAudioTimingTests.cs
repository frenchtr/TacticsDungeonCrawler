using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Infrastructure.Audio;
using Tactics.Tests.EditMode.Combat;
using UnityEditor;
using UnityEngine;

namespace Tactics.Tests.EditMode.Audio
{
    public class CombatAudioTimingTests
    {
        private AudioPlayerPrefsSnapshot prefs;

        [SetUp]
        public void SetUp()
        {
            this.prefs = AudioPlayerPrefsSnapshot.Capture();
        }

        [TearDown]
        public void TearDown()
        {
            this.prefs.Restore();
        }

        [Test]
        public void GivenABusyEncounter_WhenTurnChangeVictoryDefeatOrRewardCuesAreQueued_ThenNonePlayBeforeSettleAndEachPlaysOnceAfterSettle()
        {
            // Given
            CombatTestWorld world = OpenBusyAfterPlayerMove();
            FakeAudioService audio = new FakeAudioService();
            int generation = audio.BeginCombat();
            audio.SetCombatBusy(true);

            // When
            audio.PlayAfterSettle("sfx_combat_turn_party", generation, "turn:" + generation + ":1");
            audio.PlayAfterSettle("sfx_combat_victory", generation, "outcome:victory:" + generation, "sfx_reward_show");
            audio.PlayAfterSettle("sfx_combat_defeat", generation, "outcome:defeat:" + generation);
            audio.PlayAfterSettle("sfx_combat_turn_party", generation, "turn:" + generation + ":1");
            audio.PlayAfterSettle("sfx_combat_victory", generation, "outcome:victory:" + generation, "sfx_reward_show");

            // Then
            Assert.AreEqual(0, audio.PlayCount("sfx_combat_turn_party"));
            Assert.AreEqual(0, audio.PlayCount("sfx_combat_victory"));
            Assert.AreEqual(0, audio.PlayCount("sfx_reward_show"));
            Assert.AreEqual(0, audio.PlayCount("sfx_combat_defeat"));

            world.Session.FinishWalk();
            audio.NotifyPresentationSettled();
            audio.NotifyPresentationSettled();
            Assert.AreEqual(1, audio.PlayCount("sfx_combat_turn_party"));
            audio.NotifyCombatEnded(generation);
            audio.NotifyDestinationScreenEntered(generation);
            audio.NotifyPresentationSettled();
            Assert.AreEqual(1, audio.PlayCount("sfx_combat_victory"));
            Assert.AreEqual(1, audio.PlayCount("sfx_reward_show"));
            Assert.AreEqual(1, audio.PlayCount("sfx_combat_defeat"));
        }

        [Test]
        public void GivenABusyEncounter_WhenConfirmEndTurnOrChooseAbilityIsRejected_ThenTheSharedRejectionCuePlaysOncePerInput()
        {
            // Given
            CombatTestWorld world = OpenBusyAfterPlayerMove();
            FakeAudioService audio = new FakeAudioService();
            audio.BeginCombat();
            world.Session.BusyRejected += () => audio.Play("sfx_combat_rejected");
            Character acting = world.SelectedCharacter();
            int attack = world.AbilityIndex(acting, "attack");
            world.Session.Submit(CombatCommand.Hover(FirstReachableCell(world, acting.Uid)));

            // When
            world.Session.Submit(CombatCommand.Confirm());
            world.Session.Submit(CombatCommand.EndTurn());
            world.Session.Submit(CombatCommand.ChooseAbility(attack));

            // Then
            Assert.AreEqual(3, audio.PlayCount("sfx_combat_rejected"));
        }

        [Test]
        public void GivenAReadyEncounter_WhenConfirmSelectsAnotherPartyCharacter_ThenNoRejectionCuePlays()
        {
            // Given
            CombatTestWorld world = OpenPartyTurnWithTwoReadyMembers();
            FakeAudioService audio = new FakeAudioService();
            world.Session.BusyRejected += () => audio.Play("sfx_combat_rejected");
            Character other = OtherReadyPartyMember(world, world.Session.Selected);
            Assert.IsNotNull(other);
            world.Session.Submit(CombatCommand.Hover(other.Cell));

            // When
            CombatCommandResult result = world.Session.Submit(CombatCommand.Confirm());

            // Then
            Assert.IsFalse(result.IsOk);
            Assert.AreEqual(0, audio.PlayCount("sfx_combat_rejected"));
            Assert.AreEqual(other.Uid, world.Session.Selected);
        }

        [Test]
        public void GivenPendingSettleGatedCues_WhenCombatTearsDown_ThenTheyNeverPlay()
        {
            // Given
            FakeAudioService audio = new FakeAudioService();
            int generation = audio.BeginCombat();
            audio.SetCombatBusy(true);
            audio.PlayAfterSettle("sfx_combat_turn_party", generation, "turn:" + generation + ":1");
            audio.PlayAfterSettle("sfx_combat_victory", generation, "outcome:victory:" + generation);

            // When
            audio.EndCombat(generation);
            audio.NotifyPresentationSettled();

            // Then
            Assert.AreEqual(0, audio.PlayCount("sfx_combat_turn_party"));
            Assert.AreEqual(0, audio.PlayCount("sfx_combat_victory"));
        }

        [Test]
        public void GivenTheCommittedAudioCatalog_ThenCueIdsAreUniqueAndAssignedClipsMatchTheD3Layout()
        {
            // Given
            AudioCatalog catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>("Assets/Runtime/Content/Audio/AudioCatalog.asset");
            Assert.IsNotNull(catalog, "Committed AudioCatalog.asset should exist.");
            HashSet<string> ids = new HashSet<string>();
            Regex clipName = new Regex("^(mus|amb|sfx|ui)_[a-z0-9_]+_[0-9]{2}$");

            // When
            Assert.IsNotNull(catalog.Cues);
            for (int i = 0; i < catalog.Cues.Length; i++)
            {
                AudioCueDefinition cue = catalog.Cues[i];
                Assert.IsNotNull(cue, "Catalog cue slot " + i + " is empty.");
                Assert.IsTrue(ids.Add(cue.CueId), "Duplicate cue id " + cue.CueId);

                if (cue.Clips == null || cue.Clips.Length == 0)
                {
                    continue;
                }

                for (int clipIndex = 0; clipIndex < cue.Clips.Length; clipIndex++)
                {
                    AudioClip clip = cue.Clips[clipIndex];
                    Assert.IsNotNull(clip, cue.CueId + " clip " + clipIndex + " is missing.");
                    string path = AssetDatabase.GetAssetPath(clip);
                    Assert.IsTrue(path.StartsWith("Assets/Runtime/Content/Audio/"), path);
                    string fileName = Path.GetFileNameWithoutExtension(path);
                    Assert.IsTrue(clipName.IsMatch(fileName), fileName);
                    StringAssert.StartsWith(cue.CueId + "_", fileName);
                }
            }

            // Then
            Assert.IsTrue(ids.Contains("sfx_combat_miss"));
            Assert.IsFalse(ids.Contains("sfx_combat_teardown"));
            Assert.IsFalse(ids.Contains("mus_combat_stone_ford"));
            Assert.IsFalse(ids.Contains("amb_combat_stone_ford"));
            Assert.Greater(ids.Count, 0);
        }

        private static CombatTestWorld OpenReadyPartyTurn()
        {
            CombatTestWorld world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character acting = world.SelectedCharacter();
            world.Ready(acting);
            world.Session.Select(acting.Uid);
            return world;
        }

        private static CombatTestWorld OpenPartyTurnWithTwoReadyMembers()
        {
            CombatTestWorld world = new CombatTestWorld("ridge_watch");
            world.BeginTurns();
            TurnEntry entry = world.AdvanceTurn();
            foreach (int uid in world.AliveIn(entry))
            {
                world.BeginTurnOf(uid);
            }

            world.Session.OnPlayerTurn();
            for (int step = 0; step < 16; step++)
            {
                int readyCount = 0;
                for (int i = 0; i < world.Session.PartyMemberUids.Count; i++)
                {
                    int uid = world.Session.PartyMemberUids[i];
                    if (world.Session.CanAct(uid))
                    {
                        world.Ready(uid);
                        readyCount++;
                    }
                }

                if (readyCount >= 2 && world.Session.Selected > 0)
                {
                    return world;
                }

                if (world.Session.Selected > 0 && world.Session.CanAct(world.Session.Selected))
                {
                    world.Session.EndTurn();
                }

                entry = world.AdvanceTurn();
                foreach (int uid in world.AliveIn(entry))
                {
                    world.BeginTurnOf(uid);
                }

                world.Session.OnPlayerTurn();
            }

            Assert.Fail("Two Party members could not act.");
            return world;
        }

        private static CombatTestWorld OpenBusyAfterPlayerMove()
        {
            CombatTestWorld world = OpenReadyPartyTurn();
            Character acting = world.SelectedCharacter();
            MoveResult moved = world.Session.TryMove(acting.Uid, FirstReachableCell(world, acting.Uid));
            Assert.IsTrue(moved.isOk, moved.fail);
            Assert.IsTrue(world.Session.IsBusy);
            return world;
        }

        private static CellCoord FirstReachableCell(CombatTestWorld world, int uid)
        {
            foreach (KeyValuePair<CellCoord, int> reachable in world.Grid.Reachable(uid))
            {
                if (reachable.Value > 0)
                {
                    return reachable.Key;
                }
            }

            Assert.Fail("No reachable Cell.");
            return CellCoord.None;
        }

        private static Character OtherReadyPartyMember(CombatTestWorld world, int actingUid)
        {
            for (int i = 0; i < world.Session.PartyMemberUids.Count; i++)
            {
                int uid = world.Session.PartyMemberUids[i];
                if (uid != actingUid && world.Session.CanAct(uid))
                {
                    return world.Session.Characters[uid];
                }
            }

            return null;
        }
    }
}
