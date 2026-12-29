# Audio usage

This note is for Design, Audio, and gameplay programmers. Cue ids, ranks, and timing live on the [audio cue sheet](audio-cue-sheet.md). Clip import is a later Subtask; cue definitions currently ship with empty clip lists, so requests warn once and stay silent. `sfx_combat_miss` is marked intentionally silent until TAC-154 and logs no missing-clip warning.

## Add a cue

1. Create an `AudioCueDefinition` under `Assets/Runtime/Content/Audio/<Context>/`, named by cue id, for example `Combat/sfx_combat_hit.asset`.
2. Set the cue id, channel (`Music`, `Ambience`, `Sfx`, or `Ui`), base volume, overlap cap, overflow policy, priority rank, retrigger window, loop, and lifetime (`Combat`, `Outcome`, or `Persistent`).
3. Assign clips when they exist. Variations use the clip name `<cueId>_01`, `<cueId>_02`, and so on.
4. Add the definition to `Assets/Runtime/Content/Audio/AudioCatalog.asset`.

Context folders are PascalCase: `Adventure`, `Campsite`, `Combat`, `Common`, `Doors`, `Items`, `Party`, `Prepare`, `Reward`, `Stash`, `Town`. Create a folder only when it has files.

The Combat UI cues `ui_combat_select` and `ui_combat_pause` live in `Combat/` and keep the UI channel.

## Assign a channel

The cue definition owns the channel. Mix gains, crossfade times, rank-1 ducking, pause attenuation, pause fade, and the global voice limit live on `AudioMixDefinition.asset`. Player volumes persist as device preferences, separate from Adventure saves.

Default channel gains and cue base volumes are 1. Rejection uses a quieter base volume. Clips play at unity gain; do not add extra channel offsets on top of pre-normalized files.

## Request a cue from gameplay or presentation

Presentation and gameplay call `IAudioService` with a cue id:

```csharp
this.audioService.Play("sfx_combat_hit", characterId);
this.audioService.PlayMusic("mus_town_loop");
this.audioService.PlayAfterSettle("sfx_combat_turn_party", generation, "turn:" + generation + ":" + sequence);
```

Code never references an `AudioClip`. Action sounds start from `CharacterView` motion callbacks. Turn, Victory, Defeat, and Reward cues wait until the Combat Encounter is not busy. Turn-ready uses `sfx_combat_turn_party` once per Party turn. A non-final Victory plays `sfx_combat_victory`, then `sfx_reward_show` after Victory finishes. Final Victory plays `sfx_combat_victory` once on Summary and does not play Reward. `sfx_combat_miss` is marked intentionally silent in data and stays silent until a miss result exists.

Volume setters clamp to 0–1. NaN and infinity fall back to 1. Requesting the outgoing Music or Ambience track during a crossfade fades back to it from the current levels without restarting it.

Pause freezes Combat-lifetime voices and fades Music and Ambience down by the mix asset's pause attenuation (starting value 6 dB) over the pause fade (starting value 0.2 s). Resume fades them back. Rank-1 ducking and pause ducking combine by taking the larger attenuation. When one of those ducks ends, both buses move to the remaining duck's depth using the ending duck's fade. Teardown stops Combat voices and drops pending Combat cues. Outcome cues use Outcome lifetime so they can play after teardown.

## Use the fake service in tests

EditMode Combat timing tests use `FakeAudioService`, which records cue ids and applies the same settle gate. Service tests use isolated ScriptableObject instances, a spy output, a stepped unscaled clock, seeded randomness, an in-memory settings store, and `AudioClip.Create` or null clips. Do not depend on imported files.

Editor verification: **Tactics → Audio Verification** in Play mode.
