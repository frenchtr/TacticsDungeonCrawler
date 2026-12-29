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
using Tactics.Runtime.Presentation.Combat;
using Tactics.Runtime.Presentation.Content;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.PlayMode.Audio
{
    public class AudioServicePlayModeTests
    {
        private const string CatalogPath = "Assets/Runtime/Content/GameCatalogAsset.asset";

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            PlayerPrefs.DeleteKey(PlayerPrefsVolumeStore.KeyPrefix + AudioService.MasterKey + PlayerPrefsVolumeStore.VersionSuffix);
            PlayerPrefs.DeleteKey(PlayerPrefsVolumeStore.KeyPrefix + AudioService.MusicKey + PlayerPrefsVolumeStore.VersionSuffix);
            PlayerPrefs.DeleteKey(PlayerPrefsVolumeStore.KeyPrefix + AudioService.AmbienceKey + PlayerPrefsVolumeStore.VersionSuffix);
            PlayerPrefs.DeleteKey(PlayerPrefsVolumeStore.KeyPrefix + AudioService.SfxKey + PlayerPrefsVolumeStore.VersionSuffix);
            PlayerPrefs.DeleteKey(PlayerPrefsVolumeStore.KeyPrefix + AudioService.UiKey + PlayerPrefsVolumeStore.VersionSuffix);
            yield return null;
        }

        [UnityTest]
        public IEnumerator GivenRunningCombat_WhenACharacterWalksHitsIsKilledOrTeleports_ThenTheMatchingCueStartsOnTheSameFrame()
        {
            // Given
            yield return SceneManager.LoadSceneAsync("SampleScene");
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
            walker.WalkStepStarted += () => { heardFootstep = audio.Heard("sfx_combat_footstep"); };

            // When
            CellCoord destination = FirstReachable(session);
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
            session.FinishWalk();
            yield return null;

            CharacterView target = FindLivingEnemy();
            Assert.IsNotNull(target);
            bool heardHit = false;
            bool heardKilled = false;
            target.PunchStarted += () => { heardHit = audio.Heard("sfx_combat_hit"); };
            target.ShrinkStarted += () => { heardKilled = audio.Heard("sfx_combat_killed"); };

            int guard = 12;
            while (target.Snapshot != null && target.Snapshot.IsAlive && guard > 0)
            {
                guard--;
                if (session.IsBusy)
                {
                    session.FinishResolve();
                    yield return null;
                    continue;
                }

                if (session.CurrentSide != "party" || session.Selected <= 0)
                {
                    yield return null;
                    continue;
                }

                int attack = AbilityIndex(session.Snapshot(session.Selected), "attack");
                session.Submit(CombatCommand.ChooseAbility(attack));
                session.Submit(CombatCommand.Hover(target.Snapshot.Cell));
                CombatCommandResult confirm = session.Submit(CombatCommand.Confirm());
                if (!confirm.IsOk)
                {
                    CellCoord closer = FirstReachable(session);
                    session.TryMove(session.Selected, closer);
                    yield return null;
                    session.FinishWalk();
                }

                timeout = 1f;
                while (session.IsBusy && timeout > 0f)
                {
                    timeout -= Time.unscaledDeltaTime;
                    yield return null;
                }

                if (session.IsBusy)
                {
                    session.FinishResolve();
                }

                yield return null;
            }

            Assert.IsTrue(heardHit || heardKilled, "Hit or Killed cue should start with the matching motion.");

            bool heardTeleport = false;
            walker.TeleportArrived += () => { heardTeleport = audio.Heard("sfx_combat_teleport_arrive"); };
            walker.SnapToCell();
            Assert.IsTrue(heardTeleport, "Teleport cue should start on the same frame as SnapToCell.");

            encounter.TearDownFight();
            audio.Dispose();
        }

        [UnityTest]
        public IEnumerator GivenAPlayingCombatSfx_WhenCombatPauses_ThenTheSourcePositionStaysFixedUntilResumeAndStopsOnTearDown()
        {
            // Given
            yield return SceneManager.LoadSceneAsync("SampleScene");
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

        private static CellCoord FirstReachable(CombatSession session)
        {
            foreach (KeyValuePair<CellCoord, int> reachable in session.Board().Reachable)
            {
                if (reachable.Value > 0)
                {
                    return reachable.Key;
                }
            }

            Assert.Fail("No reachable Cell.");
            return CellCoord.None;
        }

        private static int AbilityIndex(CharacterSnapshot snapshot, string abilityId)
        {
            if (snapshot == null)
            {
                return 0;
            }

            for (int i = 0; i < snapshot.Abilities.Count; i++)
            {
                if (snapshot.Abilities[i].TemplateId == abilityId)
                {
                    return i;
                }
            }

            return 0;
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
                AudioCueDefinition[] cues =
                {
                    MakeCue("sfx_combat_footstep", AudioChannel.Sfx, footstep, AudioCueLifetime.Combat, true),
                    MakeCue("sfx_combat_hit", AudioChannel.Sfx, hit, AudioCueLifetime.Combat, false),
                    MakeCue("sfx_combat_killed", AudioChannel.Sfx, killed, AudioCueLifetime.Combat, false),
                    MakeCue("sfx_combat_teleport_arrive", AudioChannel.Sfx, teleport, AudioCueLifetime.Combat, false),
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
