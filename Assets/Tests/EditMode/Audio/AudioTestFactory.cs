using Tactics.Runtime.Application.Audio;
using Tactics.Runtime.Infrastructure.Audio;
using UnityEngine;

namespace Tactics.Tests.EditMode.Audio
{
    internal static class AudioTestFactory
    {
        public static AudioClip CreateClip(string name, float seconds = 0.25f)
        {
            int samples = Mathf.Max(1, Mathf.CeilToInt(seconds * 44100f));
            AudioClip clip = AudioClip.Create(name, samples, 1, 44100, false);
            clip.name = name;
            return clip;
        }

        public static AudioCueDefinition CreateCue(
            string cueId,
            AudioChannel channel,
            AudioClip[] clips,
            float baseVolume = 1f,
            int maxCopies = 4,
            AudioOverflowPolicy overflow = AudioOverflowPolicy.Drop,
            int rank = 5,
            float retrigger = 0f,
            bool loop = false,
            AudioCueLifetime lifetime = AudioCueLifetime.Persistent,
            bool randomPick = true,
            bool avoidRepeat = true,
            float pitchMin = 1f,
            float pitchMax = 1f,
            bool oneVoicePerOwner = false)
        {
            AudioCueDefinition definition = ScriptableObject.CreateInstance<AudioCueDefinition>();
            definition.ConfigureForTests(
                cueId,
                clips,
                channel,
                baseVolume,
                randomPick,
                avoidRepeat,
                pitchMin,
                pitchMax,
                maxCopies,
                overflow,
                rank,
                retrigger,
                loop,
                lifetime,
                oneVoicePerOwner);
            return definition;
        }

        public static AudioMixDefinition CreateMix(
            float pauseDb = 6f,
            float pauseFade = 0.2f,
            float duckDb = 4f,
            float duckAttack = 0.05f,
            float duckRelease = 0.4f,
            float crossfade = 1f,
            int voiceLimit = 32)
        {
            AudioMixDefinition mix = ScriptableObject.CreateInstance<AudioMixDefinition>();
            mix.ConfigureForTests(1f, 1f, 1f, 1f, crossfade, crossfade, true, duckDb, duckAttack, duckRelease, pauseDb, pauseFade, voiceLimit);
            return mix;
        }

        public static AudioCatalog CreateCatalog(params AudioCueDefinition[] cues)
        {
            AudioCatalog catalog = ScriptableObject.CreateInstance<AudioCatalog>();
            catalog.ConfigureForTests(
                cues,
                "mus_town_loop",
                "amb_town_loop",
                "mus_adventure_loop",
                "amb_adventure_doors",
                "mus_campsite_loop",
                "amb_campsite_loop",
                "mus_combat_loop",
                "amb_combat_loop");
            return catalog;
        }

        public static ServiceHarness CreateHarness(AudioCatalog catalog, AudioMixDefinition mix, MemoryAudioVolumeStore store = null)
        {
            FakeAudioOutput output = new FakeAudioOutput();
            FakeAudioClock clock = new FakeAudioClock();
            MemoryAudioVolumeStore volumeStore = store ?? new MemoryAudioVolumeStore();
            AudioService service = new AudioService(catalog, mix, output, volumeStore, clock, new System.Random(1));
            ServiceHarness harness = new ServiceHarness();
            harness.Service = service;
            harness.Output = output;
            harness.Clock = clock;
            harness.Store = volumeStore;
            return harness;
        }

        public static void Tick(ServiceHarness harness, float seconds)
        {
            harness.Clock.Advance(seconds);
            harness.Service.Tick(seconds);
            harness.Output.Tick(seconds);
        }

        internal sealed class ServiceHarness
        {
            public AudioService Service;
            public FakeAudioOutput Output;
            public FakeAudioClock Clock;
            public MemoryAudioVolumeStore Store;
        }
    }
}
