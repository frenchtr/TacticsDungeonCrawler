using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Audio;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Infrastructure.Audio;
using Tactics.Runtime.Presentation;
using Tactics.Runtime.Presentation.Audio;
using Tactics.Runtime.Presentation.Combat;
using Tactics.Runtime.Presentation.Content;
using Tactics.Tests.PlayMode.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.PlayMode.Audio
{
    public class AudioServicePlayModeTests
    {
        private const string CatalogPath = "Assets/Runtime/Content/GameCatalogAsset.asset";

        private AudioPlayerPrefsSnapshot prefs;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            this.prefs = AudioPlayerPrefsSnapshot.Capture();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            this.prefs.Restore();
            yield return null;
        }

        [UnityTest]
        public IEnumerator GivenRunningCombat_WhenACharacterWalksHitsIsKilledOrTeleports_ThenTheMatchingCueStartsOnTheSameFrame()
        {
            // Given
            yield return SceneManager.LoadSceneAsync("SampleScene");
            yield return null;
            CombatEncounter encounter = Object.FindFirstObjectByType<CombatEncounter>();
            Assert.IsNotNull(encounter);
            PlayModeAudio audio = PlayModeAudio.Create();
            encounter.InitializeAudio(audio.Service);

            GameCatalog catalog = LoadCatalog();
            CombatSession session = new CombatSession(
                CatalogFind.Encounter(catalog, "ridge_watch"),
                new CombatRules(),
                0f,
                catalog,
                new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            session.Build();
            encounter.Begin(catalog, PartyModel.CreateStartingParty(catalog), session);

            float timeout = 3f;
            while ((!session.isReady || session.CurrentSide != "party" || session.Selected <= 0) && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.Greater(session.Selected, 0);
            CharacterView walker = FindView(session.Selected);
            Assert.IsNotNull(walker);

            bool heardFootstep = false;
            int motionFrame = -1;
            int voiceFrame = -1;
            walker.WalkStepStarted += () =>
            {
                motionFrame = Time.frameCount;
                heardFootstep = audio.Heard("sfx_combat_footstep");
                if (heardFootstep)
                {
                    voiceFrame = Time.frameCount;
                }
            };

            // When
            CellCoord destination;
            Assert.IsTrue(TryFirstReachable(session, out destination), "No reachable Cell.");
            MoveResult moved = session.TryMove(session.Selected, destination);
            Assert.IsTrue(moved.isOk, moved.fail);

            timeout = 2f;
            while (!heardFootstep && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            // Then
            Assert.IsTrue(heardFootstep, "Footstep cue should start on the same frame as the walk step.");
            Assert.AreEqual(motionFrame, voiceFrame);
            yield return SettlePresentation(session);

            CharacterView target = FindToughestLivingEnemy();
            Assert.IsNotNull(target);
            bool heardHit = false;
            bool heardKilled = false;
            int hitMotionFrame = -1;
            int hitCueFrame = -1;
            int killMotionFrame = -1;
            int killCueFrame = -1;
            target.PunchStarted += () =>
            {
                hitMotionFrame = Time.frameCount;
            };
            target.PunchStarted += () =>
            {
                if (hitCueFrame < 0 && audio.Heard("sfx_combat_hit"))
                {
                    hitCueFrame = Time.frameCount;
                    heardHit = true;
                }
            };
            target.ShrinkStarted += () =>
            {
                killMotionFrame = Time.frameCount;
            };
            int hitVoicesBeforeKill = 0;
            int hitVoicesAtKill = -1;
            target.ShrinkStarted += () =>
            {
                if (killCueFrame < 0 && audio.Heard("sfx_combat_killed"))
                {
                    killCueFrame = Time.frameCount;
                    heardKilled = true;
                }

                hitVoicesAtKill = audio.Heard("sfx_combat_hit") ? 1 : 0;
            };

            timeout = 16f;
            while (target.Snapshot != null && target.Snapshot.IsAlive && timeout > 0f && hitMotionFrame < 0 && !session.isOver)
            {
                yield return AttackOrApproach(session, target);
                if (hitCueFrame < 0 && audio.Heard("sfx_combat_hit"))
                {
                    hitCueFrame = Time.frameCount;
                    heardHit = true;
                }

                timeout -= Time.unscaledDeltaTime;
            }

            Assert.GreaterOrEqual(hitMotionFrame, 0, "A surviving hit must start the punch.");
            Assert.IsTrue(heardHit, "A surviving hit must play sfx_combat_hit.");
            Assert.AreEqual(hitMotionFrame, hitCueFrame);
            Assert.IsFalse(audio.Heard("sfx_combat_killed"), "A surviving hit must not play sfx_combat_killed.");

            timeout = 2f;
            while (audio.Heard("sfx_combat_hit") && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            hitVoicesBeforeKill = 0;

            timeout = 16f;
            while (target.Snapshot != null && target.Snapshot.IsAlive && timeout > 0f && killMotionFrame < 0 && !session.isOver)
            {
                yield return AttackOrApproach(session, target);
                timeout -= Time.unscaledDeltaTime;
            }

            Assert.GreaterOrEqual(killMotionFrame, 0, "A kill must start the shrink.");
            Assert.IsTrue(heardKilled, "A kill must play sfx_combat_killed.");
            Assert.AreEqual(killMotionFrame, killCueFrame);
            Assert.IsFalse(audio.Heard("sfx_combat_hit"), "A Kill must not play sfx_combat_hit.");
            Assert.AreEqual(0, hitVoicesAtKill, "A Kill must not start sfx_combat_hit.");

            bool heardTeleport = false;
            int teleportMotionFrame = -1;
            int teleportVoiceFrame = -1;
            walker.TeleportArrived += () =>
            {
                teleportMotionFrame = Time.frameCount;
                heardTeleport = audio.Heard("sfx_combat_teleport_arrive");
                teleportVoiceFrame = Time.frameCount;
            };
            walker.SnapToCell();
            Assert.IsTrue(heardTeleport, "Teleport cue should start on the same frame as SnapToCell.");
            Assert.AreEqual(teleportMotionFrame, teleportVoiceFrame);

            encounter.TearDownFight();
            audio.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator GivenAPlayingCombatSfx_WhenCombatPauses_ThenTheSourcePositionStaysFixedUntilResumeAndStopsOnTearDown()
        {
            // Given
            yield return SceneManager.LoadSceneAsync("SampleScene");
            yield return null;
            CombatEncounter encounter = Object.FindFirstObjectByType<CombatEncounter>();
            PlayModeAudio audio = PlayModeAudio.Create(2f);
            encounter.InitializeAudio(audio.Service);
            GameCatalog catalog = LoadCatalog();
            CombatSession session = new CombatSession(
                CatalogFind.Encounter(catalog, "ridge_watch"),
                new CombatRules(),
                0f,
                catalog,
                new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            session.Build();
            encounter.Begin(catalog, PartyModel.CreateStartingParty(catalog), session);
            audio.Service.Play("sfx_combat_hit");
            yield return new WaitForSecondsRealtime(0.1f);
            AudioSource source = audio.FindSource("sfx_combat_hit");
            Assert.IsNotNull(source);
            float pausedAt = source.time;

            // When
            audio.Service.PauseCombat();
            yield return new WaitForSecondsRealtime(0.15f);

            // Then
            Assert.AreEqual(pausedAt, source.time, 0.03f);
            audio.Service.ResumeCombat();
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.Greater(source.time, pausedAt);
            encounter.TearDownFight();
            yield return null;
            Assert.IsFalse(source.isPlaying);
            audio.Dispose();
        }

        [UnityTest]
        public IEnumerator GivenMusicAndAmbience_WhenTheGameMovesBetweenTownAndCombat_ThenBedsCrossfade()
        {
            // Given
            PlayModeAudio audio = PlayModeAudio.Create(2f);
            audio.Service.PlayMusic("mus_town_loop");
            audio.Service.PlayAmbience("amb_town_loop");
            audio.Service.Tick(0f);

            // When
            audio.Service.PlayMusic("mus_combat_loop");
            audio.Service.PlayAmbience("amb_combat_loop");
            audio.Service.Tick(0.2f);
            yield return null;

            // Then
            Assert.AreEqual("mus_combat_loop", audio.Service.DebugCurrentBedCue(AudioChannel.Music));
            Assert.AreEqual("amb_combat_loop", audio.Service.DebugCurrentBedCue(AudioChannel.Ambience));
            Assert.IsNotNull(audio.FindSource("mus_town_loop"));
            Assert.IsNotNull(audio.FindSource("mus_combat_loop"));
            audio.Dispose();
        }

        [UnityTest]
        public IEnumerator GivenSampleScene_WhenReloadedOrApplicationDestroyed_ThenOneAudioHostRemainsUntilDestroy()
        {
            yield return SceneManager.LoadSceneAsync("SampleScene");
            yield return null;
            Assert.AreEqual(1, Object.FindObjectsByType<AudioServiceHost>(FindObjectsSortMode.None).Length);

            yield return SceneManager.LoadSceneAsync("SampleScene");
            yield return null;
            Assert.AreEqual(1, Object.FindObjectsByType<AudioServiceHost>(FindObjectsSortMode.None).Length);

            Tactics.Runtime.Presentation.Application application = Object.FindFirstObjectByType<Tactics.Runtime.Presentation.Application>();
            Assert.IsNotNull(application);
            Object.Destroy(application.gameObject);
            yield return null;
            Assert.AreEqual(0, Object.FindObjectsByType<AudioServiceHost>(FindObjectsSortMode.None).Length);
        }

        [UnityTest]
        public IEnumerator GivenCombatAudio_WhenTheFightTearsDown_ThenCombatSourcesStop()
        {
            yield return SceneManager.LoadSceneAsync("SampleScene");
            yield return null;
            CombatEncounter encounter = Object.FindFirstObjectByType<CombatEncounter>();
            PlayModeAudio audio = PlayModeAudio.Create(2f);
            encounter.InitializeAudio(audio.Service);
            GameCatalog catalog = LoadCatalog();
            CombatSession session = new CombatSession(
                CatalogFind.Encounter(catalog, "ridge_watch"),
                new CombatRules(),
                0f,
                catalog,
                new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            session.Build();
            encounter.Begin(catalog, PartyModel.CreateStartingParty(catalog), session);
            audio.Service.Play("sfx_combat_hit");
            yield return null;
            AudioSource source = audio.FindSource("sfx_combat_hit");
            Assert.IsNotNull(source);

            encounter.TearDownFight();
            yield return null;
            Assert.IsFalse(source.isPlaying);
            audio.Dispose();
        }

        [UnityTest]
        public IEnumerator GivenRealCombatFight_WhenPartyTurnSettles_ThenTurnCueReachesTheAudioSpy()
        {
            yield return SceneManager.LoadSceneAsync("SampleScene");
            yield return null;
            CombatEncounter encounter = Object.FindFirstObjectByType<CombatEncounter>();
            AudioCatalog catalog = null;
            AudioMixDefinition mix = null;
#if UNITY_EDITOR
            catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioCatalog>("Assets/Runtime/Content/Audio/AudioCatalog.asset");
            mix = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioMixDefinition>("Assets/Runtime/Content/Audio/AudioMixDefinition.asset");
#endif
            Assert.IsNotNull(catalog);
            Assert.IsNotNull(mix);
            AudioCueDefinition turn = catalog.Find("sfx_combat_turn_party");
            AudioClip clip = AudioClip.Create("sfx_combat_turn_party", 4410, 1, 44100, false);
            AudioClip[] original = turn.Clips;
            AssignClips(turn, new[] { clip });
            SpyAudioOutput output = new SpyAudioOutput();
            AudioService service = new AudioService(catalog, mix, output, new MemoryAudioVolumeStore(), new UnityAudioClock(), new System.Random(1));
            try
            {
                encounter.InitializeAudio(service);
                GameCatalog gameCatalog = LoadCatalog();
                CombatSession session = new CombatSession(
                    CatalogFind.Encounter(gameCatalog, "ridge_watch"),
                    new CombatRules(),
                    0f,
                    gameCatalog,
                    new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                session.Build();
                encounter.Begin(gameCatalog, PartyModel.CreateStartingParty(gameCatalog), session);

                float timeout = 3f;
                while ((session.IsBusy || session.CurrentSide != "party" || output.CountPlaying(clip) == 0) && timeout > 0f)
                {
                    service.Tick(Time.unscaledDeltaTime);
                    timeout -= Time.unscaledDeltaTime;
                    yield return null;
                }

                Assert.AreEqual(1, output.CountPlaying(clip), "Party turn cue should reach the spy after the real CombatFight settles.");
                encounter.TearDownFight();
            }
            finally
            {
                AssignClips(turn, original);
            }
        }

        [UnityTest]
        public IEnumerator GivenRealCombatFight_WhenBusyConfirmIsRejected_ThenRejectedCueReachesTheAudioSpy()
        {
            yield return SceneManager.LoadSceneAsync("SampleScene");
            yield return null;
            CombatEncounter encounter = Object.FindFirstObjectByType<CombatEncounter>();
            AudioCatalog catalog = null;
            AudioMixDefinition mix = null;
#if UNITY_EDITOR
            catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioCatalog>("Assets/Runtime/Content/Audio/AudioCatalog.asset");
            mix = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioMixDefinition>("Assets/Runtime/Content/Audio/AudioMixDefinition.asset");
#endif
            Assert.IsNotNull(catalog);
            AudioCueDefinition rejected = catalog.Find("sfx_combat_rejected");
            AudioClip clip = AudioClip.Create("sfx_combat_rejected", 22050, 1, 44100, false);
            AudioClip[] original = rejected.Clips;
            AssignClips(rejected, new[] { clip });
            SpyAudioOutput output = new SpyAudioOutput();
            AudioService service = new AudioService(catalog, mix, output, new MemoryAudioVolumeStore(), new UnityAudioClock(), new System.Random(1));
            try
            {
                encounter.InitializeAudio(service);
                GameCatalog gameCatalog = LoadCatalog();
                CombatSession session = new CombatSession(
                    CatalogFind.Encounter(gameCatalog, "ridge_watch"),
                    new CombatRules(),
                    0f,
                    gameCatalog,
                    new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                session.Build();
                encounter.Begin(gameCatalog, PartyModel.CreateStartingParty(gameCatalog), session);

                float timeout = 3f;
                while ((session.IsBusy || session.CurrentSide != "party" || session.Selected <= 0) && timeout > 0f)
                {
                    service.Tick(Time.unscaledDeltaTime);
                    timeout -= Time.unscaledDeltaTime;
                    yield return null;
                }

                session.Submit(CombatCommand.Confirm());
                Assert.AreEqual(0, output.CountPlaying(clip), "A ready Confirm must not play the busy rejection cue.");

                CellCoord destination;
                Assert.IsTrue(TryFirstReachable(session, out destination), "No reachable Cell.");
                Assert.IsTrue(session.TryMove(session.Selected, destination).isOk);
                Assert.IsTrue(session.IsBusy);
                session.Submit(CombatCommand.Confirm());
                Assert.AreEqual(1, output.CountPlaying(clip), "Busy Confirm should play sfx_combat_rejected through the real CombatFight.");
                encounter.TearDownFight();
            }
            finally
            {
                AssignClips(rejected, original);
            }
        }

        [UnityTest]
        public IEnumerator GivenHitOrKillMotion_WhenTurnOrOutcomeCueIsQueued_ThenNeitherPlaysUntilPresentationSettles()
        {
            yield return SceneManager.LoadSceneAsync("SampleScene");
            yield return null;
            CombatEncounter encounter = Object.FindFirstObjectByType<CombatEncounter>();
            AudioCatalog catalog = null;
            AudioMixDefinition mix = null;
#if UNITY_EDITOR
            catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioCatalog>("Assets/Runtime/Content/Audio/AudioCatalog.asset");
            mix = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioMixDefinition>("Assets/Runtime/Content/Audio/AudioMixDefinition.asset");
#endif
            Assert.IsNotNull(catalog);
            AudioCueDefinition turn = catalog.Find("sfx_combat_turn_party");
            AudioCueDefinition enemyTurn = catalog.Find("sfx_combat_turn_enemy");
            AudioCueDefinition victory = catalog.Find("sfx_combat_victory");
            AudioCueDefinition hit = catalog.Find("sfx_combat_hit");
            AudioCueDefinition killed = catalog.Find("sfx_combat_killed");
            AudioClip turnClip = AudioClip.Create("sfx_combat_turn_party", 4410, 1, 44100, false);
            AudioClip enemyTurnClip = AudioClip.Create("sfx_combat_turn_enemy", 4410, 1, 44100, false);
            AudioClip victoryClip = AudioClip.Create("sfx_combat_victory", 4410, 1, 44100, false);
            AudioClip hitClip = AudioClip.Create("sfx_combat_hit", 4410, 1, 44100, false);
            AudioClip killedClip = AudioClip.Create("sfx_combat_killed", 4410, 1, 44100, false);
            AudioClip[] turnOriginal = turn.Clips;
            AudioClip[] enemyTurnOriginal = enemyTurn.Clips;
            AudioClip[] victoryOriginal = victory.Clips;
            AudioClip[] hitOriginal = hit.Clips;
            AudioClip[] killedOriginal = killed.Clips;
            AssignClips(turn, new[] { turnClip });
            AssignClips(enemyTurn, new[] { enemyTurnClip });
            AssignClips(victory, new[] { victoryClip });
            AssignClips(hit, new[] { hitClip });
            AssignClips(killed, new[] { killedClip });
            SpyAudioOutput output = new SpyAudioOutput();
            AudioService service = new AudioService(catalog, mix, output, new MemoryAudioVolumeStore(), new UnityAudioClock(), new System.Random(1));
            try
            {
                encounter.InitializeAudio(service);
                GameCatalog gameCatalog = LoadCatalog();
                CombatSession session = new CombatSession(
                    CatalogFind.Encounter(gameCatalog, "ridge_watch"),
                    new CombatRules(),
                    0f,
                    gameCatalog,
                    new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                session.Build();
                encounter.Begin(gameCatalog, PartyModel.CreateStartingParty(gameCatalog), session);

                float timeout = 3f;
                while ((session.IsBusy || session.CurrentSide != "party" || session.Selected <= 0) && timeout > 0f)
                {
                    service.Tick(Time.unscaledDeltaTime);
                    timeout -= Time.unscaledDeltaTime;
                    yield return null;
                }

                CharacterView target = FindToughestLivingEnemy();
                Assert.IsNotNull(target);
                timeout = 12f;
                while (target.Snapshot != null && target.Snapshot.IsAlive && timeout > 0f && !target.IsHitOrKillMotionPlaying && !session.isOver)
                {
                    service.Tick(Time.unscaledDeltaTime);
                    yield return AttackOrApproach(session, target);
                    timeout -= Time.unscaledDeltaTime;
                }

                Assert.IsTrue(target.IsHitOrKillMotionPlaying, "Hit or Kill motion should be playing.");
                int turnVoices = CountClipVoices(output, turnClip) + CountClipVoices(output, enemyTurnClip);
                int generation = encounter.LastAudioGeneration;
                service.PlayAfterSettle("sfx_combat_victory", generation, "outcome:victory:" + generation);
                while (target != null && target.IsHitOrKillMotionPlaying)
                {
                    service.Tick(Time.unscaledDeltaTime);
                    Assert.IsTrue(session.IsBusy, "PresentationSettled must wait until hit and Kill motion finish.");
                    Assert.AreEqual(turnVoices, CountClipVoices(output, turnClip) + CountClipVoices(output, enemyTurnClip), "Turn cue played before hit or Kill motion settled.");
                    Assert.AreEqual(0, output.CountPlaying(victoryClip), "Outcome cue played before hit or Kill motion settled.");
                    yield return null;
                }

                timeout = 2.5f;
                while (session.IsBusy && timeout > 0f)
                {
                    service.Tick(Time.unscaledDeltaTime);
                    timeout -= Time.unscaledDeltaTime;
                    yield return null;
                }

                Assert.IsFalse(session.IsBusy);
                Assert.IsFalse(AnyHitOrKillMotionPlaying());
                service.EndCombat(generation);
                service.NotifyCombatEnded(generation);
                new OutcomeCueRouter(service).PlayFinalVictory(generation);
                Assert.AreEqual(1, output.CountPlaying(victoryClip), "Outcome cue should play only after presentation settles.");
                encounter.TearDownFight();
            }
            finally
            {
                AssignClips(turn, turnOriginal);
                AssignClips(enemyTurn, enemyTurnOriginal);
                AssignClips(victory, victoryOriginal);
                AssignClips(hit, hitOriginal);
                AssignClips(killed, killedOriginal);
            }
        }

        [UnityTest]
        public IEnumerator GivenAWalkingCharacter_WhenThePresentationClockIsHeld_ThenFootstepsStopUntilTheClockAdvances()
        {
            yield return SceneManager.LoadSceneAsync("SampleScene");
            yield return null;
            CombatEncounter encounter = Object.FindFirstObjectByType<CombatEncounter>();
            AudioCatalog catalog = null;
            AudioMixDefinition mix = null;
#if UNITY_EDITOR
            catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioCatalog>("Assets/Runtime/Content/Audio/AudioCatalog.asset");
            mix = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioMixDefinition>("Assets/Runtime/Content/Audio/AudioMixDefinition.asset");
#endif
            Assert.IsNotNull(catalog);
            AudioCueDefinition footstep = catalog.Find("sfx_combat_footstep");
            AudioClip clip = AudioClip.Create("sfx_combat_footstep", 44100, 1, 44100, false);
            AudioClip[] original = footstep.Clips;
            AssignClips(footstep, new[] { clip });
            SpyAudioOutput output = new SpyAudioOutput();
            AudioService service = new AudioService(catalog, mix, output, new MemoryAudioVolumeStore(), new UnityAudioClock(), new System.Random(1));
            FakeCombatPresentationClock clock = new FakeCombatPresentationClock();
            try
            {
                encounter.InitializeAudio(service);
                GameCatalog gameCatalog = LoadCatalog();
                CombatSession session = new CombatSession(
                    CatalogFind.Encounter(gameCatalog, "ridge_watch"),
                    new CombatRules(),
                    0f,
                    gameCatalog,
                    new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                session.Build();
                encounter.Begin(gameCatalog, PartyModel.CreateStartingParty(gameCatalog), session);

                float timeout = 3f;
                while ((session.IsBusy || session.CurrentSide != "party" || session.Selected <= 0) && timeout > 0f)
                {
                    clock.Advance(Time.unscaledDeltaTime);
                    service.Tick(Time.unscaledDeltaTime);
                    timeout -= Time.unscaledDeltaTime;
                    yield return null;
                }

                CharacterView walker = FindView(session.Selected);
                Assert.IsNotNull(walker);
                walker.SetClock(clock);
                int steps = 0;
                walker.WalkStepStarted += () => steps++;

                CellCoord destination;
                Assert.IsTrue(TryReachableAtLeast(session, 2, out destination), "Need a walk of at least two Cells.");
                Assert.IsTrue(session.TryMove(session.Selected, destination).isOk);

                timeout = 2f;
                while (steps < 1 && timeout > 0f)
                {
                    clock.Advance(0.05f);
                    service.Tick(0.05f);
                    timeout -= 0.05f;
                    yield return null;
                }

                Assert.GreaterOrEqual(steps, 1);
                Assert.GreaterOrEqual(output.CountPlaying(clip), 1);
                int heldSteps = steps;
                int heldVoices = output.CountPlaying(clip);
                clock.Hold();
                for (int i = 0; i < 8; i++)
                {
                    clock.Advance(0.05f);
                    service.Tick(0.05f);
                    yield return null;
                }

                Assert.AreEqual(heldSteps, steps, "WalkStepStarted must stop while the presentation clock is held.");
                Assert.AreEqual(heldVoices, output.CountPlaying(clip), "Footstep cues must stop while the presentation clock is held.");

                clock.Release();
                timeout = 2f;
                while (steps <= heldSteps && timeout > 0f)
                {
                    clock.Advance(0.05f);
                    service.Tick(0.05f);
                    timeout -= 0.05f;
                    yield return null;
                }

                Assert.Greater(steps, heldSteps, "Footsteps must resume when the presentation clock advances.");
                encounter.TearDownFight();
            }
            finally
            {
                AssignClips(footstep, original);
            }
        }

        [UnityTest]
        public IEnumerator GivenTheShippedCatalog_WhenSampleSceneStarts_ThenMissingClipsDoNotError()
        {
            yield return SceneManager.LoadSceneAsync("SampleScene");
            yield return null;
            AudioServiceHost host = Object.FindFirstObjectByType<AudioServiceHost>();
            Assert.IsNotNull(host);
            Assert.IsNotNull(host.Audio);
            AudioCatalog catalog = null;
#if UNITY_EDITOR
            catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioCatalog>("Assets/Runtime/Content/Audio/AudioCatalog.asset");
#endif
            Assert.IsNotNull(catalog);
            for (int i = 0; i < catalog.Cues.Length; i++)
            {
                if (catalog.Cues[i] != null)
                {
                    host.Audio.Play(catalog.Cues[i].CueId);
                }
            }

            host.Audio.PlayMusic(catalog.TownMusicCueId);
            host.Audio.PlayAmbience(catalog.TownAmbienceCueId);
            yield return null;
            Assert.AreEqual(1, Object.FindObjectsByType<AudioServiceHost>(FindObjectsSortMode.None).Length);
        }

        private static GameCatalog LoadCatalog()
        {
#if UNITY_EDITOR
            GameCatalogAsset asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameCatalogAsset>(CatalogPath);
            Assert.IsNotNull(asset);
            return asset.Create();
#else
            return new GameCatalog();
#endif
        }

        private static CharacterView FindView(int uid)
        {
            CharacterView[] views = Object.FindObjectsByType<CharacterView>(FindObjectsSortMode.None);
            for (int i = 0; i < views.Length; i++)
            {
                if (views[i].CharacterId == uid)
                {
                    return views[i];
                }
            }

            return null;
        }

        private static IEnumerator AttackOrApproach(CombatSession session, CharacterView target)
        {
            if (session.IsBusy)
            {
                yield return SettlePresentation(session);
                yield break;
            }

            if (session.CurrentSide != "party" || session.Selected <= 0 || target.Snapshot == null)
            {
                yield return null;
                yield break;
            }

            int attack = DamagingAbilityIndex(session.Snapshot(session.Selected));
            if (attack < 0)
            {
                session.Submit(CombatCommand.EndTurn());
                yield return null;
                yield break;
            }

            AbilityResult ability = session.TryAbility(session.Selected, attack, target.Snapshot.Cell);
            if (!ability.isOk)
            {
                CellCoord closer;
                if (TryClosestReachable(session, target.Snapshot.Cell, out closer))
                {
                    session.TryMove(session.Selected, closer);
                }
                else
                {
                    session.Submit(CombatCommand.EndTurn());
                }
            }

            yield return null;
        }

        private static CharacterView FindToughestLivingEnemy()
        {
            CharacterView best = null;
            int bestHealth = -1;
            CharacterView[] views = Object.FindObjectsByType<CharacterView>(FindObjectsSortMode.None);
            for (int i = 0; i < views.Length; i++)
            {
                CharacterSnapshot snapshot = views[i].Snapshot;
                if (snapshot != null && snapshot.Side == "enemy" && snapshot.IsAlive && snapshot.Health > bestHealth)
                {
                    best = views[i];
                    bestHealth = snapshot.Health;
                }
            }

            return best;
        }

        private static int CountClipVoices(SpyAudioOutput output, AudioClip clip)
        {
            int count = 0;
            for (int i = 0; i < output.Voices.Count; i++)
            {
                if (output.Voices[i].Clip == clip)
                {
                    count++;
                }
            }

            return count;
        }

        private static void AssignClips(AudioCueDefinition cue, AudioClip[] clips)
        {
            System.Reflection.FieldInfo field = typeof(AudioCueDefinition).GetField("clips", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field.SetValue(cue, clips);
        }

        private static CharacterView FindLivingEnemy()
        {
            CharacterView[] views = Object.FindObjectsByType<CharacterView>(FindObjectsSortMode.None);
            for (int i = 0; i < views.Length; i++)
            {
                CharacterSnapshot snapshot = views[i].Snapshot;
                if (snapshot != null && snapshot.Side == "enemy" && snapshot.IsAlive)
                {
                    return views[i];
                }
            }

            return null;
        }

        private static IEnumerator SettlePresentation(CombatSession session)
        {
            float timeout = 2.5f;
            while (session.IsBusy && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            if (session.IsBusy && !AnyHitOrKillMotionPlaying())
            {
                session.FinishWalk();
                session.FinishResolve();
            }

            yield return null;
        }

        private static bool AnyHitOrKillMotionPlaying()
        {
            CharacterView[] views = Object.FindObjectsByType<CharacterView>(FindObjectsSortMode.None);
            for (int i = 0; i < views.Length; i++)
            {
                if (views[i] != null && views[i].IsHitOrKillMotionPlaying)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryReachableAtLeast(CombatSession session, int minimumCost, out CellCoord cell)
        {
            foreach (KeyValuePair<CellCoord, int> reachable in session.Board().Reachable)
            {
                if (reachable.Value >= minimumCost)
                {
                    cell = reachable.Key;
                    return true;
                }
            }

            cell = CellCoord.None;
            return false;
        }

        private static bool TryFirstReachable(CombatSession session, out CellCoord cell)
        {
            foreach (KeyValuePair<CellCoord, int> reachable in session.Board().Reachable)
            {
                if (reachable.Value > 0)
                {
                    cell = reachable.Key;
                    return true;
                }
            }

            cell = CellCoord.None;
            return false;
        }

        private static string AbilityList(CharacterSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return "none";
            }

            string text = string.Empty;
            for (int i = 0; i < snapshot.Abilities.Count; i++)
            {
                if (i > 0)
                {
                    text += ",";
                }

                text += snapshot.Abilities[i].TemplateId;
            }

            return text;
        }

        private static int DamagingAbilityIndex(CharacterSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return -1;
            }

            string[] preferred = { "attack", "knives", "stab", "s3_fireball", "s3_heavy_strike" };
            for (int p = 0; p < preferred.Length; p++)
            {
                for (int i = 0; i < snapshot.Abilities.Count; i++)
                {
                    if (snapshot.Abilities[i].TemplateId == preferred[p])
                    {
                        return i;
                    }
                }
            }

            return snapshot.Abilities.Count > 0 ? 0 : -1;
        }

        private static bool TryClosestReachable(CombatSession session, CellCoord target, out CellCoord cell)
        {
            cell = CellCoord.None;
            int best = int.MaxValue;
            foreach (KeyValuePair<CellCoord, int> reachable in session.Board().Reachable)
            {
                if (reachable.Value <= 0)
                {
                    continue;
                }

                int distance = Mathf.Abs(reachable.Key.x - target.x) + Mathf.Abs(reachable.Key.z - target.z);
                if (distance < best)
                {
                    best = distance;
                    cell = reachable.Key;
                }
            }

            return best != int.MaxValue;
        }

        private sealed class PlayModeAudio
        {
            public AudioService Service;
            public UnityAudioOutput Output;
            public GameObject Root;

            public static PlayModeAudio Create(float clipSeconds = 0.4f)
            {
                PlayModeAudio audio = new PlayModeAudio();
                audio.Root = new GameObject("PlayModeAudio");
                audio.Output = audio.Root.AddComponent<UnityAudioOutput>();
                AudioClip footstep = MakeClip("sfx_combat_footstep", clipSeconds);
                AudioClip hit = MakeClip("sfx_combat_hit", clipSeconds);
                AudioClip killed = MakeClip("sfx_combat_killed", clipSeconds);
                AudioClip teleport = MakeClip("sfx_combat_teleport_arrive", clipSeconds);
                AudioClip townMusic = MakeClip("mus_town_loop", 2f);
                AudioClip townAmbience = MakeClip("amb_town_loop", 2f);
                AudioClip music = MakeClip("mus_combat_loop", 2f);
                AudioClip ambience = MakeClip("amb_combat_loop", 2f);
                AudioClip turn = MakeClip("sfx_combat_turn_party", clipSeconds);
                AudioClip enemyTurn = MakeClip("sfx_combat_turn_enemy", clipSeconds);
                AudioClip rejected = MakeClip("sfx_combat_rejected", clipSeconds);
                AudioClip pause = MakeClip("ui_combat_pause", clipSeconds);
                AudioCueDefinition[] cues =
                {
                    MakeCue("sfx_combat_footstep", AudioChannel.Sfx, footstep, AudioCueLifetime.Combat, true),
                    MakeCue("sfx_combat_hit", AudioChannel.Sfx, hit, AudioCueLifetime.Combat, false),
                    MakeCue("sfx_combat_killed", AudioChannel.Sfx, killed, AudioCueLifetime.Combat, false),
                    MakeCue("sfx_combat_teleport_arrive", AudioChannel.Sfx, teleport, AudioCueLifetime.Combat, false),
                    MakeCue("sfx_combat_turn_party", AudioChannel.Sfx, turn, AudioCueLifetime.Combat, false),
                    MakeCue("sfx_combat_turn_enemy", AudioChannel.Sfx, enemyTurn, AudioCueLifetime.Combat, false),
                    MakeCue("sfx_combat_rejected", AudioChannel.Sfx, rejected, AudioCueLifetime.Combat, false),
                    MakeCue("ui_combat_pause", AudioChannel.Ui, pause, AudioCueLifetime.Persistent, false),
                    MakeCue("mus_town_loop", AudioChannel.Music, townMusic, AudioCueLifetime.Persistent, false, true),
                    MakeCue("amb_town_loop", AudioChannel.Ambience, townAmbience, AudioCueLifetime.Persistent, false, true),
                    MakeCue("mus_combat_loop", AudioChannel.Music, music, AudioCueLifetime.Combat, false, true),
                    MakeCue("amb_combat_loop", AudioChannel.Ambience, ambience, AudioCueLifetime.Combat, false, true)
                };
                AudioCatalog catalog = ScriptableObject.CreateInstance<AudioCatalog>();
                catalog.ConfigureForTests(cues, "mus_town_loop", "amb_town_loop", "mus_adventure_loop", "amb_adventure_doors", "mus_campsite_loop", "amb_campsite_loop", "mus_combat_loop", "amb_combat_loop");
                AudioMixDefinition mix = ScriptableObject.CreateInstance<AudioMixDefinition>();
                audio.Service = new AudioService(catalog, mix, audio.Output, new MemoryAudioVolumeStore(), new UnityAudioClock(), new System.Random(1));
                audio.Service.BeginCombat();
                return audio;
            }

            public bool Heard(string cueId)
            {
                return this.FindSource(cueId) != null;
            }

            public int CountVoices(string cueId)
            {
                int count = 0;
                for (int i = 0; i < this.Output.Voices.Count; i++)
                {
                    UnityAudioVoice voice = this.Output.Voices[i];
                    if (voice.Clip != null && voice.Clip.name == cueId)
                    {
                        count++;
                    }
                }

                return count;
            }

            public AudioSource FindSource(string cueId)
            {
                for (int i = 0; i < this.Output.Voices.Count; i++)
                {
                    UnityAudioVoice voice = this.Output.Voices[i];
                    if (voice.Clip != null && voice.Clip.name == cueId && (voice.IsPlaying || voice.IsPaused))
                    {
                        return voice.Source;
                    }
                }

                return null;
            }

            public void Dispose()
            {
                if (this.Root != null)
                {
                    Object.Destroy(this.Root);
                }
            }

            private static AudioClip MakeClip(string name, float seconds)
            {
                int samples = Mathf.Max(1, Mathf.CeilToInt(seconds * 44100f));
                AudioClip clip = AudioClip.Create(name, samples, 1, 44100, false);
                clip.name = name;
                return clip;
            }

            private static AudioCueDefinition MakeCue(
                string id,
                AudioChannel channel,
                AudioClip clip,
                AudioCueLifetime lifetime,
                bool onePerOwner,
                bool loop = false)
            {
                AudioCueDefinition definition = ScriptableObject.CreateInstance<AudioCueDefinition>();
                definition.ConfigureForTests(
                    id,
                    new[] { clip },
                    channel,
                    1f,
                    true,
                    true,
                    1f,
                    1f,
                    4,
                    AudioOverflowPolicy.Drop,
                    3,
                    0f,
                    loop,
                    lifetime,
                    onePerOwner);
                return definition;
            }
        }
    }
}
