using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Audio;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Infrastructure.Audio;
using Tactics.Runtime.Presentation;
using Tactics.Runtime.Presentation.Audio;
using Tactics.Tests.EditMode.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tactics.Tests.EditMode.Audio
{
    public class AudioQaContractTests
    {
        private readonly List<string> warnings = new List<string>();
        private readonly List<Object> owned = new List<Object>();
        private float previousTimeScale;
        private bool previousListenerPause;
        private float previousListenerVolume;
        private PlayerPrefsSnapshot prefs;

        [SetUp]
        public void SetUp()
        {
            this.warnings.Clear();
            this.owned.Clear();
            this.previousTimeScale = Time.timeScale;
            this.previousListenerPause = AudioListener.pause;
            this.previousListenerVolume = AudioListener.volume;
            this.prefs = PlayerPrefsSnapshot.Capture();
            UnityEngine.Application.logMessageReceived += this.OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Application.logMessageReceived -= this.OnLog;
            Time.timeScale = this.previousTimeScale;
            AudioListener.pause = this.previousListenerPause;
            AudioListener.volume = this.previousListenerVolume;
            this.prefs.Restore();
            for (int i = 0; i < this.owned.Count; i++)
            {
                if (this.owned[i] != null)
                {
                    Object.DestroyImmediate(this.owned[i]);
                }
            }
        }

        [Test]
        public void C01_GivenAValidService_WhenPublicMembersAreCalled_ThenNoneThrow()
        {
            AudioTestFactory.ServiceHarness harness = this.CreateDefaultHarness();
            Assert.DoesNotThrow(() =>
            {
                harness.Service.Play("sfx_combat_hit");
                harness.Service.Play("sfx_combat_hit", 3);
                harness.Service.PlayMusic("mus_town_loop");
                harness.Service.PlayAmbience("amb_town_loop");
                harness.Service.StopMusic();
                harness.Service.StopAmbience();
                harness.Service.MasterVolume = 0.8f;
                harness.Service.SetChannelVolume(AudioChannel.Sfx, 0.7f);
                Assert.AreEqual(0.8f, harness.Service.MasterVolume);
                Assert.AreEqual(0.7f, harness.Service.GetChannelVolume(AudioChannel.Sfx));
                int generation = harness.Service.BeginCombat();
                harness.Service.PauseCombat();
                harness.Service.ResumeCombat();
                harness.Service.PlayAfterSettle("sfx_combat_turn_party", generation, "turn:" + generation + ":1");
                harness.Service.EndCombat(generation);
            });
        }

        [Test]
        public void C02_GivenSampleScene_WhenCompositionIsInspected_ThenOneApplicationOwnsTheAudioReferences()
        {
            string scene = File.ReadAllText("Assets/Scenes/SampleScene.unity");
            Assert.AreEqual(1, CountOccurrences(scene, "Tactics.Runtime.Presentation.Application"));
            StringAssert.Contains("audioCatalog:", scene);
            StringAssert.Contains("audioMix:", scene);
            StringAssert.Contains("audioServicePrefab:", scene);
            Assert.IsFalse(File.ReadAllText("Assets/Runtime/Presentation/Application/Application.cs").Contains("static AudioService"));
        }

        [Test]
        public void C03_GivenCombatWithoutAnAudioService_WhenFightLifecycleRuns_ThenNothingThrows()
        {
            CombatTestWorld world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Assert.DoesNotThrow(() =>
            {
                Character acting = world.SelectedCharacter();
                world.Session.TryMove(acting.Uid, FirstReachable(world, acting.Uid));
                world.Session.FinishWalk();
            });
        }

        [Test]
        public void C04_GivenACueDefinition_WhenPlayIsCalledWithItsId_ThenOneVoiceUsesTheCueChannelAndBaseVolume()
        {
            AudioClip clip = this.Own(AudioTestFactory.CreateClip("hit"));
            AudioCueDefinition cue = this.Own(AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { clip }, baseVolume: 1f));
            AudioTestFactory.ServiceHarness harness = this.Harness(cue);
            harness.Service.Play("sfx_combat_hit");
            Assert.AreEqual(1, harness.Output.CountPlaying(clip));
            Assert.AreEqual(1f, harness.Output.FindPlaying(clip).Volume, 0.005f);
        }

        [Test]
        public void C05_GivenGameplayAndPresentationCode_WhenSearched_ThenOnlyCueDefinitionsReferenceClips()
        {
            string[] roots =
            {
                "Assets/Runtime/Presentation",
                "Assets/Runtime/Application",
                "Assets/Runtime/Domain"
            };
            for (int r = 0; r < roots.Length; r++)
            {
                foreach (string file in Directory.GetFiles(roots[r], "*.cs", SearchOption.AllDirectories))
                {
                    string text = File.ReadAllText(file);
                    Assert.IsFalse(text.Contains("AudioClip"), file);
                    Assert.IsFalse(text.Contains("PlayClipAtPoint"), file);
                    Assert.IsFalse(text.Contains("Resources.Load<AudioClip>"), file);
                }
            }
        }

        [Test]
        public void C06_GivenACueBaseVolumeOfPointFour_WhenItPlays_ThenVoiceVolumeFollowsThatData()
        {
            AudioClip clip = this.Own(AudioTestFactory.CreateClip("quiet"));
            AudioCueDefinition cue = this.Own(AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { clip }, baseVolume: 0.4f));
            AudioTestFactory.ServiceHarness harness = this.Harness(cue);
            harness.Service.Play("sfx_combat_hit");
            Assert.AreEqual(0.4f, harness.Output.FindPlaying(clip).Volume, 0.005f);
        }

        [Test]
        public void C07_GivenAnUnknownCue_WhenRequestedThreeTimes_ThenOneWarningIsLoggedAndNothingPlays()
        {
            AudioCatalog catalog = this.Own(AudioTestFactory.CreateCatalog());
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, this.Own(AudioTestFactory.CreateMix()));
            harness.Service.Play("missing_cue");
            harness.Service.Play("missing_cue");
            harness.Service.Play("missing_cue");
            Assert.AreEqual(0, harness.Output.Voices.Count);
            Assert.AreEqual(1, this.CountWarningsContaining("missing_cue"));
        }

        [Test]
        public void C08_GivenEmptyOrNullClipLists_WhenRequestedTwice_ThenOneWarningPerCueIsLogged()
        {
            AudioCueDefinition empty = this.Own(AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new AudioClip[0]));
            AudioCueDefinition nulls = this.Own(AudioTestFactory.CreateCue("sfx_combat_start", AudioChannel.Sfx, new AudioClip[] { null }));
            AudioTestFactory.ServiceHarness harness = this.Harness(empty, nulls);
            harness.Service.Play("sfx_combat_hit");
            harness.Service.Play("sfx_combat_hit");
            harness.Service.Play("sfx_combat_start");
            harness.Service.Play("sfx_combat_start");
            Assert.AreEqual(0, harness.Output.Voices.Count);
            Assert.AreEqual(1, this.CountWarningsContaining("sfx_combat_hit"));
            Assert.AreEqual(1, this.CountWarningsContaining("sfx_combat_start"));
        }

        [Test]
        public void C09_GivenNoCatalog_WhenCuesAreRequested_ThenOneWarningIsLoggedAndNothingPlays()
        {
            SpyAudioOutput output = new SpyAudioOutput();
            AudioService service = new AudioService(null, this.Own(AudioTestFactory.CreateMix()), output, new MemoryAudioVolumeStore(), new FakeAudioClock(), new System.Random(1));
            service.Play("sfx_combat_hit");
            service.PlayMusic("mus_town_loop");
            service.PlayAmbience("amb_town_loop");
            Assert.AreEqual(0, output.Voices.Count);
            Assert.AreEqual(1, this.CountWarningsContaining("catalog"));
        }

        [Test]
        public void C10_GivenTheCommittedMissSlot_WhenRequested_ThenNothingPlaysAndNoWarningIsLogged()
        {
            AudioCatalog catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>("Assets/Runtime/Content/Audio/AudioCatalog.asset");
            AudioCueDefinition miss = catalog.Find("sfx_combat_miss");
            Assert.IsNotNull(miss);
            Assert.IsTrue(miss.IntentionallySilent);
            SpyAudioOutput output = new SpyAudioOutput();
            AudioService service = new AudioService(catalog, AssetDatabase.LoadAssetAtPath<AudioMixDefinition>("Assets/Runtime/Content/Audio/AudioMixDefinition.asset"), output, new MemoryAudioVolumeStore(), new FakeAudioClock(), new System.Random(1));
            service.Play("sfx_combat_miss");
            service.Play("sfx_combat_miss", 4);
            service.Play("sfx_combat_miss");
            Assert.AreEqual(0, output.Voices.Count);
            Assert.AreEqual(0, this.CountWarningsContaining("sfx_combat_miss"));
            string fight = File.ReadAllText("Assets/Runtime/Presentation/Combat/CombatFight.cs");
            Assert.IsFalse(fight.Contains("sfx_combat_miss"));
        }

        [Test]
        public void C11_GivenTheShippedCatalog_WhenEveryCueIsRequested_ThenNothingThrowsAndMissStaysSilent()
        {
            AudioCatalog catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>("Assets/Runtime/Content/Audio/AudioCatalog.asset");
            AudioMixDefinition mix = AssetDatabase.LoadAssetAtPath<AudioMixDefinition>("Assets/Runtime/Content/Audio/AudioMixDefinition.asset");
            SpyAudioOutput output = new SpyAudioOutput();
            AudioService service = new AudioService(catalog, mix, output, new MemoryAudioVolumeStore(), new FakeAudioClock(), new System.Random(1));
            Assert.DoesNotThrow(() =>
            {
                for (int i = 0; i < catalog.Cues.Length; i++)
                {
                    service.Play(catalog.Cues[i].CueId);
                }

                service.PlayMusic(catalog.TownMusicCueId);
                service.PlayAmbience(catalog.TownAmbienceCueId);
                service.PlayMusic(catalog.CombatMusicCueId);
                service.PlayAmbience(catalog.CombatAmbienceCueId);
            });
            Assert.Greater(output.Voices.Count, 0);
            Assert.AreEqual(0, this.CountWarningsContaining("has no clip"));
            Assert.AreEqual(0, this.CountWarningsContaining("sfx_combat_miss"));
            AudioCueDefinition miss = catalog.Find("sfx_combat_miss");
            Assert.IsTrue(miss.IntentionallySilent);
            Assert.AreEqual(0, miss.Clips.Length);
        }

        [Test]
        public void C12_GivenADuplicateCueId_WhenTheCatalogLoads_ThenTheDuplicateIsReportedOnceAndTheFirstDefinitionIsUsed()
        {
            AudioClip firstClip = this.Own(AudioTestFactory.CreateClip("first"));
            AudioClip secondClip = this.Own(AudioTestFactory.CreateClip("second"));
            AudioCueDefinition first = this.Own(AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { firstClip }));
            AudioCueDefinition second = this.Own(AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { secondClip }));
            AudioCatalog catalog = this.Own(AudioTestFactory.CreateCatalog(first, second));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, this.Own(AudioTestFactory.CreateMix()));
            harness.Service.Play("sfx_combat_hit");
            Assert.AreEqual(1, harness.Output.CountPlaying(firstClip));
            Assert.AreEqual(0, harness.Output.CountPlaying(secondClip));
            Assert.AreEqual(1, this.CountWarningsContaining("duplicate"));
        }

        [Test]
        public void C13_GivenThreeClipsAndASeededRandom_WhenPlayedThirtyTimes_ThenClipsVaryWithoutImmediateRepeats()
        {
            AudioClip a = this.Own(AudioTestFactory.CreateClip("a"));
            AudioClip b = this.Own(AudioTestFactory.CreateClip("b"));
            AudioClip c = this.Own(AudioTestFactory.CreateClip("c"));
            AudioCueDefinition cue = this.Own(AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { a, b, c }, maxCopies: 8, retrigger: 0f));
            AudioTestFactory.ServiceHarness harness = this.Harness(cue);
            HashSet<AudioClip> used = new HashSet<AudioClip>();
            AudioClip previous = null;
            for (int i = 0; i < 30; i++)
            {
                harness.Service.Play("sfx_combat_hit");
                AudioClip chosen = harness.Output.Voices[harness.Output.Voices.Count - 1].Clip;
                used.Add(chosen);
                if (previous != null)
                {
                    Assert.AreNotEqual(previous, chosen);
                }

                previous = chosen;
                AudioTestFactory.Tick(harness, 0.3f);
            }

            Assert.Greater(used.Count, 1);
        }

        [Test]
        public void C14_GivenPitchRanges_WhenPlayedThirtyTimes_ThenPitchStaysInsideTheRange()
        {
            AudioClip clip = this.Own(AudioTestFactory.CreateClip("pitch"));
            AudioCueDefinition varied = this.Own(AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { clip }, maxCopies: 8, retrigger: 0f, pitchMin: 0.9f, pitchMax: 1.1f));
            AudioTestFactory.ServiceHarness harness = this.Harness(varied);
            for (int i = 0; i < 30; i++)
            {
                harness.Service.Play("sfx_combat_hit");
                float pitch = harness.Output.Voices[harness.Output.Voices.Count - 1].Pitch;
                Assert.GreaterOrEqual(pitch, 0.9f);
                Assert.LessOrEqual(pitch, 1.1f);
                AudioTestFactory.Tick(harness, 0.3f);
            }

            AudioCueDefinition flat = this.Own(AudioTestFactory.CreateCue("ui_combat_select", AudioChannel.Ui, new[] { clip }, retrigger: 0f));
            AudioTestFactory.ServiceHarness flatHarness = this.Harness(flat);
            flatHarness.Service.Play("ui_combat_select");
            Assert.AreEqual(1f, flatHarness.Output.FindPlaying(clip).Pitch);
        }

        [Test]
        public void C15_GivenRandomPickOff_WhenTheCuePlaysRepeatedly_ThenTheFirstClipIsUsed()
        {
            AudioClip first = this.Own(AudioTestFactory.CreateClip("first"));
            AudioClip second = this.Own(AudioTestFactory.CreateClip("second"));
            AudioCueDefinition cue = this.Own(AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { first, second }, maxCopies: 4, retrigger: 0f, randomPick: false));
            AudioTestFactory.ServiceHarness harness = this.Harness(cue);
            for (int i = 0; i < 5; i++)
            {
                harness.Service.Play("sfx_combat_hit");
                Assert.AreEqual(first, harness.Output.Voices[harness.Output.Voices.Count - 1].Clip);
                AudioTestFactory.Tick(harness, 0.3f);
            }
        }

        [Test]
        public void C16_GivenDefaultSettings_WhenEachChannelPlays_ThenVolumeEqualsBaseOneAndListenerStaysAtOne()
        {
            AudioTestFactory.ServiceHarness harness = this.CreateDefaultHarness();
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.PlayAmbience("amb_town_loop");
            harness.Service.Play("sfx_combat_hit");
            harness.Service.Play("ui_combat_select");
            Assert.AreEqual(1f, harness.Service.DebugBedVolume(AudioChannel.Music), 0.005f);
            Assert.AreEqual(1f, harness.Service.DebugBedVolume(AudioChannel.Ambience), 0.005f);
            Assert.AreEqual(1f, AudioListener.volume);
        }

        [Test]
        public void C17_GivenPlayingVoices_WhenEachChannelVolumeChanges_ThenOnlyThatChannelChanges()
        {
            AudioClip music = this.Own(AudioTestFactory.CreateClip("music", 2f));
            AudioClip ambience = this.Own(AudioTestFactory.CreateClip("ambience", 2f));
            AudioClip sfx = this.Own(AudioTestFactory.CreateClip("sfx", 2f));
            AudioClip ui = this.Own(AudioTestFactory.CreateClip("ui", 2f));
            AudioTestFactory.ServiceHarness harness = this.Harness(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { music }, loop: true),
                AudioTestFactory.CreateCue("amb_town_loop", AudioChannel.Ambience, new[] { ambience }, loop: true),
                AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { sfx }),
                AudioTestFactory.CreateCue("ui_combat_select", AudioChannel.Ui, new[] { ui }));
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.PlayAmbience("amb_town_loop");
            harness.Service.Play("sfx_combat_hit");
            harness.Service.Play("ui_combat_select");
            harness.Service.SetChannelVolume(AudioChannel.Sfx, 0.3f);
            Assert.AreEqual(0.3f, harness.Output.FindPlaying(sfx).Volume, 0.005f);
            Assert.AreEqual(1f, harness.Output.FindPlaying(ui).Volume, 0.005f);
            harness.Service.SetChannelVolume(AudioChannel.Ui, 0.4f);
            Assert.AreEqual(0.4f, harness.Output.FindPlaying(ui).Volume, 0.005f);
            harness.Service.SetChannelVolume(AudioChannel.Music, 0.5f);
            Assert.AreEqual(0.5f, harness.Service.DebugBedVolume(AudioChannel.Music), 0.005f);
            harness.Service.SetChannelVolume(AudioChannel.Ambience, 0.6f);
            Assert.AreEqual(0.6f, harness.Service.DebugBedVolume(AudioChannel.Ambience), 0.005f);
        }

        [Test]
        public void C18_GivenPlayingVoices_WhenMasterChanges_ThenAllFourChannelsScale()
        {
            AudioTestFactory.ServiceHarness harness = this.CreateDefaultHarness();
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.Play("sfx_combat_hit");
            harness.Service.MasterVolume = 0.5f;
            Assert.AreEqual(0.5f, harness.Service.DebugBedVolume(AudioChannel.Music), 0.005f);
        }

        [Test]
        public void C19_GivenOutOfRangeOrNonFiniteVolumes_WhenSet_ThenValuesClampOrFallBackToOne()
        {
            AudioTestFactory.ServiceHarness harness = this.CreateDefaultHarness();
            harness.Service.MasterVolume = -0.2f;
            Assert.AreEqual(0f, harness.Service.MasterVolume);
            harness.Service.SetChannelVolume(AudioChannel.Ui, 1.4f);
            Assert.AreEqual(1f, harness.Service.GetChannelVolume(AudioChannel.Ui));
            harness.Service.MasterVolume = float.NaN;
            Assert.AreEqual(1f, harness.Service.MasterVolume);
            harness.Service.SetChannelVolume(AudioChannel.Sfx, float.PositiveInfinity);
            Assert.AreEqual(1f, harness.Service.GetChannelVolume(AudioChannel.Sfx));
        }

        [Test]
        public void C20_GivenAChannelAtZero_WhenRaisedWhilePlaying_ThenTheVoiceBecomesAudibleWithoutRestarting()
        {
            AudioClip clip = this.Own(AudioTestFactory.CreateClip("sfx", 2f));
            AudioTestFactory.ServiceHarness harness = this.Harness(AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { clip }));
            harness.Service.SetChannelVolume(AudioChannel.Sfx, 0f);
            harness.Service.Play("sfx_combat_hit");
            Assert.AreEqual(0f, harness.Output.FindPlaying(clip).Volume, 0.005f);
            AudioTestFactory.Tick(harness, 0.2f);
            float time = harness.Output.FindPlaying(clip).Time;
            harness.Service.SetChannelVolume(AudioChannel.Sfx, 0.8f);
            Assert.AreEqual(0.8f, harness.Output.FindPlaying(clip).Volume, 0.005f);
            Assert.AreEqual(time, harness.Output.FindPlaying(clip).Time, 0.0001f);
        }

        [Test]
        public void C21_GivenChangedVolumes_WhenANewServiceLoadsTheSameStore_ThenAllFiveValuesRestore()
        {
            MemoryAudioVolumeStore store = new MemoryAudioVolumeStore();
            AudioTestFactory.ServiceHarness first = AudioTestFactory.CreateHarness(this.Own(AudioTestFactory.CreateCatalog()), this.Own(AudioTestFactory.CreateMix()), store);
            first.Service.MasterVolume = 0.4f;
            first.Service.SetChannelVolume(AudioChannel.Music, 0.3f);
            first.Service.SetChannelVolume(AudioChannel.Ambience, 0.2f);
            first.Service.SetChannelVolume(AudioChannel.Sfx, 0.6f);
            first.Service.SetChannelVolume(AudioChannel.Ui, 0.7f);
            AudioTestFactory.ServiceHarness second = AudioTestFactory.CreateHarness(this.Own(AudioTestFactory.CreateCatalog()), this.Own(AudioTestFactory.CreateMix()), store);
            Assert.AreEqual(0.4f, second.Service.MasterVolume);
            Assert.AreEqual(0.3f, second.Service.GetChannelVolume(AudioChannel.Music));
            Assert.AreEqual(0.2f, second.Service.GetChannelVolume(AudioChannel.Ambience));
            Assert.AreEqual(0.6f, second.Service.GetChannelVolume(AudioChannel.Sfx));
            Assert.AreEqual(0.7f, second.Service.GetChannelVolume(AudioChannel.Ui));
        }

        [Test]
        public void C22_GivenPlayerPrefs_WhenVolumesChangeAndFlush_ThenVersionedKeysHoldClampedValues()
        {
            PlayerPrefsVolumeStore store = new PlayerPrefsVolumeStore();
            store.Save(AudioService.MasterKey, 0.55f);
            store.Save(AudioService.MusicKey, 1.7f);
            store.Flush();
            PlayerPrefsVolumeStore reader = new PlayerPrefsVolumeStore();
            Assert.AreEqual(0.55f, reader.Load(AudioService.MasterKey, 1f), 0.0001f);
            Assert.AreEqual(1f, reader.Load(AudioService.MusicKey, 1f), 0.0001f);
            PlayerPrefs.SetString(PlayerPrefsVolumeStore.KeyPrefix + AudioService.UiKey + PlayerPrefsVolumeStore.VersionSuffix, "bad");
            Assert.AreEqual(1f, reader.Load(AudioService.UiKey, 1f));
            Assert.IsFalse(PlayerPrefs.HasKey("Adventure.Save"));
        }

        [Test]
        public void C24_GivenMusicTrackA_WhenTrackBIsRequested_ThenAFadesOutAndBFadesInOnTheSteppedClock()
        {
            this.AssertCrossfade(AudioChannel.Music, "mus_town_loop", "mus_combat_loop");
            this.AssertCrossfade(AudioChannel.Ambience, "amb_town_loop", "amb_combat_loop");
        }

        [Test]
        public void C25_GivenAPlayingTrack_WhenTheSameTrackIsRequested_ThenItDoesNotRestart()
        {
            AudioClip clip = this.Own(AudioTestFactory.CreateClip("town", 2f));
            AudioTestFactory.ServiceHarness harness = this.Harness(AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { clip }, loop: true));
            harness.Service.PlayMusic("mus_town_loop");
            AudioTestFactory.Tick(harness, 0.3f);
            float time = harness.Output.FindPlaying(clip).Time;
            harness.Service.PlayMusic("mus_town_loop");
            Assert.AreEqual(1, harness.Output.CountPlaying(clip));
            Assert.AreEqual(time, harness.Output.FindPlaying(clip).Time, 0.0001f);
        }

        [Test]
        public void C26_GivenACrossfadeToB_WhenBIsRequestedAgain_ThenTheFadeContinues_AndWhenAIsRequestedItFadesBackWithoutRestart()
        {
            AudioClip a = this.Own(AudioTestFactory.CreateClip("a", 2f));
            AudioClip b = this.Own(AudioTestFactory.CreateClip("b", 2f));
            AudioTestFactory.ServiceHarness harness = this.Harness(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { a }, loop: true),
                AudioTestFactory.CreateCue("mus_combat_loop", AudioChannel.Music, new[] { b }, loop: true));
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.PlayMusic("mus_combat_loop");
            AudioTestFactory.Tick(harness, 0.4f);
            int voices = harness.Service.DebugBedVoiceCount(AudioChannel.Music);
            harness.Service.PlayMusic("mus_combat_loop");
            Assert.AreEqual(voices, harness.Service.DebugBedVoiceCount(AudioChannel.Music));
            float aTime = harness.Output.FindPlaying(a).Time;
            harness.Service.PlayMusic("mus_town_loop");
            Assert.AreEqual(aTime, harness.Output.FindPlaying(a).Time, 0.0001f);
            AudioTestFactory.Tick(harness, 1f);
            Assert.AreEqual("mus_town_loop", harness.Service.DebugCurrentBedCue(AudioChannel.Music));
            Assert.AreEqual(1, harness.Output.CountPlaying(a));
            Assert.AreEqual(0, harness.Output.CountPlaying(b));
        }

        [Test]
        public void C27_GivenACrossfadeHalfway_WhenCIsRequested_ThenTheNewFadeStartsFromCurrentLevels()
        {
            AudioClip a = this.Own(AudioTestFactory.CreateClip("a", 2f));
            AudioClip b = this.Own(AudioTestFactory.CreateClip("b", 2f));
            AudioClip c = this.Own(AudioTestFactory.CreateClip("c", 2f));
            AudioTestFactory.ServiceHarness harness = this.Harness(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { a }, loop: true),
                AudioTestFactory.CreateCue("mus_combat_loop", AudioChannel.Music, new[] { b }, loop: true),
                AudioTestFactory.CreateCue("mus_adventure_loop", AudioChannel.Music, new[] { c }, loop: true));
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.PlayMusic("mus_combat_loop");
            AudioTestFactory.Tick(harness, 0.5f);
            float aLevel = harness.Output.FindPlaying(a).Volume;
            float bLevel = harness.Output.FindPlaying(b).Volume;
            harness.Service.PlayMusic("mus_adventure_loop");
            Assert.AreEqual(aLevel, harness.Output.FindPlaying(a).Volume, 0.005f);
            Assert.AreEqual(bLevel, harness.Output.FindPlaying(b).Volume, 0.005f);
            AudioTestFactory.Tick(harness, 1f);
            Assert.AreEqual("mus_adventure_loop", harness.Service.DebugCurrentBedCue(AudioChannel.Music));
            Assert.AreEqual(1, harness.Output.CountPlaying(c));
        }

        [Test]
        public void C28_GivenMusicAndAmbience_WhenStopped_ThenEachBusReleasesWithoutAffectingTheOther()
        {
            AudioClip music = this.Own(AudioTestFactory.CreateClip("music", 2f));
            AudioClip ambience = this.Own(AudioTestFactory.CreateClip("ambience", 2f));
            AudioTestFactory.ServiceHarness harness = this.Harness(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { music }, loop: true),
                AudioTestFactory.CreateCue("amb_town_loop", AudioChannel.Ambience, new[] { ambience }, loop: true));
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.PlayAmbience("amb_town_loop");
            harness.Service.StopMusic();
            Assert.AreEqual(0, harness.Output.CountPlaying(music));
            Assert.AreEqual(1, harness.Output.CountPlaying(ambience));
            harness.Service.StopAmbience();
            Assert.AreEqual(0, harness.Output.CountPlaying(ambience));
        }

        [Test]
        public void C29_GivenScreenTransitions_WhenBedsAreRequested_ThenEachScreenUsesItsCatalogBed()
        {
            FakeAudioService audio = new FakeAudioService();
            AudioCatalog catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>("Assets/Runtime/Content/Audio/AudioCatalog.asset");
            ScreenBedRouter router = new ScreenBedRouter(audio, catalog);
            router.PlayTitle();
            Assert.AreEqual(0, audio.Played.Count);
            router.PlayTown();
            router.PlayPrepare();
            router.PlayTown();
            router.PlayAdventure();
            router.PlayCombat();
            router.PlayAdventure();
            router.PlayCampsite();
            router.PlayTown();
            router.PlaySummary();
            Assert.Greater(audio.PlayCount("mus_town_loop"), 0);
            Assert.Greater(audio.PlayCount("mus_adventure_loop"), 0);
            Assert.Greater(audio.PlayCount("mus_combat_loop"), 0);
            Assert.Greater(audio.PlayCount("mus_campsite_loop"), 0);
        }

        [Test]
        public void C31_GivenACueAtItsCap_WhenAThirdRequestArrives_ThenItIsDroppedUntilACopyEnds()
        {
            AudioClip clip = this.Own(AudioTestFactory.CreateClip("hit", 0.2f));
            AudioTestFactory.ServiceHarness harness = this.Harness(AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { clip }, maxCopies: 2, retrigger: 0f, randomPick: false));
            harness.Service.Play("sfx_combat_hit");
            harness.Service.Play("sfx_combat_hit");
            harness.Service.Play("sfx_combat_hit");
            Assert.AreEqual(2, harness.Output.CountPlaying(clip));
            AudioTestFactory.Tick(harness, 0.25f);
            harness.Service.Play("sfx_combat_hit");
            Assert.AreEqual(1, harness.Output.CountPlaying(clip));
        }

        [Test]
        public void C32_GivenAFiftyMillisecondRetriggerWindow_WhenRequestedAtTwentyAndSixtyMilliseconds_ThenOnlyTheLaterRequestPlays()
        {
            AudioClip clip = this.Own(AudioTestFactory.CreateClip("hit", 1f));
            AudioTestFactory.ServiceHarness harness = this.Harness(AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { clip }, maxCopies: 4, retrigger: 0.05f, randomPick: false));
            harness.Service.Play("sfx_combat_hit");
            AudioTestFactory.Tick(harness, 0.02f);
            harness.Service.Play("sfx_combat_hit");
            Assert.AreEqual(1, harness.Output.CountPlaying(clip));
            AudioTestFactory.Tick(harness, 0.04f);
            harness.Service.Play("sfx_combat_hit");
            Assert.AreEqual(2, harness.Output.CountPlaying(clip));
        }

        [Test]
        public void C33_GivenTheRejectedCuePlaying_WhenRequestedAgain_ThenItRestartsAsOneVoice()
        {
            AudioClip clip = this.Own(AudioTestFactory.CreateClip("reject", 1f));
            AudioTestFactory.ServiceHarness harness = this.Harness(AudioTestFactory.CreateCue("sfx_combat_rejected", AudioChannel.Sfx, new[] { clip }, baseVolume: 0.5f, maxCopies: 1, overflow: AudioOverflowPolicy.RestartOldest, retrigger: 0f));
            harness.Service.Play("sfx_combat_rejected");
            AudioTestFactory.Tick(harness, 0.2f);
            harness.Service.Play("sfx_combat_rejected");
            Assert.AreEqual(1, harness.Output.CountPlaying(clip));
            Assert.AreEqual(0f, harness.Output.FindPlaying(clip).Time, 0.0001f);
        }

        [Test]
        public void C34_GivenWalkingCharacters_WhenFootstepsOverlap_ThenEachOwnerHasAtMostOneVoice()
        {
            AudioCatalog catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>("Assets/Runtime/Content/Audio/AudioCatalog.asset");
            AudioMixDefinition mix = AssetDatabase.LoadAssetAtPath<AudioMixDefinition>("Assets/Runtime/Content/Audio/AudioMixDefinition.asset");
            AudioCueDefinition footstep = AssetDatabase.LoadAssetAtPath<AudioCueDefinition>("Assets/Runtime/Content/Audio/Combat/sfx_combat_footstep.asset");
            Assert.AreSame(footstep, catalog.Find("sfx_combat_footstep"));
            Assert.AreEqual(8, footstep.MaxConcurrentCopies);
            Assert.IsTrue(footstep.LimitOneVoicePerOwner);

            AudioClip clip = this.Own(AudioTestFactory.CreateClip("step", 1f));
            AudioClip[] originalClips = footstep.Clips;
            this.AssignClips(footstep, new[] { clip });
            try
            {
                SpyAudioOutput output = new SpyAudioOutput();
                FakeAudioClock clock = new FakeAudioClock();
                AudioService service = new AudioService(catalog, mix, output, new MemoryAudioVolumeStore(), clock, new System.Random(1));
                service.BeginCombat();
                service.Play("sfx_combat_footstep", 1);
                service.Play("sfx_combat_footstep", 1);
                Assert.AreEqual(1, output.CountPlaying(clip), "An immediate same-owner repeat stays inside the retrigger window.");
                clock.Advance(footstep.RetriggerWindowSeconds + 0.01f);
                service.Play("sfx_combat_footstep", 1);
                Assert.AreEqual(1, output.CountPlaying(clip), "After the retrigger window, the same owner still keeps one footstep.");
                service.Play("sfx_combat_footstep", 2);
                Assert.AreEqual(2, output.CountPlaying(clip));
                for (int owner = 3; owner <= 8; owner++)
                {
                    service.Play("sfx_combat_footstep", owner);
                }

                Assert.AreEqual(8, output.CountPlaying(clip));
                service.Play("sfx_combat_footstep", 9);
                Assert.AreEqual(8, output.CountPlaying(clip));
            }
            finally
            {
                this.AssignClips(footstep, originalClips);
            }
        }

        [Test]
        public void C35_GivenTheGlobalVoiceLimit_WhenAHigherRankCueArrives_ThenALowerRankYieldsAndRankOneNeverStops()
        {
            AudioClip low = this.Own(AudioTestFactory.CreateClip("low", 2f));
            AudioClip high = this.Own(AudioTestFactory.CreateClip("high", 2f));
            AudioClip rankOne = this.Own(AudioTestFactory.CreateClip("rank1", 2f));
            AudioMixDefinition mix = this.Own(AudioTestFactory.CreateMix(voiceLimit: 2));
            AudioCatalog catalog = this.Own(AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("sfx_combat_footstep", AudioChannel.Sfx, new[] { low }, rank: 4, retrigger: 0f, maxCopies: 4),
                AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { high }, rank: 2, retrigger: 0f, maxCopies: 4),
                AudioTestFactory.CreateCue("sfx_combat_killed", AudioChannel.Sfx, new[] { rankOne }, rank: 1, retrigger: 0f, maxCopies: 4)));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, mix);
            harness.Service.Play("sfx_combat_footstep");
            harness.Service.Play("sfx_combat_footstep");
            harness.Service.Play("sfx_combat_hit");
            Assert.AreEqual(1, harness.Output.CountPlaying(high));
            Assert.AreEqual(1, harness.Output.CountPlaying(low));
            harness.Service.Play("sfx_combat_killed");
            harness.Service.Play("sfx_combat_killed");
            harness.Service.Play("sfx_combat_hit");
            Assert.AreEqual(2, harness.Output.CountPlaying(rankOne));
        }

        [Test]
        public void C36_GivenAKilledCue_WhenManyHitsPlay_ThenKilledKeepsPlayingAtFullLevel()
        {
            AudioClip killed = this.Own(AudioTestFactory.CreateClip("killed", 2f));
            AudioClip hit = this.Own(AudioTestFactory.CreateClip("hit", 2f));
            AudioTestFactory.ServiceHarness harness = this.Harness(
                AudioTestFactory.CreateCue("sfx_combat_killed", AudioChannel.Sfx, new[] { killed }, rank: 1, retrigger: 0f, maxCopies: 2),
                AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { hit }, rank: 2, retrigger: 0f, maxCopies: 8));
            harness.Service.BeginCombat();
            harness.Service.Play("sfx_combat_killed", 7);
            for (int i = 0; i < 8; i++)
            {
                harness.Service.Play("sfx_combat_hit", i + 1);
            }

            Assert.AreEqual(1, harness.Output.CountPlaying(killed));
            Assert.AreEqual(1f, harness.Output.FindPlaying(killed).Volume, 0.005f);
        }

        [Test]
        public void C37_GivenALethalHit_WhenKilledStarts_ThenOnlyKilledPlaysForThatCharacter()
        {
            AudioClip killed = this.Own(AudioTestFactory.CreateClip("killed", 2f));
            AudioClip hit = this.Own(AudioTestFactory.CreateClip("hit", 2f));
            AudioTestFactory.ServiceHarness harness = this.Harness(
                AudioTestFactory.CreateCue("sfx_combat_killed", AudioChannel.Sfx, new[] { killed }, rank: 1, retrigger: 0f),
                AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { hit }, rank: 2, retrigger: 0f, maxCopies: 4));
            harness.Service.BeginCombat();
            harness.Service.Play("sfx_combat_hit", 4);
            harness.Service.Play("sfx_combat_killed", 4);
            harness.Service.Play("sfx_combat_hit", 4);
            harness.Service.Play("sfx_combat_hit", 5);
            Assert.AreEqual(1, harness.Output.CountPlaying(killed));
            Assert.AreEqual(1, harness.Output.CountPlaying(hit));
        }

        [Test]
        public void C38_GivenARankOneCue_WhenItStartsAndEnds_ThenBedsDipByFourDbAndRecoverOnce()
        {
            AudioClip music = this.Own(AudioTestFactory.CreateClip("music", 2f));
            AudioClip ambience = this.Own(AudioTestFactory.CreateClip("ambience", 2f));
            AudioClip killed = this.Own(AudioTestFactory.CreateClip("killed", 0.3f));
            AudioClip victory = this.Own(AudioTestFactory.CreateClip("victory", 0.3f));
            AudioTestFactory.ServiceHarness harness = this.Harness(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { music }, loop: true),
                AudioTestFactory.CreateCue("amb_town_loop", AudioChannel.Ambience, new[] { ambience }, loop: true),
                AudioTestFactory.CreateCue("sfx_combat_killed", AudioChannel.Sfx, new[] { killed }, rank: 1, retrigger: 0f),
                AudioTestFactory.CreateCue("sfx_combat_victory", AudioChannel.Sfx, new[] { victory }, rank: 1, retrigger: 0f, lifetime: AudioCueLifetime.Outcome));
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.PlayAmbience("amb_town_loop");
            harness.Service.Play("sfx_combat_killed");
            this.Step(harness, 0.05f, 0.01f);
            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Music), 4f);
            harness.Service.Play("sfx_combat_victory");
            this.Step(harness, 0.05f, 0.01f);
            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Music), 4f);
            this.Step(harness, 0.4f, 0.02f);
            this.Step(harness, 0.4f, 0.02f);
            Assert.AreEqual(1f, harness.Service.DebugBedVolume(AudioChannel.Music), 0.02f);
        }

        [Test]
        public void C39_GivenACombatVoice_WhenPausedAndResumed_ThenPositionHoldsAndThenContinues()
        {
            AudioClip clip = this.Own(AudioTestFactory.CreateClip("hit", 2f));
            AudioTestFactory.ServiceHarness harness = this.Harness(AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { clip }, lifetime: AudioCueLifetime.Combat, retrigger: 0f));
            harness.Service.BeginCombat();
            harness.Service.Play("sfx_combat_hit");
            AudioTestFactory.Tick(harness, 0.2f);
            float time = harness.Output.FindPlaying(clip).Time;
            Time.timeScale = 0f;
            harness.Service.PauseCombat();
            AudioTestFactory.Tick(harness, 0.2f);
            Assert.AreEqual(time, harness.Output.FindPlaying(clip).Time, 0.0001f);
            harness.Service.ResumeCombat();
            AudioTestFactory.Tick(harness, 0.1f);
            Assert.Greater(harness.Output.FindPlaying(clip).Time, time);
        }

        [Test]
        public void C40_GivenCombatPaused_WhenATurnCueSettles_ThenItWaitsUntilResume()
        {
            AudioClip clip = this.Own(AudioTestFactory.CreateClip("turn", 1f));
            AudioTestFactory.ServiceHarness harness = this.Harness(AudioTestFactory.CreateCue("sfx_combat_turn_party", AudioChannel.Sfx, new[] { clip }, lifetime: AudioCueLifetime.Combat, retrigger: 0f));
            int generation = harness.Service.BeginCombat();
            harness.Service.PauseCombat();
            harness.Service.SetCombatBusy(false);
            harness.Service.PlayAfterSettle("sfx_combat_turn_party", generation, "turn:" + generation + ":1");
            AudioTestFactory.Tick(harness, 0.1f);
            Assert.AreEqual(0, harness.Output.CountPlaying(clip));
            harness.Service.ResumeCombat();
            Assert.AreEqual(1, harness.Output.CountPlaying(clip));
        }

        [Test]
        public void C41_GivenCombatPaused_WhenAUiCueIsRequested_ThenItPlaysImmediately()
        {
            AudioClip clip = this.Own(AudioTestFactory.CreateClip("ui", 1f));
            AudioTestFactory.ServiceHarness harness = this.Harness(AudioTestFactory.CreateCue("ui_combat_pause", AudioChannel.Ui, new[] { clip }, retrigger: 0f));
            harness.Service.BeginCombat();
            harness.Service.PauseCombat();
            harness.Service.Play("ui_combat_pause");
            Assert.AreEqual(1, harness.Output.CountPlaying(clip));
        }

        [Test]
        public void C42_GivenDefaultPause_WhenClockStepsForTwoHundredMilliseconds_ThenBothBusesReachMinusSixDb()
        {
            AudioTestFactory.ServiceHarness harness = this.CreateBedHarness();
            harness.Service.BeginCombat();
            Time.timeScale = 0f;
            harness.Service.PauseCombat();
            float previousMusic = 1f;
            float previousAmbience = 1f;
            for (int i = 0; i < 10; i++)
            {
                AudioTestFactory.Tick(harness, 0.01f);
                float music = harness.Service.DebugBedVolume(AudioChannel.Music);
                float ambience = harness.Service.DebugBedVolume(AudioChannel.Ambience);
                Assert.LessOrEqual(music, previousMusic + 0.0001f);
                Assert.LessOrEqual(ambience, previousAmbience + 0.0001f);
                previousMusic = music;
                previousAmbience = ambience;
            }

            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Music), 3f);
            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Ambience), 3f);
            Assert.Greater(this.DbOf(harness.Service.DebugBedVolume(AudioChannel.Music)), 0.5f);
            this.Step(harness, 0.1f, 0.01f);
            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Music), 6f);
            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Ambience), 6f);
        }

        [Test]
        public void C43_GivenPausedBeds_WhenResumeStepsForTwoHundredMilliseconds_ThenGainsFullyRestore()
        {
            AudioTestFactory.ServiceHarness harness = this.CreateBedHarness();
            harness.Service.BeginCombat();
            harness.Service.PauseCombat();
            this.Step(harness, 0.2f, 0.02f);
            harness.Service.ResumeCombat();
            float previousMusic = harness.Service.DebugBedVolume(AudioChannel.Music);
            float previousAmbience = harness.Service.DebugBedVolume(AudioChannel.Ambience);
            for (int i = 0; i < 5; i++)
            {
                AudioTestFactory.Tick(harness, 0.02f);
                float music = harness.Service.DebugBedVolume(AudioChannel.Music);
                float ambience = harness.Service.DebugBedVolume(AudioChannel.Ambience);
                Assert.GreaterOrEqual(music, previousMusic - 0.0001f);
                Assert.GreaterOrEqual(ambience, previousAmbience - 0.0001f);
                previousMusic = music;
                previousAmbience = ambience;
            }

            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Music), 3f);
            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Ambience), 3f);
            this.Step(harness, 0.1f, 0.02f);
            Assert.AreEqual(1f, harness.Service.DebugBedVolume(AudioChannel.Music), 0.005f);
            Assert.AreEqual(1f, harness.Service.DebugBedVolume(AudioChannel.Ambience), 0.005f);
        }

        [Test]
        public void C44_GivenTunedPauseAttenuation_WhenPauseCompletes_ThenBedsReachTheConfiguredDepth()
        {
            this.AssertPauseDepth(3f);
            this.AssertPauseDepth(9f);
            AudioMixDefinition committed = AssetDatabase.LoadAssetAtPath<AudioMixDefinition>("Assets/Runtime/Content/Audio/AudioMixDefinition.asset");
            Assert.AreEqual(6f, committed.PauseAttenuationDb);
        }

        [Test]
        public void C45_GivenTunedPauseFade_WhenPauseAndResume_ThenEachFadeFinishesAtTheConfiguredDuration()
        {
            this.AssertPauseFade(0.1f);
            this.AssertPauseFade(0.4f);
            AudioMixDefinition committed = AssetDatabase.LoadAssetAtPath<AudioMixDefinition>("Assets/Runtime/Content/Audio/AudioMixDefinition.asset");
            Assert.AreEqual(0.2f, committed.PauseFadeSeconds, 0.0001f);
        }

        [Test]
        public void C46_GivenAPauseFadeInProgress_WhenToggledMidFade_ThenGainReversesWithoutJumping()
        {
            AudioTestFactory.ServiceHarness harness = this.CreateBedHarness();
            harness.Service.BeginCombat();
            harness.Service.PauseCombat();
            this.Step(harness, 0.1f, 0.02f);
            float mid = harness.Service.DebugBedVolume(AudioChannel.Music);
            harness.Service.ResumeCombat();
            AudioTestFactory.Tick(harness, 0.02f);
            float afterResume = harness.Service.DebugBedVolume(AudioChannel.Music);
            Assert.GreaterOrEqual(afterResume, mid - 0.0001f);
            harness.Service.PauseCombat();
            this.Step(harness, 0.2f, 0.02f);
            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Music), 6f);
            harness.Service.ResumeCombat();
            this.Step(harness, 0.2f, 0.02f);
            Assert.AreEqual(1f, harness.Service.DebugBedVolume(AudioChannel.Music), 0.005f);
        }

        [Test]
        public void C47_GivenRankOneDuckThenPause_WhenTheyOverlap_ThenReleaseUsesTheEndingDuckFade()
        {
            AudioTestFactory.ServiceHarness resumeFirst = this.CreateOverlapHarness(6f, 0.2f, 0.4f, 2f);
            resumeFirst.Service.BeginCombat();
            resumeFirst.Service.Play("sfx_combat_victory");
            this.Step(resumeFirst, 0.05f, 0.01f);
            AssertBothDb(resumeFirst, 4f);
            resumeFirst.Service.PauseCombat();
            this.Step(resumeFirst, 0.2f, 0.01f);
            AssertBothDb(resumeFirst, 6f);
            resumeFirst.Service.ResumeCombat();
            this.AssertMonotonicToDb(resumeFirst, 4f, 0.2f, rising: true);
            AssertBothDb(resumeFirst, 4f);
            this.AssertTailBackToBaseline(resumeFirst, 1.55f, 0.4f);

            AudioTestFactory.ServiceHarness rankEndsFirst = this.CreateOverlapHarness(6f, 0.2f, 0.4f, 0.4f);
            rankEndsFirst.Service.BeginCombat();
            rankEndsFirst.Service.Play("sfx_combat_victory");
            this.Step(rankEndsFirst, 0.05f, 0.01f);
            rankEndsFirst.Service.PauseCombat();
            this.Step(rankEndsFirst, 0.2f, 0.01f);
            AssertBothDb(rankEndsFirst, 6f);
            this.Step(rankEndsFirst, 0.2f, 0.01f);
            AssertBothDb(rankEndsFirst, 6f);
            rankEndsFirst.Service.ResumeCombat();
            this.AssertMonotonicToDb(rankEndsFirst, 0f, 0.2f, rising: true);
        }

        [Test]
        public void C48_GivenPauseThenRankOne_WhenTheyOverlap_ThenReleaseUsesTheEndingDuckFade()
        {
            AudioTestFactory.ServiceHarness rankEnds = this.CreateOverlapHarness(6f, 0.2f, 0.4f, 0.4f);
            rankEnds.Service.BeginCombat();
            rankEnds.Service.PauseCombat();
            this.Step(rankEnds, 0.2f, 0.01f);
            rankEnds.Service.Play("sfx_combat_victory");
            this.Step(rankEnds, 0.05f, 0.01f);
            AssertBothDb(rankEnds, 6f);
            this.Step(rankEnds, 0.4f, 0.01f);
            AssertBothDb(rankEnds, 6f);
            rankEnds.Service.ResumeCombat();
            this.AssertMonotonicToDb(rankEnds, 0f, 0.2f, rising: true);

            AudioTestFactory.ServiceHarness resumeFirst = this.CreateOverlapHarness(6f, 0.2f, 0.4f, 2f);
            resumeFirst.Service.BeginCombat();
            resumeFirst.Service.PauseCombat();
            this.Step(resumeFirst, 0.2f, 0.01f);
            resumeFirst.Service.Play("sfx_combat_victory");
            this.Step(resumeFirst, 0.05f, 0.01f);
            AssertBothDb(resumeFirst, 6f);
            resumeFirst.Service.ResumeCombat();
            this.AssertMonotonicToDb(resumeFirst, 4f, 0.2f, rising: true);
            AssertBothDb(resumeFirst, 4f);
            this.AssertTailBackToBaseline(resumeFirst, 1.75f, 0.4f);
        }

        [Test]
        public void C49_GivenPauseTunedBelowFourDb_WhenPauseAndRankOneOverlap_ThenFourDbWinsAndReleaseUsesTheEndingFade()
        {
            this.RunShallowPauseOverlap(pauseFirst: true, rankEndsFirst: true);
            this.RunShallowPauseOverlap(pauseFirst: true, rankEndsFirst: false);
            this.RunShallowPauseOverlap(pauseFirst: false, rankEndsFirst: true);
            this.RunShallowPauseOverlap(pauseFirst: false, rankEndsFirst: false);
        }

        [Test]
        public void C83_GivenReversedFadeTimes_WhenDucksOverlapInEveryOrder_ThenReleaseUsesTheEndingDuckFade()
        {
            float[] depths = { 6f, 2f };
            for (int d = 0; d < depths.Length; d++)
            {
                this.RunReversedOverlap(depths[d], pauseFirst: true, rankEndsFirst: true);
                this.RunReversedOverlap(depths[d], pauseFirst: true, rankEndsFirst: false);
                this.RunReversedOverlap(depths[d], pauseFirst: false, rankEndsFirst: true);
                this.RunReversedOverlap(depths[d], pauseFirst: false, rankEndsFirst: false);
            }
        }

        [Test]
        public void C84_GivenMixAssetFields_WhenPauseDepthAndFadeChangeInData_ThenBothBusesFollowThoseValues()
        {
            AudioMixDefinition committed = AssetDatabase.LoadAssetAtPath<AudioMixDefinition>("Assets/Runtime/Content/Audio/AudioMixDefinition.asset");
            Assert.AreEqual(6f, committed.PauseAttenuationDb);
            Assert.AreEqual(0.2f, committed.PauseFadeSeconds, 0.0001f);
            SerializedObject committedObject = new SerializedObject(committed);
            Assert.IsNotNull(committedObject.FindProperty("pauseAttenuationDb"));
            Assert.IsNotNull(committedObject.FindProperty("pauseFadeSeconds"));

            this.AssertSerializedPause(6f, 0.2f);
            this.AssertSerializedPause(9f, 0.35f);
            Assert.AreEqual(6f, committed.PauseAttenuationDb);
            Assert.AreEqual(0.2f, committed.PauseFadeSeconds, 0.0001f);
        }

        [Test]
        public void C50_GivenCombatPaused_WhenInspected_ThenAudioListenerIsNotPaused()
        {
            AudioTestFactory.ServiceHarness harness = this.CreateDefaultHarness();
            harness.Service.BeginCombat();
            harness.Service.PauseCombat();
            Assert.IsFalse(AudioListener.pause);
            Assert.AreEqual(1f, AudioListener.volume);
        }

        [Test]
        public void C51_GivenPlayingAndPendingCombatCues_WhenEndCombat_ThenTheyStopAndStayStopped()
        {
            AudioClip clip = this.Own(AudioTestFactory.CreateClip("hit", 2f));
            AudioTestFactory.ServiceHarness harness = this.Harness(AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { clip }, lifetime: AudioCueLifetime.Combat, retrigger: 0f));
            int generation = harness.Service.BeginCombat();
            harness.Service.Play("sfx_combat_hit");
            harness.Service.PauseCombat();
            harness.Service.Play("sfx_combat_hit");
            harness.Service.EndCombat(generation);
            AudioTestFactory.Tick(harness, 0.2f);
            Assert.AreEqual(0, harness.Output.CountPlaying(clip));
        }

        [Test]
        public void C52_GivenAnEndedGeneration_WhenAStaleCueIsRequested_ThenItDoesNothingAndTheNextEncounterPlays()
        {
            AudioClip clip = this.Own(AudioTestFactory.CreateClip("hit", 2f));
            AudioTestFactory.ServiceHarness harness = this.Harness(AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { clip }, lifetime: AudioCueLifetime.Combat, retrigger: 0f));
            int generation = harness.Service.BeginCombat();
            harness.Service.EndCombat(generation);
            harness.Service.Play("sfx_combat_hit");
            Assert.AreEqual(0, harness.Output.CountPlaying(clip));
            harness.Service.BeginCombat();
            harness.Service.Play("sfx_combat_hit");
            Assert.AreEqual(1, harness.Output.CountPlaying(clip));
        }

        [Test]
        public void C53_GivenCombatPaused_WhenTornDown_ThenVoicesStopAndThePauseDuckReleases()
        {
            AudioTestFactory.ServiceHarness harness = this.CreateBedHarness();
            int generation = harness.Service.BeginCombat();
            harness.Service.PauseCombat();
            this.Step(harness, 0.2f, 0.02f);
            harness.Service.EndCombat(generation);
            Assert.AreEqual(1f, harness.Service.DebugBedVolume(AudioChannel.Music), 0.005f);
        }

        [Test]
        public void C54_GivenCombatTornDown_WhenAnOutcomeCueIsRequested_ThenItPlays()
        {
            AudioClip victory = this.Own(AudioTestFactory.CreateClip("victory", 1f));
            AudioClip ui = this.Own(AudioTestFactory.CreateClip("ui", 1f));
            AudioTestFactory.ServiceHarness harness = this.Harness(
                AudioTestFactory.CreateCue("sfx_combat_victory", AudioChannel.Sfx, new[] { victory }, lifetime: AudioCueLifetime.Outcome, retrigger: 0f),
                AudioTestFactory.CreateCue("ui_combat_select", AudioChannel.Ui, new[] { ui }, retrigger: 0f));
            int generation = harness.Service.BeginCombat();
            harness.Service.EndCombat(generation);
            harness.Service.Play("sfx_combat_victory");
            harness.Service.Play("ui_combat_select");
            Assert.AreEqual(1, harness.Output.CountPlaying(victory));
            Assert.AreEqual(1, harness.Output.CountPlaying(ui));
        }

        [Test]
        public void C60_GivenCombatResolveWithoutAMissResult_WhenNoMissCallerExists_ThenMissIsNeverRequested()
        {
            string session = File.ReadAllText("Assets/Runtime/Application/Adventure/Combat/CombatSession.cs");
            string fight = File.ReadAllText("Assets/Runtime/Presentation/Combat/CombatFight.cs");
            Assert.IsFalse(session.Contains("sfx_combat_miss"));
            Assert.IsFalse(fight.Contains("sfx_combat_miss"));
        }

        [Test]
        public void C61_GivenABusyEncounter_WhenSettleCuesAreQueued_ThenTheyPlayOnceAfterSettle()
        {
            FakeAudioService audio = new FakeAudioService();
            int generation = audio.BeginCombat();
            audio.SetCombatBusy(true);
            audio.PlayAfterSettle("sfx_combat_turn_party", generation, "turn:" + generation + ":1");
            audio.PlayAfterSettle("sfx_combat_turn_party", generation, "turn:" + generation + ":1");
            Assert.AreEqual(0, audio.PlayCount("sfx_combat_turn_party"));
            audio.NotifyPresentationSettled();
            audio.NotifyPresentationSettled();
            Assert.AreEqual(1, audio.PlayCount("sfx_combat_turn_party"));
        }

        [Test]
        public void C62_GivenPendingTurnCues_WhenCombatTearsDown_ThenTheyNeverPlay()
        {
            FakeAudioService audio = new FakeAudioService();
            int generation = audio.BeginCombat();
            audio.SetCombatBusy(true);
            audio.PlayAfterSettle("sfx_combat_turn_party", generation, "turn:" + generation + ":1");
            audio.EndCombat(generation);
            audio.NotifyPresentationSettled();
            Assert.AreEqual(0, audio.PlayCount("sfx_combat_turn_party"));
        }

        [Test]
        public void C63_GivenANonFinalVictory_WhenRewardShows_ThenVictoryPlaysOnceThenRewardOnce()
        {
            FakeAudioService audio = new FakeAudioService();
            int generation = audio.BeginCombat();
            audio.EndCombat(generation);
            audio.NotifyCombatEnded(generation);
            OutcomeCueRouter router = new OutcomeCueRouter(audio);
            router.PlayNonFinalVictory(generation);
            router.PlayNonFinalVictory(generation);
            Assert.AreEqual(1, audio.PlayCount("sfx_combat_victory"));
            Assert.AreEqual(1, audio.PlayCount("sfx_reward_show"));
            Assert.Less(IndexOf(audio, "sfx_combat_victory"), IndexOf(audio, "sfx_reward_show"));
        }

        [Test]
        public void C64_GivenDefeatAndFinalVictory_WhenSummaryShows_ThenDefeatOrVictoryPlaysOnceWithoutReward()
        {
            FakeAudioService defeat = new FakeAudioService();
            int defeatGeneration = defeat.BeginCombat();
            defeat.EndCombat(defeatGeneration);
            defeat.NotifyCombatEnded(defeatGeneration);
            new OutcomeCueRouter(defeat).PlayDefeat(defeatGeneration);
            Assert.AreEqual(1, defeat.PlayCount("sfx_combat_defeat"));

            FakeAudioService victory = new FakeAudioService();
            int victoryGeneration = victory.BeginCombat();
            victory.EndCombat(victoryGeneration);
            victory.NotifyCombatEnded(victoryGeneration);
            new OutcomeCueRouter(victory).PlayFinalVictory(victoryGeneration);
            Assert.AreEqual(1, victory.PlayCount("sfx_combat_victory"));
            Assert.AreEqual(0, victory.PlayCount("sfx_reward_show"));
        }

        [Test]
        public void C65_GivenAPartyTurnEnding_WhenTheRealRouterRunsAfterSettle_ThenTheOutcomeCuePlaysOnce()
        {
            AudioCatalog catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>("Assets/Runtime/Content/Audio/AudioCatalog.asset");
            AudioMixDefinition mix = AssetDatabase.LoadAssetAtPath<AudioMixDefinition>("Assets/Runtime/Content/Audio/AudioMixDefinition.asset");
            AudioCueDefinition victory = catalog.Find("sfx_combat_victory");
            AudioCueDefinition reward = catalog.Find("sfx_reward_show");
            AudioCueDefinition defeat = catalog.Find("sfx_combat_defeat");
            AudioClip victoryClip = this.Own(AudioTestFactory.CreateClip("sfx_combat_victory", 0.3f));
            AudioClip rewardClip = this.Own(AudioTestFactory.CreateClip("sfx_reward_show", 0.3f));
            AudioClip defeatClip = this.Own(AudioTestFactory.CreateClip("sfx_combat_defeat", 0.3f));
            AudioClip[] victoryClips = victory.Clips;
            AudioClip[] rewardClips = reward.Clips;
            AudioClip[] defeatClips = defeat.Clips;
            this.AssignClips(victory, new[] { victoryClip });
            this.AssignClips(reward, new[] { rewardClip });
            this.AssignClips(defeat, new[] { defeatClip });
            try
            {
                SpyAudioOutput output = new SpyAudioOutput();
                FakeAudioClock clock = new FakeAudioClock();
                AudioService service = new AudioService(catalog, mix, output, new MemoryAudioVolumeStore(), clock, new System.Random(1));
                OutcomeCueRouter router = new OutcomeCueRouter(service);
                int generation = service.BeginCombat();
                service.SetCombatBusy(true);
                service.NotifyCombatEnded(generation);
                router.PlayNonFinalVictory(generation);
                Assert.AreEqual(0, output.CountPlaying(victoryClip), "Party-turn outcome must wait until presentation settles.");
                service.NotifyPresentationSettled();
                router.PlayNonFinalVictory(generation);
                Assert.AreEqual(1, output.CountPlaying(victoryClip));
                Assert.AreEqual(0, output.CountPlaying(rewardClip));
                Assert.AreEqual(1, output.CountPlaying(victoryClip));
                Assert.AreEqual(0, output.CountPlaying(rewardClip));
                clock.Advance(0.31f);
                service.Tick(0.31f);
                Assert.AreEqual(1, output.CountPlaying(rewardClip));

                SpyAudioOutput finalOutput = new SpyAudioOutput();
                AudioService finalService = new AudioService(catalog, mix, finalOutput, new MemoryAudioVolumeStore(), new FakeAudioClock(), new System.Random(1));
                int finalGeneration = finalService.BeginCombat();
                finalService.SetCombatBusy(true);
                finalService.NotifyPresentationSettled();
                finalService.EndCombat(finalGeneration);
                finalService.NotifyCombatEnded(finalGeneration);
                new OutcomeCueRouter(finalService).PlayFinalVictory(finalGeneration);
                Assert.AreEqual(1, finalOutput.CountPlaying(victoryClip));
                Assert.AreEqual(0, finalOutput.CountPlaying(rewardClip));

                SpyAudioOutput defeatOutput = new SpyAudioOutput();
                AudioService defeatService = new AudioService(catalog, mix, defeatOutput, new MemoryAudioVolumeStore(), new FakeAudioClock(), new System.Random(1));
                int defeatGeneration = defeatService.BeginCombat();
                defeatService.SetCombatBusy(true);
                defeatService.NotifyPresentationSettled();
                defeatService.EndCombat(defeatGeneration);
                defeatService.NotifyCombatEnded(defeatGeneration);
                new OutcomeCueRouter(defeatService).PlayDefeat(defeatGeneration);
                Assert.AreEqual(1, defeatOutput.CountPlaying(defeatClip));
                Assert.AreEqual(0, defeatOutput.CountPlaying(rewardClip));
            }
            finally
            {
                this.AssignClips(victory, victoryClips);
                this.AssignClips(reward, rewardClips);
                this.AssignClips(defeat, defeatClips);
            }
        }

        [Test]
        public void C66_GivenCombatEnded_WhenReturningToTitleBeforeOutcome_ThenNoOutcomeCuePlays()
        {
            FakeAudioService audio = new FakeAudioService();
            int generation = audio.BeginCombat();
            audio.SetCombatBusy(true);
            audio.PlayAfterSettle("sfx_combat_victory", generation, "outcome:victory:" + generation, "sfx_reward_show");
            new OutcomeCueRouter(audio).ReturnToTitleBeforeOutcome();
            audio.EndCombat(generation);
            Assert.AreEqual(0, audio.PlayCount("sfx_combat_victory"));
            Assert.AreEqual(0, audio.PlayCount("sfx_reward_show"));
        }

        [Test]
        public void C67_GivenABusyEncounter_WhenConfirmEndTurnOrChooseAbilityIsRejected_ThenRejectionPlaysOncePerInput()
        {
            CombatTestWorld world = OpenBusy();
            FakeAudioService audio = new FakeAudioService();
            world.Session.BusyRejected += () => audio.Play("sfx_combat_rejected");
            Character acting = world.SelectedCharacter();
            world.Session.Submit(CombatCommand.Confirm());
            world.Session.Submit(CombatCommand.EndTurn());
            world.Session.Submit(CombatCommand.ChooseAbility(world.AbilityIndex(acting, "attack")));
            Assert.AreEqual(3, audio.PlayCount("sfx_combat_rejected"));
        }

        [Test]
        public void C68_GivenABusyEncounter_WhenTheSameRejectedInputRepeats_ThenEachInputPlaysOnce()
        {
            CombatTestWorld world = OpenBusy();
            FakeAudioService audio = new FakeAudioService();
            world.Session.BusyRejected += () => audio.Play("sfx_combat_rejected");
            world.Session.Submit(CombatCommand.Confirm());
            world.Session.Submit(CombatCommand.Confirm());
            world.Session.Submit(CombatCommand.Confirm());
            Assert.AreEqual(3, audio.PlayCount("sfx_combat_rejected"));
        }

        [Test]
        public void C69_GivenAReadyEncounter_WhenConfirmSelectsOrMisses_ThenNoBusyRejectionPlays()
        {
            CombatTestWorld world = OpenPartyTurnWithTwoReadyMembers();
            FakeAudioService audio = new FakeAudioService();
            world.Session.BusyRejected += () => audio.Play("sfx_combat_rejected");
            Character other = OtherReady(world, world.Session.Selected);
            Assert.IsNotNull(other);
            world.Session.Submit(CombatCommand.Hover(other.Cell));
            world.Session.Submit(CombatCommand.Confirm());
            world.Session.Submit(CombatCommand.Hover(new CellCoord(0, 0)));
            world.Session.Submit(CombatCommand.Confirm());
            Assert.AreEqual(0, audio.PlayCount("sfx_combat_rejected"));
        }

        [Test]
        public void C70_GivenTheRejectionCue_WhenPlayedBesideAHit_ThenRejectionIsQuieterFromData()
        {
            AudioCueDefinition rejected = AssetDatabase.LoadAssetAtPath<AudioCueDefinition>("Assets/Runtime/Content/Audio/Combat/sfx_combat_rejected.asset");
            Assert.AreEqual(0.5f, rejected.BaseVolume);
            AudioClip rejectClip = this.Own(AudioTestFactory.CreateClip("reject"));
            AudioClip hitClip = this.Own(AudioTestFactory.CreateClip("hit"));
            AudioTestFactory.ServiceHarness harness = this.Harness(
                AudioTestFactory.CreateCue("sfx_combat_rejected", AudioChannel.Sfx, new[] { rejectClip }, baseVolume: rejected.BaseVolume, retrigger: 0f),
                AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { hitClip }, retrigger: 0f));
            harness.Service.Play("sfx_combat_rejected");
            harness.Service.Play("sfx_combat_hit");
            Assert.Less(harness.Output.FindPlaying(rejectClip).Volume, harness.Output.FindPlaying(hitClip).Volume);
        }

        [Test]
        public void C71_GivenAudioRequests_WhenCombatRuns_ThenBusyAndTurnStateStayOwnedByTheEncounter()
        {
            CombatTestWorld world = OpenBusy();
            bool busyBefore = world.Session.IsBusy;
            FakeAudioService audio = new FakeAudioService();
            audio.Play("sfx_combat_hit");
            Assert.AreEqual(busyBefore, world.Session.IsBusy);
            world.Session.FinishWalk();
            Assert.IsFalse(world.Session.IsBusy);
        }

        [Test]
        public void C76_GivenTheCommittedCatalog_ThenIdsAreUniqueAndLayoutMatchesD3()
        {
            AudioCatalog catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>("Assets/Runtime/Content/Audio/AudioCatalog.asset");
            HashSet<string> ids = new HashSet<string>();
            for (int i = 0; i < catalog.Cues.Length; i++)
            {
                Assert.IsTrue(ids.Add(catalog.Cues[i].CueId));
                string path = AssetDatabase.GetAssetPath(catalog.Cues[i]);
                StringAssert.StartsWith("Assets/Runtime/Content/Audio/", path);
                AudioCueDefinition cue = catalog.Cues[i];
                if (cue.CueId == "sfx_combat_miss")
                {
                    Assert.AreEqual(0, cue.Clips.Length);
                    Assert.IsTrue(cue.IntentionallySilent);
                    continue;
                }

                Assert.Greater(cue.Clips.Length, 0, cue.CueId);
                for (int clipIndex = 0; clipIndex < cue.Clips.Length; clipIndex++)
                {
                    Assert.IsNotNull(cue.Clips[clipIndex], cue.CueId);
                    string clipPath = AssetDatabase.GetAssetPath(cue.Clips[clipIndex]);
                    StringAssert.StartsWith("Assets/Runtime/Content/Audio/", clipPath);
                    StringAssert.StartsWith(cue.CueId + "_", Path.GetFileNameWithoutExtension(clipPath));
                }
            }

            Assert.IsTrue(ids.Contains("sfx_combat_miss"));
            Assert.IsFalse(ids.Contains("mus_combat_stone_ford"));
            Assert.IsFalse(ids.Contains("sfx_combat_teardown"));
        }

        [Test]
        public void C79_GivenFakeAudioService_WhenCallerTestsUseIt_ThenItRecordsRequestsAndImplementsTheContract()
        {
            FakeAudioService audio = new FakeAudioService();
            audio.Play("sfx_combat_hit", 9);
            audio.PlayMusic("mus_town_loop");
            Assert.AreEqual("sfx_combat_hit", audio.Played[0]);
            Assert.AreEqual(9, audio.LastOwner);
            Assert.DoesNotThrow(() => audio.PauseCombat());
        }

        [Test]
        public void C81_GivenCombatPaused_WhenResumeRuns_ThenCombatAudioResumesAndThePauseDuckReleases()
        {
            AudioTestFactory.ServiceHarness harness = this.CreateBedHarness();
            harness.Service.BeginCombat();
            harness.Service.PauseCombat();
            this.Step(harness, 0.2f, 0.02f);
            harness.Service.ResumeCombat();
            this.Step(harness, 0.2f, 0.02f);
            Assert.AreEqual(1f, harness.Service.DebugBedVolume(AudioChannel.Music), 0.005f);
        }

        [Test]
        public void C82_GivenAudioTests_WhenTheyFinish_ThenTimeScaleListenerAndPrefsAreRestoredByTeardown()
        {
            Assert.AreEqual(this.previousTimeScale, Time.timeScale);
            Assert.AreEqual(this.previousListenerPause, AudioListener.pause);
            string master = PlayerPrefsVolumeStore.KeyPrefix + AudioService.MasterKey + PlayerPrefsVolumeStore.VersionSuffix;
            PlayerPrefs.SetFloat(master, 0.8f);
            PlayerPrefs.Save();
            AudioPlayerPrefsSnapshot stored = AudioPlayerPrefsSnapshot.Capture();
            PlayerPrefs.SetFloat(master, 0.25f);
            stored.Restore();
            Assert.IsTrue(PlayerPrefs.HasKey(master));
            Assert.AreEqual(0.8f, PlayerPrefs.GetFloat(master), 0.0001f);
            this.prefs.Restore();
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Warning)
            {
                this.warnings.Add(condition);
            }
        }

        private int CountWarningsContaining(string text)
        {
            int count = 0;
            for (int i = 0; i < this.warnings.Count; i++)
            {
                if (this.warnings[i].Contains(text))
                {
                    count++;
                }
            }

            return count;
        }

        private T Own<T>(T asset) where T : Object
        {
            this.owned.Add(asset);
            return asset;
        }

        private AudioTestFactory.ServiceHarness CreateDefaultHarness()
        {
            return this.Harness(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { this.Own(AudioTestFactory.CreateClip("music", 2f)) }, loop: true),
                AudioTestFactory.CreateCue("amb_town_loop", AudioChannel.Ambience, new[] { this.Own(AudioTestFactory.CreateClip("ambience", 2f)) }, loop: true),
                AudioTestFactory.CreateCue("sfx_combat_hit", AudioChannel.Sfx, new[] { this.Own(AudioTestFactory.CreateClip("hit")) }),
                AudioTestFactory.CreateCue("ui_combat_select", AudioChannel.Ui, new[] { this.Own(AudioTestFactory.CreateClip("ui")) }));
        }

        private AudioTestFactory.ServiceHarness CreateBedHarness()
        {
            return this.Harness(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { this.Own(AudioTestFactory.CreateClip("music", 2f)) }, loop: true),
                AudioTestFactory.CreateCue("amb_town_loop", AudioChannel.Ambience, new[] { this.Own(AudioTestFactory.CreateClip("ambience", 2f)) }, loop: true));
        }

        private AudioTestFactory.ServiceHarness CreateRankOneBedHarness()
        {
            AudioTestFactory.ServiceHarness harness = this.Harness(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { this.Own(AudioTestFactory.CreateClip("music", 2f)) }, loop: true),
                AudioTestFactory.CreateCue("amb_town_loop", AudioChannel.Ambience, new[] { this.Own(AudioTestFactory.CreateClip("ambience", 2f)) }, loop: true),
                AudioTestFactory.CreateCue("sfx_combat_killed", AudioChannel.Sfx, new[] { this.Own(AudioTestFactory.CreateClip("killed", 2f)) }, rank: 1, retrigger: 0f, lifetime: AudioCueLifetime.Combat));
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.PlayAmbience("amb_town_loop");
            return harness;
        }

        private AudioTestFactory.ServiceHarness Harness(params AudioCueDefinition[] cues)
        {
            for (int i = 0; i < cues.Length; i++)
            {
                this.Own(cues[i]);
            }

            AudioCatalog catalog = this.Own(AudioTestFactory.CreateCatalog(cues));
            AudioMixDefinition mix = this.Own(AudioTestFactory.CreateMix());
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, mix);
            if (catalog.Find("mus_town_loop") != null)
            {
                harness.Service.PlayMusic("mus_town_loop");
            }

            if (catalog.Find("amb_town_loop") != null)
            {
                harness.Service.PlayAmbience("amb_town_loop");
            }

            return harness;
        }

        private void AssertCrossfade(AudioChannel channel, string fromId, string toId)
        {
            AudioClip from = this.Own(AudioTestFactory.CreateClip(fromId, 2f));
            AudioClip to = this.Own(AudioTestFactory.CreateClip(toId, 2f));
            AudioTestFactory.ServiceHarness harness = this.Harness(
                AudioTestFactory.CreateCue(fromId, channel, new[] { from }, loop: true),
                AudioTestFactory.CreateCue(toId, channel, new[] { to }, loop: true));
            if (channel == AudioChannel.Music)
            {
                harness.Service.PlayMusic(fromId);
                harness.Service.PlayMusic(toId);
            }
            else
            {
                harness.Service.PlayAmbience(fromId);
                harness.Service.PlayAmbience(toId);
            }

            AudioTestFactory.Tick(harness, 0.5f);
            Assert.IsNotNull(harness.Output.FindPlaying(from));
            Assert.IsNotNull(harness.Output.FindPlaying(to));
            AudioTestFactory.Tick(harness, 0.5f);
            Assert.AreEqual(0, harness.Output.CountPlaying(from));
            Assert.AreEqual(1, harness.Output.CountPlaying(to));
        }

        private AudioTestFactory.ServiceHarness CreateOverlapHarness(float pauseDb, float pauseFade, float rankRelease, float rankSeconds)
        {
            AudioClip music = this.Own(AudioTestFactory.CreateClip("music", 4f));
            AudioClip ambience = this.Own(AudioTestFactory.CreateClip("ambience", 4f));
            AudioClip victory = this.Own(AudioTestFactory.CreateClip("victory", rankSeconds));
            AudioCatalog catalog = this.Own(AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { music }, loop: true),
                AudioTestFactory.CreateCue("amb_town_loop", AudioChannel.Ambience, new[] { ambience }, loop: true),
                AudioTestFactory.CreateCue("sfx_combat_victory", AudioChannel.Sfx, new[] { victory }, rank: 1, retrigger: 0f, lifetime: AudioCueLifetime.Outcome)));
            AudioMixDefinition mix = this.Own(AudioTestFactory.CreateMix(pauseDb: pauseDb, pauseFade: pauseFade, duckRelease: rankRelease));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, mix);
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.PlayAmbience("amb_town_loop");
            return harness;
        }

        private void RunShallowPauseOverlap(bool pauseFirst, bool rankEndsFirst)
        {
            float rankSeconds = rankEndsFirst ? 0.5f : 2f;
            AudioTestFactory.ServiceHarness harness = this.CreateOverlapHarness(2f, 0.2f, 0.4f, rankSeconds);
            harness.Service.BeginCombat();
            if (pauseFirst)
            {
                harness.Service.PauseCombat();
                this.Step(harness, 0.2f, 0.01f);
                harness.Service.Play("sfx_combat_victory");
                this.Step(harness, 0.05f, 0.01f);
            }
            else
            {
                harness.Service.Play("sfx_combat_victory");
                this.Step(harness, 0.05f, 0.01f);
                harness.Service.PauseCombat();
                this.Step(harness, 0.2f, 0.01f);
            }

            AssertBothDb(harness, 4f);
            if (rankEndsFirst)
            {
                float clipPlayed = pauseFirst ? 0.05f : 0.25f;
                this.Step(harness, rankSeconds - clipPlayed + 0.02f, 0.01f);
                this.AssertMonotonicToDb(harness, 2f, 0.4f, rising: true);
                harness.Service.ResumeCombat();
                this.AssertMonotonicToDb(harness, 0f, 0.2f, rising: true);
            }
            else
            {
                harness.Service.ResumeCombat();
                this.Step(harness, 0.2f, 0.01f);
                AssertBothDb(harness, 4f);
                this.Step(harness, 2.1f, 0.05f);
                this.AssertMonotonicToDb(harness, 0f, 0.4f, rising: true);
            }
        }

        private void RunReversedOverlap(float pauseDb, bool pauseFirst, bool rankEndsFirst)
        {
            float rankSeconds = rankEndsFirst ? 1.2f : 3f;
            AudioTestFactory.ServiceHarness harness = this.CreateOverlapHarness(pauseDb, 0.6f, 0.15f, rankSeconds);
            harness.Service.BeginCombat();
            if (pauseFirst)
            {
                harness.Service.PauseCombat();
                this.Step(harness, 0.6f, 0.01f);
                harness.Service.Play("sfx_combat_victory");
                this.Step(harness, 0.05f, 0.01f);
            }
            else
            {
                harness.Service.Play("sfx_combat_victory");
                this.Step(harness, 0.05f, 0.01f);
                harness.Service.PauseCombat();
                this.Step(harness, 0.6f, 0.01f);
            }

            float overlapDb = Mathf.Max(pauseDb, 4f);
            AssertBothDb(harness, overlapDb);
            float startMusic = harness.Service.DebugBedVolume(AudioChannel.Music);
            if (rankEndsFirst)
            {
                float played = pauseFirst ? 0.05f : 0.65f;
                this.Step(harness, rankSeconds - played + 0.02f, 0.01f);
                float remaining = pauseDb;
                float releaseStartMusic = harness.Service.DebugBedVolume(AudioChannel.Music);
                float releaseStartAmbience = harness.Service.DebugBedVolume(AudioChannel.Ambience);
                this.Step(harness, 0.07f, 0.01f);
                if (remaining + 0.05f < overlapDb)
                {
                    float midMusic = harness.Service.DebugBedVolume(AudioChannel.Music);
                    float midAmbience = harness.Service.DebugBedVolume(AudioChannel.Ambience);
                    Assert.Greater(midMusic, releaseStartMusic + 0.001f);
                    Assert.Greater(midAmbience, releaseStartAmbience + 0.001f);
                    Assert.Less(this.DbOf(midMusic), overlapDb - 0.2f);
                    Assert.Greater(this.DbOf(midMusic), remaining + 0.2f);
                    Assert.Less(this.DbOf(midAmbience), overlapDb - 0.2f);
                    Assert.Greater(this.DbOf(midAmbience), remaining + 0.2f);
                    this.Step(harness, 0.08f, 0.01f);
                    AssertBothDb(harness, remaining);
                }
                else
                {
                    AssertBothDb(harness, overlapDb);
                    this.Step(harness, 0.08f, 0.01f);
                    AssertBothDb(harness, overlapDb);
                }
            }
            else
            {
                harness.Service.ResumeCombat();
                float startAmbience = harness.Service.DebugBedVolume(AudioChannel.Ambience);
                this.Step(harness, 0.25f, 0.01f);
                float midMusic = harness.Service.DebugBedVolume(AudioChannel.Music);
                float midAmbience = harness.Service.DebugBedVolume(AudioChannel.Ambience);
                if (overlapDb > 4.2f)
                {
                    Assert.Greater(midMusic, startMusic + 0.001f);
                    Assert.Greater(midAmbience, startAmbience + 0.001f);
                    Assert.Less(this.DbOf(midMusic), overlapDb - 0.2f);
                    Assert.Greater(this.DbOf(midMusic), 4.2f);
                    Assert.Less(this.DbOf(midAmbience), overlapDb - 0.2f);
                    Assert.Greater(this.DbOf(midAmbience), 4.2f);
                }
                else
                {
                    AssertBothDb(harness, 4f);
                }

                this.Step(harness, 0.35f, 0.01f);
                AssertBothDb(harness, 4f);
            }
        }

        private void AssertSerializedPause(float db, float fade)
        {
            AudioMixDefinition mix = this.Own(ScriptableObject.CreateInstance<AudioMixDefinition>());
            SerializedObject serialized = new SerializedObject(mix);
            serialized.FindProperty("pauseAttenuationDb").floatValue = db;
            serialized.FindProperty("pauseFadeSeconds").floatValue = fade;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AudioClip music = this.Own(AudioTestFactory.CreateClip("music", 2f));
            AudioClip ambience = this.Own(AudioTestFactory.CreateClip("ambience", 2f));
            AudioClip victory = this.Own(AudioTestFactory.CreateClip("victory", 2f));
            AudioCatalog catalog = this.Own(AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { music }, loop: true),
                AudioTestFactory.CreateCue("amb_town_loop", AudioChannel.Ambience, new[] { ambience }, loop: true),
                AudioTestFactory.CreateCue("sfx_combat_victory", AudioChannel.Sfx, new[] { victory }, rank: 1, retrigger: 0f, lifetime: AudioCueLifetime.Outcome)));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, mix);
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.PlayAmbience("amb_town_loop");
            harness.Service.BeginCombat();
            harness.Service.PauseCombat();
            this.Step(harness, fade, 0.01f);
            AssertBothDb(harness, db);
            harness.Service.ResumeCombat();
            this.Step(harness, fade, 0.01f);
            Assert.AreEqual(1f, harness.Service.DebugBedVolume(AudioChannel.Music), 0.02f);
            harness.Service.Play("sfx_combat_victory");
            this.Step(harness, 0.05f, 0.01f);
            harness.Service.PauseCombat();
            this.Step(harness, fade, 0.01f);
            harness.Service.ResumeCombat();
            this.Step(harness, fade, 0.01f);
            AssertBothDb(harness, 4f);
        }

        private void AssertBothDb(AudioTestFactory.ServiceHarness harness, float db)
        {
            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Music), db);
            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Ambience), db);
        }

        private void AssertMonotonicToDb(AudioTestFactory.ServiceHarness harness, float targetDb, float duration, bool rising)
        {
            float previous = harness.Service.DebugBedVolume(AudioChannel.Music);
            int steps = Mathf.RoundToInt(duration / 0.01f);
            for (int i = 0; i < steps; i++)
            {
                AudioTestFactory.Tick(harness, 0.01f);
                float music = harness.Service.DebugBedVolume(AudioChannel.Music);
                if (rising)
                {
                    Assert.GreaterOrEqual(music, previous - 0.0001f);
                }
                else
                {
                    Assert.LessOrEqual(music, previous + 0.0001f);
                }

                previous = music;
            }

            if (targetDb <= 0f)
            {
                Assert.AreEqual(1f, harness.Service.DebugBedVolume(AudioChannel.Music), 0.02f);
                Assert.AreEqual(1f, harness.Service.DebugBedVolume(AudioChannel.Ambience), 0.02f);
            }
            else
            {
                AssertBothDb(harness, targetDb);
            }
        }

        private float DbOf(float linear)
        {
            return linear <= 0f ? 120f : -20f * Mathf.Log10(linear);
        }

        private void AssertPauseDepth(float db)
        {
            AudioClip music = this.Own(AudioTestFactory.CreateClip("music", 2f));
            AudioClip ambience = this.Own(AudioTestFactory.CreateClip("ambience", 2f));
            AudioCatalog catalog = this.Own(AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { music }, loop: true),
                AudioTestFactory.CreateCue("amb_town_loop", AudioChannel.Ambience, new[] { ambience }, loop: true)));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, this.Own(AudioTestFactory.CreateMix(pauseDb: db)));
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.PlayAmbience("amb_town_loop");
            harness.Service.BeginCombat();
            harness.Service.PauseCombat();
            this.Step(harness, 0.2f, 0.02f);
            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Music), db);
            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Ambience), db);
        }

        private void AssertPauseFade(float seconds)
        {
            AudioClip music = this.Own(AudioTestFactory.CreateClip("music", 2f));
            AudioClip ambience = this.Own(AudioTestFactory.CreateClip("ambience", 2f));
            AudioCatalog catalog = this.Own(AudioTestFactory.CreateCatalog(
                AudioTestFactory.CreateCue("mus_town_loop", AudioChannel.Music, new[] { music }, loop: true),
                AudioTestFactory.CreateCue("amb_town_loop", AudioChannel.Ambience, new[] { ambience }, loop: true)));
            AudioTestFactory.ServiceHarness harness = AudioTestFactory.CreateHarness(catalog, this.Own(AudioTestFactory.CreateMix(pauseFade: seconds)));
            harness.Service.PlayMusic("mus_town_loop");
            harness.Service.PlayAmbience("amb_town_loop");
            harness.Service.BeginCombat();
            harness.Service.PauseCombat();
            this.Step(harness, seconds * 0.5f, 0.01f);
            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Music), 3f);
            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Ambience), 3f);
            this.Step(harness, seconds * 0.5f, 0.01f);
            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Music), 6f);
            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Ambience), 6f);
            harness.Service.ResumeCombat();
            this.Step(harness, seconds * 0.5f, 0.01f);
            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Music), 3f);
            AssertDb(harness.Service.DebugBedVolume(AudioChannel.Ambience), 3f);
            this.Step(harness, seconds * 0.5f, 0.01f);
            Assert.AreEqual(1f, harness.Service.DebugBedVolume(AudioChannel.Music), 0.02f);
            Assert.AreEqual(1f, harness.Service.DebugBedVolume(AudioChannel.Ambience), 0.02f);
        }

        private void AssertTailBackToBaseline(AudioTestFactory.ServiceHarness harness, float remainingClipSeconds, float releaseSeconds)
        {
            this.Step(harness, remainingClipSeconds, 0.01f);
            AssertBothDb(harness, 4f);
            bool sawMidRelease = false;
            float elapsed = 0f;
            while (elapsed < releaseSeconds + 0.05f)
            {
                AudioTestFactory.Tick(harness, 0.01f);
                elapsed += 0.01f;
                float musicDb = this.DbOf(harness.Service.DebugBedVolume(AudioChannel.Music));
                float ambienceDb = this.DbOf(harness.Service.DebugBedVolume(AudioChannel.Ambience));
                if (musicDb > 0.4f && musicDb < 3.6f)
                {
                    sawMidRelease = true;
                    Assert.Greater(ambienceDb, 0.4f);
                    Assert.Less(ambienceDb, 3.6f);
                }
            }

            Assert.IsTrue(sawMidRelease, "Rank-1 release should pass through a mid-fade level before baseline.");
            Assert.AreEqual(1f, harness.Service.DebugBedVolume(AudioChannel.Music), 0.02f);
            Assert.AreEqual(1f, harness.Service.DebugBedVolume(AudioChannel.Ambience), 0.02f);
        }

        private void AssignClips(AudioCueDefinition cue, AudioClip[] clips)
        {
            System.Reflection.FieldInfo field = typeof(AudioCueDefinition).GetField("clips", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field.SetValue(cue, clips);
        }

        private void Step(AudioTestFactory.ServiceHarness harness, float total, float step)
        {
            float elapsed = 0f;
            while (elapsed + 0.0001f < total)
            {
                float delta = Mathf.Min(step, total - elapsed);
                AudioTestFactory.Tick(harness, delta);
                elapsed += delta;
            }
        }

        private static void AssertDb(float linear, float db)
        {
            float actualDb = linear <= 0f ? 120f : -20f * Mathf.Log10(linear);
            Assert.AreEqual(db, actualDb, 0.1f);
        }

        private static int CountOccurrences(string text, string value)
        {
            int count = 0;
            int index = 0;
            while ((index = text.IndexOf(value, index)) >= 0)
            {
                count++;
                index += value.Length;
            }

            return count;
        }

        private static int IndexOf(FakeAudioService audio, string cueId)
        {
            for (int i = 0; i < audio.Played.Count; i++)
            {
                if (audio.Played[i] == cueId)
                {
                    return i;
                }
            }

            return -1;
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

        private static CombatTestWorld OpenBusy()
        {
            CombatTestWorld world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character acting = world.SelectedCharacter();
            world.Ready(acting);
            world.Session.Select(acting.Uid);
            world.Session.TryMove(acting.Uid, FirstReachable(world, acting.Uid));
            return world;
        }

        private static CellCoord FirstReachable(CombatTestWorld world, int uid)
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

        private static Character OtherReady(CombatTestWorld world, int actingUid)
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

        private sealed class PlayerPrefsSnapshot
        {
            private readonly Dictionary<string, float> floats = new Dictionary<string, float>();
            private readonly Dictionary<string, string> strings = new Dictionary<string, string>();
            private readonly HashSet<string> missing = new HashSet<string>();

            public static PlayerPrefsSnapshot Capture()
            {
                PlayerPrefsSnapshot snapshot = new PlayerPrefsSnapshot();
                string[] keys =
                {
                    Key(AudioService.MasterKey),
                    Key(AudioService.MusicKey),
                    Key(AudioService.AmbienceKey),
                    Key(AudioService.SfxKey),
                    Key(AudioService.UiKey)
                };
                for (int i = 0; i < keys.Length; i++)
                {
                    if (!PlayerPrefs.HasKey(keys[i]))
                    {
                        snapshot.missing.Add(keys[i]);
                    }
                    else
                    {
                        snapshot.floats[keys[i]] = PlayerPrefs.GetFloat(keys[i], 1f);
                        snapshot.strings[keys[i]] = PlayerPrefs.GetString(keys[i], string.Empty);
                    }
                }

                return snapshot;
            }

            public void Restore()
            {
                foreach (string key in this.missing)
                {
                    PlayerPrefs.DeleteKey(key);
                }

                foreach (KeyValuePair<string, float> pair in this.floats)
                {
                    if (!string.IsNullOrEmpty(this.strings[pair.Key]) && this.strings[pair.Key] != pair.Value.ToString())
                    {
                        PlayerPrefs.SetString(pair.Key, this.strings[pair.Key]);
                    }
                    else
                    {
                        PlayerPrefs.SetFloat(pair.Key, pair.Value);
                    }
                }

                PlayerPrefs.Save();
            }

            private static string Key(string name)
            {
                return PlayerPrefsVolumeStore.KeyPrefix + name + PlayerPrefsVolumeStore.VersionSuffix;
            }
        }
    }
}
