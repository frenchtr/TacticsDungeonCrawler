# Audio Direction

**Status:** Draft. Every proposal in this document is pending Travis approval unless it restates a settled decision.
**Settled:** Travis approved a minimal built-in Unity audio service with four channels, Music, Ambience, SFX, and UI, plus master volume. No middleware (no FMOD, no Wwise).
**Companions:** [Audio Cue Sheet](audio-cue-sheet.md), [Audio Sourcing Options](audio-sourcing-options.md).
**Sources:** [GLOSSARY.md](../../GLOSSARY.md), [Experience and Craft](../rules/experience-and-craft.md), [ADR 0012](../adr/0012-combat-encounter-stays-busy-until-presentation-settles.md), and the design docs.

The repo has no audio assets and no dedicated audio code today. `Docs/rules/` names `AudioService` and `DoorAudio` only as illustrative examples. This document proposes direction. It does not add systems, screens, or rules.

## Goal

Readable play comes first. Sound supports the gameplay cues on the **Grid**, the HUD, and each screen, and never hides them.

For every cue, the player should still be able to tell what happened, why it happened, and what they can do next. [Experience and Craft](../rules/experience-and-craft.md) asks whether timing, camera, VFX, audio, and input lock help the action or hide it. Audio follows that check.

- A sound never replaces a visual cue. Hit, miss, **Killed**, rejected actions, **Turn** state, and **Party** **Health** stay readable with sound off.
- A sound never plays before the moment it describes, and never after that moment has stopped mattering.
- Repeated sounds stay quiet and short, so frequent actions do not tire the player or cover rarer, more important cues.

## Tonal direction

No tonal direction is recorded in the design docs. Two options are proposed. **Pending Travis approval.**

### Option A: Grounded fantasy, dry and close (recommended)

- Short, dry, physical sounds: weapon impacts, cloth, leather, stone, wood, glass for **Consumables**.
- Music is sparse and low in the mix. **Town** and **Campsite** are calm. **Combat** adds pulse without becoming loud.
- Ambience is a quiet bed that sets place, never a layer that competes with hits.
- UI sounds are small and soft, closer to a latch or a card placed on a table than to a chime.

Why recommended: it keeps transients short and clear, which suits a tactics game where the player reads hit, miss, **Killed**, and rejected actions on the board. It also leaves headroom for telegraphs and outcomes.

### Option B: Brighter, more melodic feedback

- Impacts stay physical, but UI, **Reward**, **Victory**, and confirm sounds use brighter, more musical tones.
- Music is more present in **Town** and on **Adventure** screens.

Trade-off: outcomes feel more rewarding, but musical UI tones sit closer to music and can blur with stingers. If chosen, UI tones must stay short and below SFX in the mix.

## Channels and mix hierarchy

The approved service has master volume and four channels: Music, Ambience, SFX, and UI. The hierarchy below ranks cues inside those channels. It does not add channels.

| Rank | Cues | Channel | Why |
| --- | --- | --- | --- |
| 1 | Enemy telegraph, **Killed**, **Defeat**, **Victory** | SFX | Tells the player about danger or the outcome |
| 2 | Hit, heavy hit, miss, rejected action | SFX | Result of an action the player needs to read now |
| 3 | Turn change, combat start, teleport arrival, **Consumable** use, floating healing and **Mana** numbers | SFX | Supports pacing and **Resource** changes |
| 4 | Footsteps | SFX | Repeated, follows the walk |
| 5 | Select, confirm, cancel/close, **Item** take/move, door confirm, **Recruit** confirm, **Embark** confirm | UI | Input feedback |
| 6 | Music | Music | Mood |
| 7 | Ambience | Ambience | Place |

Mix rules, proposed:

- A higher-ranked cue is never masked by a lower-ranked one. When they overlap, the lower-ranked cue yields by level or by voice limit, not the other way round.
- Proposed relative levels at default volume, measured against the SFX channel: UI about 3 dB below SFX, Music about 6 dB below SFX, Ambience about 10 dB below SFX. These are starting points for tuning.
- Proposed ducking: when a rank 1 cue plays, Music and Ambience dip briefly, about 4 dB, and recover. Ducking is a proposal. If the minimal service has no ducking, the level offsets above carry the hierarchy alone. Whether ducking is in scope is an Engineering question for Producer.
- Each channel has its own volume, and master scales all four, as approved.

## Timing rules

[ADR 0012](../adr/0012-combat-encounter-stays-busy-until-presentation-settles.md) keeps the **Combat Encounter** busy after a move or **Ability** until the view finishes the walk or resolve. Confirm, End Turn, and a second action are rejected while busy. When presentation settles, the **Encounter** continues the **Turn**.

Audio follows the same settle point:

1. **Action sounds start with their presentation.** A hit sound starts with the hit punch, a **Killed** sound with the shrink of the **Killed** **Character**, footsteps with each **Cell** step, and teleport arrival with the arrival motion. TAC-74 shows that resolve can currently unbusy before hit punch and the shrink of a **Killed** **Character** finish, so action sounds key off the motion, not off the busy flag, until TAC-74 lands.
2. **Turn, outcome, and Reward cues wait for settle.** Turn change, **Victory**, **Defeat**, and **Reward** cues play only after presentation settles, so they never announce a result while the hit punch or the shrink of a **Killed** **Character** is still playing.
3. **Input feedback plays at once.** Select, confirm, cancel/close, and rejected action sounds play when the input happens. A rejected action while busy is itself feedback, so its sound does not wait for settle.
4. **Floating numbers do not hold settle.** TAC-78 says floating numbers do not keep the **Encounter** busy after resolve settles. Healing and **Mana** number sounds start when the number appears and do not delay settle.
5. **Pause freezes Combat sound with **Combat**.** TAC-75 and TAC-82 require Pause to freeze the walk and **Turn** pacing, and TAC-77 says Pause still freezes Combat motion. Proposed: Combat SFX pause and resume with **Combat**. Whether Music and Ambience keep playing during Pause is open.
6. **Teardown stops Combat sound.** TAC-77 stops walk, punch, shrink, and floating numbers when the **Encounter** tears down. Proposed: Combat SFX stop on teardown, and no queued turn or outcome cue plays on torn-down views.
7. **Outcome screens own their beat.** After **Victory** or **Defeat**, **Combat** presentation leaves the screen before **Reward** or **Summary**. The **Victory** or **Defeat** cue plays once, after settle and as that screen takes over, and Combat loops stop before it.

## Overlap and voice limits

Proposed limits, for tuning once playback exists:

| Group | Limit | When over the limit |
| --- | --- | --- |
| Rank 1 cues (telegraph, **Killed**, **Victory**, **Defeat**) | 2 voices | Keep the newest. Never drop a telegraph for a lower rank |
| Hit, heavy hit, miss | 4 voices | Drop the oldest lower-ranked voice. An area **Ability** that hits several **Characters** plays at most 2 hit sounds, staggered slightly |
| **Killed** on the same action as a hit | Plays with the hit | The **Killed** sound replaces the hit sound on that **Character**, so one **Character** does not stack both |
| Footsteps | 1 voice per walking **Character** | Skip a step rather than overlap |
| Rejected action | 1 voice | A repeated reject restarts the sound instead of stacking |
| UI | 2 voices | Drop the oldest |
| Music | 1 bed, plus 1 stinger | A new bed crossfades. Stingers do not stack |
| Ambience | 1 bed | A new bed crossfades |

The same clip does not retrigger within about 50 ms. Variations avoid the same clip twice in a row.

## File formats and import settings

Proposed. Unity re-encodes imported audio for the build target, and lossless sources such as WAV give the best result when Unity re-encodes ([Unity: Audio file compression](https://docs.unity3d.com/6000.0/Documentation/Manual/AudioFiles-compression.html)).

- **Source file:** WAV, 48 kHz, 24-bit, for every clip. Keep the source outside the Unity project or beside the imported clip only if Engineering asks for it.
- **Delivery file in Unity:** WAV. Do not commit MP3 sources, because lossy sources lose more quality when Unity re-encodes them.

| Channel | Load Type | Compression | Other |
| --- | --- | --- | --- |
| Music | Streaming | Vorbis, quality tuned per clip | Load In Background on |
| Ambience | Streaming for long beds. Compressed In Memory for short beds | Vorbis | Load In Background on |
| SFX, short (under about 2 s) | Decompress On Load | PCM, or ADPCM if memory matters | Preload Audio Data on |
| SFX, long (over about 2 s) | Compressed In Memory | Vorbis | Preload Audio Data on |
| UI | Decompress On Load | PCM | Preload Audio Data on |

Unity notes that Decompress On Load suits smaller sounds and costs memory on large files, and that Streaming suits continuous audio with minimal memory ([Unity: Audio Clip Import Settings](https://docs.unity3d.com/6000.0/Documentation/Manual/class-AudioClip.html)). Positional 3D audio is not proposed. Cues play as 2D unless a later decision asks for placement on the **Grid**.

## Naming convention

Proposed. Code files stay PascalCase per [Project Structure & Naming](../rules/project-structure-and-naming.md). Audio clips use lowercase snake case so channel and context sort together.

```text
<channel>_<context>_<cue>_<variation>.wav
```

| Part | Values |
| --- | --- |
| channel | `mus`, `amb`, `sfx`, `ui` |
| context | `combat`, `town`, `adventure`, `campsite`, `doors`, `reward`, `prepare`, `party`, `stash` |
| cue | short glossary term where one exists, for example `hit`, `killed`, `victory`, `reward`, `embark` |
| variation | two digits, `01`, `02` |

Examples: `sfx_combat_hit_01.wav`, `sfx_combat_killed_01.wav`, `ui_stash_take_01.wav`, `mus_town_loop_01.wav`, `amb_campsite_loop_01.wav`.

Folder proposal, pending Engineering: clips live under `Assets/Runtime/Content/Audio/`, grouped by context, because authored assets belong in `Runtime/Content`. The audio service code belongs in `Runtime/Infrastructure/Audio/`, which the naming rules already show as an example.

## Loudness targets

Proposed, pending Travis approval. Measure integrated loudness in LUFS and true peak in dBTP.

| Channel | Target | Notes |
| --- | --- | --- |
| SFX, rank 1 and 2 | -16 LUFS short-term per clip | Loudest gameplay cues |
| SFX, rank 3 and 4 | -19 LUFS short-term per clip | Footsteps at the lower end |
| UI | -20 LUFS short-term per clip | Below SFX |
| Music | -23 LUFS integrated | Per bed |
| Ambience | -28 LUFS integrated | Per bed |
| Master output | -1 dBTP ceiling | No clipping when rank 1 cues overlap |

Short one-shots are measured as short-term loudness, because integrated loudness is unreliable on clips under a few seconds. Normalize source files to these targets before import, and leave Unity volume at 1 so the mix is tuned in the service.

## Git LFS

The repo already stores audio with Git LFS. `.gitattributes` marks `*.wav`, `*.ogg`, `*.mp3`, `*.aif`, and `*.aiff` as LFS, and the [README](../../README.md) says images, audio, models, and other binary assets are stored with Git LFS. Every audio file committed must go through LFS. License logs and cue sheets are Markdown and stay in normal Git.

## Source and license recording

No third-party, generated, or purchased clip enters the project without a license log row. A clip with no recorded source and license is not used.

Record one row per file, or one row per pack when every file in the pack shares one source and license and the row lists the files.

| File | Cue id | Source name | Source URL | Author | License | License URL | Attribution required | Downloaded or created | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| TBD | TBD | TBD | TBD | TBD | TBD | TBD | TBD | TBD | No clips sourced yet |

Rules:

- Keep the license text or a copy of the license page with the log when the license is not a standard Creative Commons deed.
- For generated clips, record the tool, the tool's license or terms, and the date.
- For commissioned clips, record the written agreement and who owns the result.
- Any purchase needs Producer and Travis approval before it happens.
- Proposed log location: `Docs/audio/audio-license-log.md`, beside these documents.

## Open decisions

| # | Decision | Recommendation | Owner |
| --- | --- | --- | --- |
| D1 | Tonal direction, Option A or B | Option A | Travis |
| D2 | Loudness targets and peak ceiling | As proposed above | Travis |
| D3 | Naming convention and audio folder | As proposed above | Travis, with Engineering on folder |
| D4 | Ducking rank 1 cues over Music and Ambience | Include if the minimal service can do it cheaply | Producer, with Engineering |
| D5 | Music and Ambience during Pause | Keep playing, lowered | Travis |
| D6 | Placeholder sourcing route | See [Audio Sourcing Options](audio-sourcing-options.md) | Travis |
