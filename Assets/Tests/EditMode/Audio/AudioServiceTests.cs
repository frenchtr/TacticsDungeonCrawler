using NUnit.Framework;
using Tactics.Runtime.Application.Audio;
using Tactics.Runtime.Infrastructure.Audio;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tactics.Tests.EditMode.Audio
{
    public class AudioServiceTests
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
        public void GivenDefaultSettings_WhenACuePlaysOnEachChannel_ThenEffectiveVolumeEqualsTheCueBaseVolume()
        {
            // Given
            AudioClip musicClip = AudioTestFactory.CreateClip("music");
            AudioClip ambienceClip = AudioTestFactory.CreateClip("ambience");
            AudioClip sfxClip = AudioTestFactory.CreateClip("sfx");
            AudioClip uiClip = AudioTestFactory.CreateClip("ui");
            AudioCatalog catalog = AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { musicClip }, loop: true),
                AudioTestFactory.CreateCue("amb_town_loop", AudioChannel.Ambience, new[] { ambienceClip }, loop: true),
                AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { sfxClip }),
                AudioTestFactory.CreateCue("ui_combat_select", AudioChannel.Ui, new[] { uiClip }));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, AudioTestFactory.CreateMix());

            // When
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.PlayAmbience("amb_town_loop");
            harness.Service.Play("sfx_combat_hit");
            harness.Service.Play("ui_combat_select");

            // Then
            Assert.AreEqual(1f, harness.Output.FindPlaying(musicClip).Volume, 0.0001f);
            Assert.AreEqual(1f, harness.Output.FindPlaying(ambienceClip).Volume, 0.0001f);
            Assert.AreEqual(1f, harness.Output.FindPlaying(sfxClip).Volume, 0.0001f);
            Assert.AreEqual(1f, harness.Output.FindPlaying(uiClip).Volume, 0.0001f);
        }

        [Test]
        public void GivenPlayingCuesOnAllChannels_WhenOneChannelVolumeChanges_ThenOnlyThatChannelChangesImmediately()
        {
            // Given
            AudioClip musicClip = AudioTestFactory.CreateClip("music");
            AudioClip ambienceClip = AudioTestFactory.CreateClip("ambience");
            AudioClip sfxClip = AudioTestFactory.CreateClip("sfx");
            AudioClip uiClip = AudioTestFactory.CreateClip("ui");
            AudioCatalog catalog = AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { musicClip }, loop: true),
                AudioTestFactory.CreateCue("amb_town_loop", AudioChannel.Ambience, new[] { ambienceClip }, loop: true),
                AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { sfxClip }),
                AudioTestFactory.CreateCue("ui_combat_select", AudioChannel.Ui, new[] { uiClip }));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, AudioTestFactory.CreateMix());
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.PlayAmbience("amb_town_loop");
            harness.Service.Play("sfx_combat_hit");
            harness.Service.Play("ui_combat_select");

            // When
            harness.Service.SetChannelVolume(AudioChannel.Sfx, 0.25f);

            // Then
            Assert.AreEqual(0.25f, harness.Output.FindPlaying(sfxClip).Volume, 0.0001f);
            Assert.AreEqual(1f, harness.Output.FindPlaying(musicClip).Volume, 0.0001f);
            Assert.AreEqual(1f, harness.Output.FindPlaying(ambienceClip).Volume, 0.0001f);
            Assert.AreEqual(1f, harness.Output.FindPlaying(uiClip).Volume, 0.0001f);
        }

        [Test]
        public void GivenPlayingCuesOnAllChannels_WhenMasterVolumeChanges_ThenAllFourChannelsChange()
        {
            // Given
            AudioClip musicClip = AudioTestFactory.CreateClip("music");
            AudioClip ambienceClip = AudioTestFactory.CreateClip("ambience");
            AudioClip sfxClip = AudioTestFactory.CreateClip("sfx");
            AudioClip uiClip = AudioTestFactory.CreateClip("ui");
            AudioCatalog catalog = AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { musicClip }, loop: true),
                AudioTestFactory.CreateCue("amb_town_loop", AudioChannel.Ambience, new[] { ambienceClip }, loop: true),
                AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { sfxClip }),
                AudioTestFactory.CreateCue("ui_combat_select", AudioChannel.Ui, new[] { uiClip }));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, AudioTestFactory.CreateMix());
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.PlayAmbience("amb_town_loop");
            harness.Service.Play("sfx_combat_hit");
            harness.Service.Play("ui_combat_select");

            // When
            harness.Service.MasterVolume = 0.5f;

            // Then
            Assert.AreEqual(0.5f, harness.Output.FindPlaying(musicClip).Volume, 0.0001f);
            Assert.AreEqual(0.5f, harness.Output.FindPlaying(ambienceClip).Volume, 0.0001f);
            Assert.AreEqual(0.5f, harness.Output.FindPlaying(sfxClip).Volume, 0.0001f);
            Assert.AreEqual(0.5f, harness.Output.FindPlaying(uiClip).Volume, 0.0001f);
        }

        [Test]
        public void GivenVolumeOutsideZeroToOne_WhenSet_ThenTheValueIsClamped()
        {
            // Given
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(
                AudioTestFactory.CreateCatalog(),
                AudioTestFactory.CreateMix());

            // When
            harness.Service.MasterVolume = 1.4f;
            harness.Service.SetChannelVolume(AudioChannel.Ui, -0.2f);

            // Then
            Assert.AreEqual(1f, harness.Service.MasterVolume);
            Assert.AreEqual(0f, harness.Service.GetChannelVolume(AudioChannel.Ui));
        }

        [Test]
        public void GivenChangedVolumes_WhenANewServiceLoadsTheSameStore_ThenTheVolumesPersist()
        {
            // Given
            MemoryAudioVolumeStore store = new MemoryAudioVolumeStore();
            AudioTestFactory.ServiceHarness first = AudioTestFactory.CreateHarness(
                AudioTestFactory.CreateCatalog(),
                AudioTestFactory.CreateMix(),
                store);
            first.Service.MasterVolume = 0.4f;
            first.Service.SetChannelVolume(AudioChannel.Music, 0.3f);
            first.Service.SetChannelVolume(AudioChannel.Ambience, 0.2f);
            first.Service.SetChannelVolume(AudioChannel.Sfx, 0.6f);
            first.Service.SetChannelVolume(AudioChannel.Ui, 0.7f);
            first.Service.FlushVolumes();

            // When
            AudioTestFactory.ServiceHarness second = AudioTestFactory.CreateHarness(
                AudioTestFactory.CreateCatalog(),
                AudioTestFactory.CreateMix(),
                store);

            // Then
            Assert.AreEqual(0.4f, second.Service.MasterVolume);
            Assert.AreEqual(0.3f, second.Service.GetChannelVolume(AudioChannel.Music));
            Assert.AreEqual(0.2f, second.Service.GetChannelVolume(AudioChannel.Ambience));
            Assert.AreEqual(0.6f, second.Service.GetChannelVolume(AudioChannel.Sfx));
            Assert.AreEqual(0.7f, second.Service.GetChannelVolume(AudioChannel.Ui));
        }

        [Test]
        public void GivenACueWithSeveralClips_WhenItPlaysRepeatedly_ThenClipsVaryWithoutImmediateRepeatsAndPitchStaysInRange()
        {
            // Given
            AudioClip first = AudioTestFactory.CreateClip("hit_a");
            AudioClip second = AudioTestFactory.CreateClip("hit_b");
            AudioClip third = AudioTestFactory.CreateClip("hit_c");
            AudioCueDefinition cue = AudioTestFactory.CreateCue(
                "sfx_combat_hit",
                AudioChannel.Sfx,
                new[] { first, second, third },
                maxCopies: 8,
                retrigger: 0f,
                pitchMin: 0.9f,
                pitchMax: 1.1f);
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(
                AudioTestFactory.CreateCatalog(cue),
                AudioTestFactory.CreateMix());

            // When
            AudioClip previous = null;
            bool sawDifferentClip = false;
            for (int i = 0; i < 8; i++)
            {
                harness.Service.Play("sfx_combat_hit");
                FakeAudioVoice voice = harness.Output.Voices[harness.Output.Voices.Count - 1];
                Assert.GreaterOrEqual(voice.Pitch, 0.9f);
                Assert.LessOrEqual(voice.Pitch, 1.1f);
                if (previous != null)
                {
                    Assert.AreNotEqual(previous, voice.Clip);
                    sawDifferentClip = true;
                }

                previous = voice.Clip;
                AudioTestFactory.Tick(harness, 0.3f);
            }

            // Then
            Assert.IsTrue(sawDifferentClip);
        }

        [Test]
        public void GivenAMusicTrack_WhenAnotherIsRequested_ThenBothCrossfade()
        {
            // Given
            AudioClip town = AudioTestFactory.CreateClip("town", 2f);
            AudioClip combat = AudioTestFactory.CreateClip("combat", 2f);
            AudioCatalog catalog = AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { town }, loop: true),
                AudioTestFactory.CreateCue("mus_combat_loop", AudioChannel.Music, new[] { combat }, loop: true));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, AudioTestFactory.CreateMix(crossfade: 1f));
            harness.Service.PlayMusic("mus_town_loop");

            // When
            harness.Service.PlayMusic("mus_combat_loop");
            AudioTestFactory.Tick(harness, 0.5f);

            // Then
            FakeAudioVoice townVoice = harness.Output.FindPlaying(town);
            FakeAudioVoice combatVoice = harness.Output.FindPlaying(combat);
            Assert.IsNotNull(townVoice);
            Assert.IsNotNull(combatVoice);
            Assert.Greater(townVoice.Volume, 0.1f);
            Assert.Less(townVoice.Volume, 0.9f);
            Assert.Greater(combatVoice.Volume, 0.1f);
            Assert.Less(combatVoice.Volume, 0.9f);
        }

        [Test]
        public void GivenAPlayingMusicTrack_WhenTheSameTrackIsRequestedAgain_ThenItDoesNotRestart()
        {
            // Given
            AudioClip town = AudioTestFactory.CreateClip("town", 2f);
            AudioCatalog catalog = AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { town }, loop: true));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, AudioTestFactory.CreateMix());
            harness.Service.PlayMusic("mus_town_loop");
            AudioTestFactory.Tick(harness, 0.4f);
            float timeBefore = harness.Output.FindPlaying(town).Time;
            int voicesBefore = harness.Output.CountPlaying(town);

            // When
            harness.Service.PlayMusic("mus_town_loop");

            // Then
            Assert.AreEqual(voicesBefore, harness.Output.CountPlaying(town));
            Assert.AreEqual(timeBefore, harness.Output.FindPlaying(town).Time, 0.0001f);
        }

        [Test]
        public void GivenACueAtItsConcurrentLimit_WhenAnotherRequestArrives_ThenTheExtraIsDropped()
        {
            // Given
            AudioClip clip = AudioTestFactory.CreateClip("hit", 1f);
            AudioCueDefinition cue = AudioTestFactory.CreateCue(
                "sfx_combat_hit",
                AudioChannel.Sfx,
                new[] { clip },
                maxCopies: 2,
                retrigger: 0f,
                randomPick: false);
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(
                AudioTestFactory.CreateCatalog(cue),
                AudioTestFactory.CreateMix());
            harness.Service.Play("sfx_combat_hit");
            harness.Service.Play("sfx_combat_hit");

            // When
            harness.Service.Play("sfx_combat_hit");

            // Then
            Assert.AreEqual(2, harness.Output.CountPlaying(clip));
        }

        [Test]
        public void GivenTheRejectedActionCue_WhenItRepeats_ThenItRestartsAsOneVoice()
        {
            // Given
            AudioClip clip = AudioTestFactory.CreateClip("reject", 1f);
            AudioCueDefinition cue = AudioTestFactory.CreateCue(
                "sfx_combat_rejected",
                AudioChannel.Sfx,
                new[] { clip },
                baseVolume: 0.5f,
                maxCopies: 1,
                overflow: AudioOverflowPolicy.RestartOldest,
                rank: 2,
                retrigger: 0f);
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(
                AudioTestFactory.CreateCatalog(cue),
                AudioTestFactory.CreateMix());
            harness.Service.Play("sfx_combat_rejected");
            AudioTestFactory.Tick(harness, 0.2f);

            // When
            harness.Service.Play("sfx_combat_rejected");

            // Then
            Assert.AreEqual(1, harness.Output.CountPlaying(clip));
            Assert.AreEqual(0f, harness.Output.FindPlaying(clip).Time, 0.0001f);
            Assert.AreEqual(0.5f, harness.Output.FindPlaying(clip).Volume, 0.0001f);
        }

        [Test]
        public void GivenAKilledCuePlayingAndManyHits_ThenTheKilledCueIsNotStoppedAndNoLowerRankedHitMasksIt()
        {
            // Given
            AudioClip killedClip = AudioTestFactory.CreateClip("killed", 1f);
            AudioClip hitClip = AudioTestFactory.CreateClip("hit", 1f);
            AudioCatalog catalog = AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("sfx_combat_killed", AudioChannel.Sfx, new[] { killedClip }, maxCopies: 2, rank: 1, retrigger: 0f),
                AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { hitClip }, maxCopies: 8, rank: 2, retrigger: 0f));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, AudioTestFactory.CreateMix(voiceLimit: 3));
            harness.Service.BeginCombat();
            harness.Service.Play("sfx_combat_killed", 7);

            // When
            harness.Service.Play("sfx_combat_hit", 1);
            harness.Service.Play("sfx_combat_hit", 2);
            harness.Service.Play("sfx_combat_hit", 3);
            harness.Service.Play("sfx_combat_hit", 4);

            // Then
            Assert.AreEqual(1, harness.Output.CountPlaying(killedClip));
            Assert.IsTrue(harness.Output.FindPlaying(killedClip).IsPlaying);
        }

        [Test]
        public void GivenALethalHit_WhenTheKilledCuePlays_ThenALaterHitForThatCharacterIsDropped()
        {
            // Given
            AudioClip killedClip = AudioTestFactory.CreateClip("killed", 1f);
            AudioClip hitClip = AudioTestFactory.CreateClip("hit", 1f);
            AudioCatalog catalog = AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("sfx_combat_killed", AudioChannel.Sfx, new[] { killedClip }, rank: 1, retrigger: 0f),
                AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { hitClip }, rank: 2, retrigger: 0f));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, AudioTestFactory.CreateMix());
            harness.Service.BeginCombat();
            harness.Service.Play("sfx_combat_hit", 4);

            // When
            harness.Service.Play("sfx_combat_killed", 4);
            harness.Service.Play("sfx_combat_hit", 4);

            // Then
            Assert.AreEqual(1, harness.Output.CountPlaying(killedClip));
            Assert.AreEqual(0, harness.Output.CountPlaying(hitClip));
        }

        [Test]
        public void GivenMusicAndAmbience_WhenARankOneCueStartsAndEnds_ThenBothDipByFourDbAndRecover()
        {
            // Given
            AudioClip musicClip = AudioTestFactory.CreateClip("music", 2f);
            AudioClip ambienceClip = AudioTestFactory.CreateClip("ambience", 2f);
            AudioClip killedClip = AudioTestFactory.CreateClip("killed", 0.2f);
            AudioCatalog catalog = AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { musicClip }, loop: true),
                AudioTestFactory.CreateCue("amb_town_loop", AudioChannel.Ambience, new[] { ambienceClip }, loop: true),
                AudioTestFactory.CreateCue("sfx_combat_killed", AudioChannel.Sfx, new[] { killedClip }, rank: 1, retrigger: 0f));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, AudioTestFactory.CreateMix());
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.PlayAmbience("amb_town_loop");
            float expectedDuck = AudioMath.DbToLinear(4f);

            // When
            harness.Service.Play("sfx_combat_killed");
            AudioTestFactory.Tick(harness, 0.05f);

            // Then
            Assert.AreEqual(expectedDuck, harness.Output.FindPlaying(musicClip).Volume, 0.02f);
            Assert.AreEqual(expectedDuck, harness.Output.FindPlaying(ambienceClip).Volume, 0.02f);

            AudioTestFactory.Tick(harness, 0.2f);
            AudioTestFactory.Tick(harness, 0.4f);
            Assert.AreEqual(1f, harness.Output.FindPlaying(musicClip).Volume, 0.02f);
            Assert.AreEqual(1f, harness.Output.FindPlaying(ambienceClip).Volume, 0.02f);
        }

        [Test]
        public void GivenOverlappingRankOneCues_WhenBothPlay_ThenMusicDipsOnlyOnce()
        {
            // Given
            AudioClip musicClip = AudioTestFactory.CreateClip("music", 2f);
            AudioClip first = AudioTestFactory.CreateClip("killed_a", 1f);
            AudioClip second = AudioTestFactory.CreateClip("victory", 1f);
            AudioCatalog catalog = AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { musicClip }, loop: true),
                AudioTestFactory.CreateCue("sfx_combat_killed", AudioChannel.Sfx, new[] { first }, rank: 1, retrigger: 0f, maxCopies: 2),
                AudioTestFactory.CreateCue("sfx_combat_victory", AudioChannel.Sfx, new[] { second }, rank: 1, retrigger: 0f));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, AudioTestFactory.CreateMix());
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.Play("sfx_combat_killed");
            AudioTestFactory.Tick(harness, 0.05f);
            float ducked = harness.Output.FindPlaying(musicClip).Volume;

            // When
            harness.Service.Play("sfx_combat_victory");
            AudioTestFactory.Tick(harness, 0.05f);

            // Then
            Assert.AreEqual(ducked, harness.Output.FindPlaying(musicClip).Volume, 0.02f);
            Assert.AreEqual(AudioMath.DbToLinear(4f), harness.Output.FindPlaying(musicClip).Volume, 0.02f);
        }

        [Test]
        public void GivenPlayingCombatUiMusicAndAmbience_WhenCombatPausesAndResumes_ThenCombatCuesResumeFromPauseAndBedsContinueAtThePauseLevel()
        {
            // Given
            AudioClip combatClip = AudioTestFactory.CreateClip("combat_sfx", 2f);
            AudioClip uiClip = AudioTestFactory.CreateClip("ui", 2f);
            AudioClip musicClip = AudioTestFactory.CreateClip("music", 2f);
            AudioClip ambienceClip = AudioTestFactory.CreateClip("ambience", 2f);
            AudioCatalog catalog = AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { combatClip }, lifetime: AudioCueLifetime.Combat, retrigger: 0f),
                AudioTestFactory.CreateCue("ui_combat_pause", AudioChannel.Ui, new[] { uiClip }, retrigger: 0f),
                AudioTestFactory.CreateCue("mus_combat_loop", AudioChannel.Music, new[] { musicClip }, loop: true, lifetime: AudioCueLifetime.Combat),
                AudioTestFactory.CreateCue("amb_combat_loop", AudioChannel.Ambience, new[] { ambienceClip }, loop: true, lifetime: AudioCueLifetime.Combat));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, AudioTestFactory.CreateMix());
            harness.Service.BeginCombat();
            harness.Service.Play("sfx_combat_hit");
            harness.Service.Play("ui_combat_pause");
            harness.Service.PlayMusic("mus_combat_loop");
            harness.Service.PlayAmbience("amb_combat_loop");
            AudioTestFactory.Tick(harness, 0.1f);
            float combatTime = harness.Output.FindPlaying(combatClip).Time;
            float uiTime = harness.Output.FindPlaying(uiClip).Time;

            // When
            harness.Service.PauseCombat();
            AudioTestFactory.Tick(harness, 0.2f);

            // Then
            Assert.AreEqual(combatTime, harness.Output.FindPlaying(combatClip).Time, 0.0001f);
            Assert.Greater(harness.Output.FindPlaying(uiClip).Time, uiTime);
            Assert.AreEqual(AudioMath.DbToLinear(6f), harness.Output.FindPlaying(musicClip).Volume, 0.02f);
            Assert.AreEqual(AudioMath.DbToLinear(6f), harness.Output.FindPlaying(ambienceClip).Volume, 0.02f);

            harness.Service.ResumeCombat();
            AudioTestFactory.Tick(harness, 0.1f);
            Assert.Greater(harness.Output.FindPlaying(combatClip).Time, combatTime);
            AudioTestFactory.Tick(harness, 0.1f);
            Assert.AreEqual(1f, harness.Output.FindPlaying(musicClip).Volume, 0.02f);
            Assert.AreEqual(1f, harness.Output.FindPlaying(ambienceClip).Volume, 0.02f);
        }

        [Test]
        public void GivenPause_WhenTwoTenthsOfASecondPass_ThenMusicAndAmbienceReachMinusSixDb()
        {
            // Given
            AudioClip musicClip = AudioTestFactory.CreateClip("music", 2f);
            AudioClip ambienceClip = AudioTestFactory.CreateClip("ambience", 2f);
            AudioCatalog catalog = AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { musicClip }, loop: true),
                AudioTestFactory.CreateCue("amb_town_loop", AudioChannel.Ambience, new[] { ambienceClip }, loop: true));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, AudioTestFactory.CreateMix());
            harness.Service.BeginCombat();
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.PlayAmbience("amb_town_loop");

            // When
            harness.Service.PauseCombat();
            AudioTestFactory.Tick(harness, 0.2f);

            // Then
            Assert.AreEqual(AudioMath.DbToLinear(6f), harness.Output.FindPlaying(musicClip).Volume, 0.02f);
            Assert.AreEqual(AudioMath.DbToLinear(6f), harness.Output.FindPlaying(ambienceClip).Volume, 0.02f);
        }

        [Test]
        public void GivenPausedBeds_WhenResumeFadesForTwoTenthsOfASecond_ThenMusicAndAmbienceReturnToBaseline()
        {
            // Given
            AudioClip musicClip = AudioTestFactory.CreateClip("music", 2f);
            AudioClip ambienceClip = AudioTestFactory.CreateClip("ambience", 2f);
            AudioCatalog catalog = AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { musicClip }, loop: true),
                AudioTestFactory.CreateCue("amb_town_loop", AudioChannel.Ambience, new[] { ambienceClip }, loop: true));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, AudioTestFactory.CreateMix());
            harness.Service.BeginCombat();
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.PlayAmbience("amb_town_loop");
            harness.Service.PauseCombat();
            AudioTestFactory.Tick(harness, 0.2f);

            // When
            harness.Service.ResumeCombat();
            AudioTestFactory.Tick(harness, 0.2f);

            // Then
            Assert.AreEqual(1f, harness.Output.FindPlaying(musicClip).Volume, 0.02f);
            Assert.AreEqual(1f, harness.Output.FindPlaying(ambienceClip).Volume, 0.02f);
        }

        [Test]
        public void GivenTunedPauseValues_WhenCombatPauses_ThenAttenuationAndFadeComeFromTheMixAsset()
        {
            // Given
            AudioClip musicClip = AudioTestFactory.CreateClip("music", 2f);
            AudioCatalog catalog = AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { musicClip }, loop: true));
            AudioMixDefinition mix = AudioTestFactory.CreateMix(pauseDb: 3f, pauseFade: 0.1f);
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, mix);
            harness.Service.BeginCombat();
            harness.Service.PlayMusic("mus_town_loop");

            // When
            harness.Service.PauseCombat();
            AudioTestFactory.Tick(harness, 0.1f);

            // Then
            Assert.AreEqual(3f, mix.PauseAttenuationDb);
            Assert.AreEqual(0.1f, mix.PauseFadeSeconds);
            Assert.AreEqual(AudioMath.DbToLinear(3f), harness.Output.FindPlaying(musicClip).Volume, 0.02f);
        }

        [Test]
        public void GivenPauseDuckAndRankOneDuck_WhenBothApply_ThenTheLargerAttenuationIsUsed()
        {
            // Given
            AudioClip musicClip = AudioTestFactory.CreateClip("music", 2f);
            AudioClip killedClip = AudioTestFactory.CreateClip("killed", 1f);
            AudioCatalog catalog = AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { musicClip }, loop: true),
                AudioTestFactory.CreateCue("sfx_combat_killed", AudioChannel.Sfx, new[] { killedClip }, rank: 1, retrigger: 0f, lifetime: AudioCueLifetime.Combat));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, AudioTestFactory.CreateMix());
            harness.Service.BeginCombat();
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.Play("sfx_combat_killed");
            AudioTestFactory.Tick(harness, 0.05f);
            Assert.AreEqual(AudioMath.DbToLinear(4f), harness.Output.FindPlaying(musicClip).Volume, 0.02f);

            // When
            harness.Service.PauseCombat();
            AudioTestFactory.Tick(harness, 0.2f);

            // Then
            Assert.AreEqual(AudioMath.DbToLinear(6f), harness.Output.FindPlaying(musicClip).Volume, 0.02f);
            Assert.AreNotEqual(AudioMath.DbToLinear(10f), harness.Output.FindPlaying(musicClip).Volume);
        }

        [Test]
        public void GivenPlayingAndPendingCombatCues_WhenCombatTearsDown_ThenAllStopAndANewEncounterPlaysNormally()
        {
            // Given
            AudioClip clip = AudioTestFactory.CreateClip("hit", 2f);
            AudioCueDefinition cue = AudioTestFactory.CreateCue(
                "sfx_combat_hit",
                AudioChannel.Sfx,
                new[] { clip },
                lifetime: AudioCueLifetime.Combat,
                retrigger: 0f);
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(
                AudioTestFactory.CreateCatalog(cue),
                AudioTestFactory.CreateMix());
            int generation = harness.Service.BeginCombat();
            harness.Service.Play("sfx_combat_hit");
            harness.Service.PauseCombat();
            harness.Service.Play("sfx_combat_hit");

            // When
            harness.Service.EndCombat(generation);

            // Then
            Assert.AreEqual(0, harness.Output.CountPlaying(clip));
            harness.Service.Play("sfx_combat_hit");
            Assert.AreEqual(0, harness.Output.CountPlaying(clip));

            int next = harness.Service.BeginCombat();
            Assert.AreNotEqual(generation, next);
            harness.Service.Play("sfx_combat_hit");
            Assert.AreEqual(1, harness.Output.CountPlaying(clip));
        }

        [Test]
        public void GivenAnUnknownCue_WhenRequested_ThenOneWarningIsLoggedAndNothingPlays()
        {
            // Given
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(
                AudioTestFactory.CreateCatalog(),
                AudioTestFactory.CreateMix());
            LogAssert.Expect(LogType.Warning, "Unknown audio cue 'missing_cue'. Playing nothing.");

            // When
            harness.Service.Play("missing_cue");
            harness.Service.Play("missing_cue");

            // Then
            Assert.AreEqual(0, harness.Output.Voices.Count);
        }

        [Test]
        public void GivenAnEmptyClipList_WhenRequested_ThenOneWarningIsLoggedAndNothingPlays()
        {
            // Given
            AudioCueDefinition cue = AudioTestFactory.CreateCue("sfx_combat_miss", AudioChannel.Sfx, new AudioClip[0]);
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(
                AudioTestFactory.CreateCatalog(cue),
                AudioTestFactory.CreateMix());
            LogAssert.Expect(LogType.Warning, "Audio cue 'sfx_combat_miss' has no clip. Playing nothing.");

            // When
            harness.Service.Play("sfx_combat_miss");
            harness.Service.Play("sfx_combat_miss");

            // Then
            Assert.AreEqual(0, harness.Output.Voices.Count);
        }

        [Test]
        public void GivenNoCatalog_WhenACueIsRequested_ThenOneWarningIsLoggedAndNothingPlaysOrThrows()
        {
            // Given
            FakeAudioOutput output = new FakeAudioOutput();
            AudioService service = new AudioService(
                null,
                AudioTestFactory.CreateMix(),
                output,
                new MemoryAudioVolumeStore(),
                new FakeAudioClock(),
                new System.Random(1));
            LogAssert.Expect(LogType.Warning, "Audio catalog is missing. Audio requests stay silent.");

            // When
            Assert.DoesNotThrow(() => service.Play("sfx_combat_hit"));
            Assert.DoesNotThrow(() => service.Play("sfx_combat_killed"));

            // Then
            Assert.AreEqual(0, output.Voices.Count);
        }

        [Test]
        public void GivenAMissCueWithNoClip_WhenRequested_ThenTheServiceStaysSilent()
        {
            // Given
            AudioCueDefinition cue = AudioTestFactory.CreateCue("sfx_combat_miss", AudioChannel.Sfx, new AudioClip[0], rank: 2);
            cue.ConfigureForTests(
                "sfx_combat_miss",
                new AudioClip[0],
                AudioChannel.Sfx,
                1f,
                true,
                true,
                1f,
                1f,
                4,
                AudioOverflowPolicy.Drop,
                2,
                0.05f,
                false,
                AudioCueLifetime.Combat,
                false,
                true);
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(
                AudioTestFactory.CreateCatalog(cue),
                AudioTestFactory.CreateMix());

            // When
            harness.Service.Play("sfx_combat_miss");
            harness.Service.Play("sfx_combat_miss");

            // Then
            Assert.AreEqual(0, harness.Output.Voices.Count);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
