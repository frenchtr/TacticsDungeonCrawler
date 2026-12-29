# Placeholder audio mapping

First placeholder pass for tonal direction A: grounded fantasy, dry and close. Paths are relative to `Assets/Runtime/Content/Audio/`. All audio is 48 kHz, 24-bit PCM WAV, including music and ambience, as specified in the audio direction document.

Counts: 49 imported WAV files. `sfx_combat_teardown` has no clip. `sfx_combat_miss` clips are imported unwired; the cue stays intentionally silent until TAC-154. Stone Ford music and ambience are excluded. `ui_combat_confirm_02` is included for TAC-165. `ui_combat_select` and `ui_combat_pause` use D3 UI names.

Tickets: the first ticket in each link is the separate audio ticket; the feature ticket follows in parentheses.

| Cue id | File(s) | Channel | Trigger | Linked TAC ticket | Status |
| --- | --- | --- | --- | --- | --- |
| `sfx_combat_start` | `Combat/sfx_combat_start_01.wav` | SFX | A Combat Encounter starts and the Party is in contact. Timing: With presentation, when Turns start. | TAC-122 (TAC-82) | sourced |
| `sfx_combat_turn_party` | `Combat/sfx_combat_turn_party_01.wav` | SFX | A Party Character's Turn begins, after the previous walk or resolve settles. Timing: After settle. | TAC-121 (TAC-80) | sourced |
| `sfx_combat_turn_enemy` | `Combat/sfx_combat_turn_enemy_01.wav` | SFX | An enemy Turn begins, after the previous walk or resolve settles. Timing: After settle. | TAC-121 (TAC-80) | sourced |
| `sfx_combat_telegraph` | `Combat/sfx_combat_telegraph_01.wav` | SFX | An enemy telegraph shows, with the red telegraph Cells on the Grid; unwired: no Ability telegraphs yet. Timing: With presentation, when the telegraph Cells appear. | TAC-122 (TAC-82) | sourced. Note: Placeholder; unwired: no Ability telegraphs yet. All 40 current Abilities have telegraphing off. |
| `ui_combat_select` | `Combat/ui_combat_select_01.wav` | UI | The selected Character ring scales on selection or acting state change. Timing: On input, or with presentation for acting state. | TAC-126 (TAC-81) | sourced. Note: D3 name `ui_combat_select_01.wav` on the UI channel. |
| `ui_combat_confirm` | `Combat/ui_combat_confirm_01.wav` (primary, assigned)<br>`Combat/ui_combat_confirm_02.wav` (alternate, imported unassigned) | UI | Accepted Confirm only: the player confirms a legal move or Ability, and the game accepts it. Excludes hover, selection, rejected input, cancel or close, and actions with their own UI cues (doors, Recruit, Embark, Continue, Items, Consumables). Timing: On input, immediately when accepted; never for rejected input, including while busy. | TAC-165 | sourced. Note: Short, dry, light wooden tap, 60–150 ms; UI target -20 LUFS maximum momentary; 1 Confirm voice within the 2-voice UI limit; duplicate requests for the same action are merged, and a separate accepted Confirm restarts the voice. Base volume 1, one variation, no pitch variation. Pause and teardown follow TAC-112 UI rules. See Confirm cue definition (TAC-165) in the audio cue sheet. |
| `sfx_combat_rejected` | `Combat/sfx_combat_rejected_01.wav` | SFX | A Combat action is rejected, including Confirm, End Turn, or a second action while busy. The Flash shows and the invalid Cell or Action Slot is marked. Timing: On input, never waits for settle. | TAC-116 (TAC-93), TAC-114 (TAC-74), TAC-123 (TAC-94) | sourced. Note: Double low wooden knock. Proposed reuse for rejected Item drops is still open. |
| `sfx_combat_footstep` | `Combat/sfx_combat_footstep_01.wav`<br>`Combat/sfx_combat_footstep_02.wav`<br>`Combat/sfx_combat_footstep_03.wav` | SFX | A Character walks one Cell on its path. Timing: With presentation, on each Cell step. | TAC-127 (TAC-75) | sourced |
| `sfx_combat_teleport_arrive` | `Combat/sfx_combat_teleport_arrive_01.wav` | SFX | A teleport Ability, such as Blink, arrives on the destination Cell. Timing: With presentation, on arrival, before resolve settles. | TAC-128 (TAC-79) | sourced |
| `sfx_combat_hit` | `Combat/sfx_combat_hit_01.wav`<br>`Combat/sfx_combat_hit_02.wav`<br>`Combat/sfx_combat_hit_03.wav` | SFX | A hit Character punches. Timing: With presentation, at the start of the punch. | TAC-113 (TAC-99), TAC-115 (TAC-76) | sourced |
| `sfx_combat_hit_heavy` | `Combat/sfx_combat_hit_heavy_01.wav`<br>`Combat/sfx_combat_hit_heavy_02.wav` | SFX | A single landed hit that removes ≥25% of max Health (tunable threshold, per TAC-81). Timing: With presentation, at the start of the punch and shake. | TAC-126 (TAC-81) | sourced. Note: Actual Health removed counts; Condition ticks do not. Below the threshold, use the normal hit sound (TAC-160). Killed still replaces the hit sound on that Character. |
| `sfx_combat_miss` | imported, unwired: `Combat/sfx_combat_miss_01.wav`<br>`Combat/sfx_combat_miss_02.wav` | SFX | A miss shows on the board next to the target Character. Timing: With presentation, when the miss shows. | TAC-113 (TAC-99), TAC-115 (TAC-76) | sourced. Note: Re-rendered at -6 dB, baked in. Cue stays silent and unwired until TAC-154. |
| `sfx_combat_killed` | `Combat/sfx_combat_killed_01.wav`<br>`Combat/sfx_combat_killed_02.wav` | SFX | A Killed Character shrinks, then leaves the Grid. Timing: With presentation, at the start of the shrink. Replaces the hit sound on that Character. | TAC-113 (TAC-99), TAC-115 (TAC-76) | sourced |
| `sfx_combat_health_potion` | `Combat/sfx_combat_health_potion_01.wav` | SFX | A Health Potion is used from a Character's Combat Action Bar. Timing: With presentation, when the use resolves. | TAC-123 (TAC-94) | sourced |
| `sfx_combat_mana_potion` | `Combat/sfx_combat_mana_potion_01.wav` | SFX | A Mana Potion is used from a Character's Combat Action Bar. Timing: With presentation, when the use resolves. | TAC-123 (TAC-94) | sourced |
| `sfx_combat_heal_number` | `Combat/sfx_combat_heal_number_01.wav` | SFX | A healing floating number appears on a Character. Timing: With presentation, when the number appears. Does not hold settle. | TAC-131 (TAC-78) | sourced |
| `sfx_combat_mana_number` | `Combat/sfx_combat_mana_number_01.wav` (assigned, spend)<br>`Combat/sfx_combat_mana_number_02.wav` (imported unassigned, restore) | SFX | A Mana floating number appears on a Character, for Mana spend, Turn restore, or Consumable restore. Timing: With presentation, when the number appears. Does not hold settle. | TAC-131 (TAC-78) | sourced. Note: 01 = spend (lower); 02 = restore (higher). No runtime caller plays this cue yet. Only the spend clip is assigned so a later restore path cannot random-pick the wrong meaning. |
| `sfx_combat_victory` | `Combat/sfx_combat_victory_01.wav` | SFX | A Combat Encounter ends in Victory. Timing: After settle, as Combat presentation leaves and Reward takes the screen. | TAC-117 (TAC-84) | sourced. Note: Stinger on the SFX channel, per the cue sheet. |
| `sfx_combat_defeat` | `Combat/sfx_combat_defeat_01.wav` | SFX | The Adventure ends in Defeat. Timing: After settle, as Combat presentation leaves and the Defeat Summary takes the screen. | TAC-118 (TAC-95) | sourced. Note: Stinger on the SFX channel, per the cue sheet. |
| `ui_combat_pause` | `Combat/ui_combat_pause_01.wav` (assigned, pause)<br>`Combat/ui_combat_pause_02.wav` (imported unassigned, reserved for a future resume cue) | UI | The player pauses or resumes Combat. Timing: On input. Combat SFX pause and resume with Combat. | TAC-120 (TAC-77) | sourced. Note: 01 = pause; 02 = resume. `CombatFight` plays `ui_combat_pause` on both Pause and Resume today, so only the pause clip is assigned. |
| `sfx_combat_teardown` | — | SFX | The Combat Encounter tears down. Timing: With teardown. Stops Combat SFX and drops queued after-settle cues. | TAC-120 (TAC-77) | unsourced — no clip required; this cue only stops Combat sound and drops queued cues |
| `sfx_reward_show` | `Reward/sfx_reward_show_01.wav` | SFX | Reward owns the screen after Victory. Timing: After settle, after the Victory cue. | TAC-117 (TAC-84) | sourced |
| `ui_adventure_close` | `Adventure/ui_adventure_close_01.wav` | UI | Close on Party, outfit Party, or Prepare returns to the beat that opened it. Timing: On input. | TAC-132 (TAC-83), TAC-117 (TAC-84), TAC-125 (TAC-86) | sourced |
| `ui_adventure_continue` | `Adventure/ui_adventure_continue_01.wav` | UI | Continue advances the Adventure, such as Campsite Continue drawing the next doors. Timing: On input. | TAC-125 (TAC-86) | sourced |
| `ui_doors_confirm` | `Doors/ui_doors_confirm_01.wav` | UI | The player chooses one of the two doors, which discards the other. Timing: On input. | TAC-119 (TAC-96) | sourced |
| `ui_stash_take` | `Stash/ui_stash_take_01.wav`<br>`Stash/ui_stash_take_02.wav` | UI | Left-click on a Stash Item takes it into the Inventory on Prepare. Timing: On input, only when the take succeeds. | TAC-130 (TAC-89) | sourced |
| `ui_item_move` | `Items/ui_item_move_01.wav`<br>`Items/ui_item_move_02.wav` | UI | A drag moves an Item between Containers, such as Stash to Inventory. Timing: On input, only when the drop succeeds. A rejected drop uses the rejected sound. | TAC-130 (TAC-89) | sourced |
| `ui_town_recruit_confirm` | `Town/ui_town_recruit_confirm_01.wav` | UI | The player adds an offered Character to the Party at Recruit. Timing: On input, only when Recruit succeeds. | TAC-124 (TAC-88) | sourced |
| `ui_prepare_embark_confirm` | `Prepare/ui_prepare_embark_confirm_01.wav` | UI | The player chooses Embark on Prepare. Timing: On input, only when Embark is allowed. | TAC-129 (TAC-98) | sourced |
| `ui_common_cancel` | `Common/ui_common_cancel_01.wav` | UI | The player cancels targeting or closes a menu without acting. Timing: On input. | TAC-132 (TAC-83) | sourced |
| `mus_town_loop` | `Town/mus_town_loop_01.wav` | Music | Town is shown, including return after an Adventure. Timing: On screen enter. Crossfades from the previous bed. Loop. | TAC-124 (TAC-88) | sourced |
| `amb_town_loop` | `Town/amb_town_loop_01.wav` | Ambience | Town is shown. Timing: On screen enter. Loop. | TAC-124 (TAC-88) | sourced |
| `mus_adventure_loop` | `Adventure/mus_adventure_loop_01.wav` | Music | An Adventure screen outside Combat: Outset, doors, Reward. Timing: On screen enter. Proposed to continue under Reward after the Victory cue. Loop. | TAC-119 (TAC-96) | sourced |
| `amb_adventure_doors` | `Adventure/amb_adventure_doors_01.wav` | Ambience | The door pair is shown at the Outset or after a resolved Stop. Timing: On screen enter. Loop. | TAC-119 (TAC-96) | sourced |
| `mus_combat_loop` | `Combat/mus_combat_loop_01.wav` | Music | A Combat Encounter is running. Timing: With presentation, when the Combat Encounter starts. Stops on teardown. Loop. | TAC-122 (TAC-82) | sourced |
| `amb_combat_loop` | `Combat/amb_combat_loop_01.wav` | Ambience | A Combat Encounter is running. Timing: With presentation, when the Combat Encounter starts. Stops on teardown. Loop. | TAC-122 (TAC-82) | sourced |
| `mus_campsite_loop` | `Campsite/mus_campsite_loop_01.wav` | Music | The Campsite is shown. Timing: On screen enter. Loop. | TAC-125 (TAC-86) | sourced |
| `amb_campsite_loop` | `Campsite/amb_campsite_loop_01.wav` | Ambience | The Campsite is shown. Timing: On screen enter. Loop. | TAC-125 (TAC-86) | sourced |

## Timing (ADR 0012)

- Action sounds start with their presentation: hit with the hit punch, Killed with the shrink (replacing the hit on that Character), footsteps with each Cell step, and teleport with arrival. Until TAC-74 lands, key these to the motion, not the busy flag.
- Turn change, Victory, Defeat, and Reward play only after presentation settles. Victory or Defeat plays once as the next screen takes over; stop Combat loops first. Reward follows Victory.
- Input feedback, including rejected actions while busy, plays immediately.
- Healing and Mana number sounds start when the numbers appear and do not hold settle.
- Pause should pause and resume Combat SFX. Teardown stops Combat SFX and drops queued turn and outcome cues.

## Loudness

Music and Ambience use integrated loudness. SFX and UI use maximum momentary loudness (400 ms window, with trailing silence for measurement) as a practical measure for short clips. A literal 3-second short-term window reads much lower for very short effects; those values are also listed. Some short, peaky clips remain below target to keep true peaks under -1 dBTP. Footsteps use -21 LUFS, slightly below the -19 LUFS rank 3–4 target, because the direction document asks for footsteps at the lower end.

| File | Duration | Channels | Target LUFS | Measured LUFS | Max 3 s short-term LUFS | True peak dBTP |
| --- | --- | --- | --- | --- | --- | --- |
| `Combat/sfx_combat_start_01.wav` | 0.57 s | stereo | -19 | -19.0 | -27.7 | -6.2 |
| `Combat/sfx_combat_turn_party_01.wav` | 0.56 s | stereo | -19 | -19.0 | -27.8 | -9.4 |
| `Combat/sfx_combat_turn_enemy_01.wav` | 0.53 s | stereo | -19 | -19.0 | -27.8 | -12.2 |
| `Combat/sfx_combat_telegraph_01.wav` | 0.78 s | stereo | -16 | -17.0 | -25.7 | -1.5 |
| `Combat/ui_combat_select_01.wav` | 0.12 s | stereo | -20 | -22.3 | -31.1 | -1.5 |
| `Combat/ui_combat_confirm_01.wav` | 0.12 s | stereo | -20 | -21.7 | -30.5 | -1.5 |
| `Combat/ui_combat_confirm_02.wav` | 0.12 s | stereo | -20 | -21.4 | -30.2 | -1.5 |
| `Combat/sfx_combat_rejected_01.wav` | 0.54 s | stereo | -16 | -17.2 | -25.9 | -1.5 |
| `Combat/sfx_combat_footstep_01.wav` | 0.23 s | stereo | -21 | -21.3 | -30.0 | -1.5 |
| `Combat/sfx_combat_footstep_02.wav` | 0.24 s | stereo | -21 | -21.0 | -29.8 | -3.3 |
| `Combat/sfx_combat_footstep_03.wav` | 0.23 s | stereo | -21 | -21.6 | -30.3 | -1.5 |
| `Combat/sfx_combat_teleport_arrive_01.wav` | 0.63 s | stereo | -19 | -19.0 | -27.6 | -10.8 |
| `Combat/sfx_combat_hit_01.wav` | 0.30 s | stereo | -16 | -16.4 | -25.1 | -1.5 |
| `Combat/sfx_combat_hit_02.wav` | 0.28 s | stereo | -16 | -16.3 | -25.1 | -1.5 |
| `Combat/sfx_combat_hit_03.wav` | 0.37 s | stereo | -16 | -16.3 | -25.0 | -1.5 |
| `Combat/sfx_combat_hit_heavy_01.wav` | 0.46 s | stereo | -16 | -16.0 | -24.8 | -1.7 |
| `Combat/sfx_combat_hit_heavy_02.wav` | 0.39 s | stereo | -16 | -16.0 | -24.8 | -1.9 |
| `Combat/sfx_combat_miss_01.wav` | re-rendered -6 dB | stereo | -16 | baked -6 dB | baked -6 dB | baked -6 dB |
| `Combat/sfx_combat_miss_02.wav` | re-rendered -6 dB | stereo | -16 | baked -6 dB | baked -6 dB | baked -6 dB |
| `Combat/sfx_combat_killed_01.wav` | 0.52 s | stereo | -16 | -16.0 | -24.8 | -1.5 |
| `Combat/sfx_combat_killed_02.wav` | 0.57 s | stereo | -16 | -16.5 | -25.2 | -1.5 |
| `Combat/sfx_combat_health_potion_01.wav` | 1.63 s | stereo | -19 | -20.4 | -26.5 | -1.5 |
| `Combat/sfx_combat_mana_potion_01.wav` | 0.68 s | stereo | -19 | -19.7 | -26.6 | -1.5 |
| `Combat/sfx_combat_heal_number_01.wav` | 0.65 s | stereo | -19 | -19.0 | -27.2 | -12.5 |
| `Combat/sfx_combat_mana_number_01.wav` | 0.67 s | stereo | -19 | -19.0 | -27.6 | -2.7 |
| `Combat/sfx_combat_mana_number_02.wav` | 0.49 s | stereo | -19 | -19.0 | -27.7 | -6.2 |
| `Combat/sfx_combat_victory_01.wav` | 0.95 s | stereo | -16 | -16.0 | -23.1 | -9.6 |
| `Combat/sfx_combat_defeat_01.wav` | 1.32 s | stereo | -16 | -16.0 | -21.7 | -10.4 |
| `Combat/ui_combat_pause_01.wav` | 0.23 s | stereo | -20 | -20.8 | -29.6 | -1.5 |
| `Combat/ui_combat_pause_02.wav` | 0.15 s | stereo | -20 | -23.4 | -32.1 | -1.5 |
| `Reward/sfx_reward_show_01.wav` | 0.87 s | stereo | -16 | -16.0 | -22.4 | -3.7 |
| `Adventure/ui_adventure_close_01.wav` | 0.35 s | stereo | -20 | -20.2 | -28.9 | -1.5 |
| `Adventure/ui_adventure_continue_01.wav` | 0.22 s | stereo | -20 | -23.9 | -32.6 | -1.5 |
| `Doors/ui_doors_confirm_01.wav` | 0.91 s | stereo | -20 | -20.0 | -28.6 | -5.7 |
| `Stash/ui_stash_take_01.wav` | 0.23 s | stereo | -20 | -22.7 | -31.5 | -1.5 |
| `Stash/ui_stash_take_02.wav` | 0.26 s | stereo | -20 | -20.5 | -29.3 | -1.5 |
| `Items/ui_item_move_01.wav` | 0.32 s | stereo | -20 | -20.0 | -28.7 | -1.9 |
| `Items/ui_item_move_02.wav` | 0.22 s | stereo | -20 | -20.0 | -28.8 | -2.7 |
| `Town/ui_town_recruit_confirm_01.wav` | 0.41 s | stereo | -20 | -22.7 | -31.4 | -1.5 |
| `Prepare/ui_prepare_embark_confirm_01.wav` | 0.71 s | stereo | -20 | -20.2 | -28.3 | -1.5 |
| `Common/ui_common_cancel_01.wav` | 0.46 s | stereo | -20 | -21.6 | -30.4 | -1.5 |
| `Town/mus_town_loop_01.wav` | 49.93 s | stereo | -23 | -23.0 | -21.1 | -8.2 |
| `Town/amb_town_loop_01.wav` | 28.60 s | stereo | -28 | -28.0 | -25.3 | -11.2 |
| `Adventure/mus_adventure_loop_01.wav` | 64.35 s | stereo | -23 | -23.0 | -21.8 | -11.2 |
| `Adventure/amb_adventure_doors_01.wav` | 94.31 s | stereo | -28 | -28.0 | -22.7 | -3.4 |
| `Combat/mus_combat_loop_01.wav` | 112.05 s | stereo | -23 | -23.0 | -21.1 | -10.7 |
| `Combat/amb_combat_loop_01.wav` | 59.98 s | mono | -28 | -28.0 | -26.2 | -11.0 |
| `Campsite/mus_campsite_loop_01.wav` | 148.75 s | stereo | -23 | -23.0 | -18.4 | -8.2 |
| `Campsite/amb_campsite_loop_01.wav` | 29.26 s | stereo | -28 | -28.0 | -27.1 | -2.3 |

## Open decisions and notes

- Heavy hit (C1): resolved by TAC-81. A heavy hit is a single landed hit that removes ≥25% of max Health (tunable threshold, per TAC-81). Two placeholder clips are included.
- Telegraph: unwired: no Ability telegraphs yet.
- Stone Ford (C2): `mus_combat_stone_ford_01.wav` and `amb_combat_stone_ford_01.wav` are excluded from this import.
- Rejection (C3): confirm whether rejected Item drops outside Combat reuse `sfx_combat_rejected`.
- Naming: TAC-112 cue ids are `ui_combat_select` and `ui_combat_pause`. Imported files use those D3 names. `ui_item_move` and `ui_common_cancel` keep their authored contexts.
- Mix: the direction document proposes both quieter per-channel source targets and additional channel offsets (UI -3 dB, Music -6 dB, Ambience -10 dB). Avoid applying the same reduction twice when tuning the audio service.
- Loudness, naming, and folder proposals were marked pending in the source documents; this pass follows those proposals.
- Clips were selected from source descriptions, filenames, and signal analysis. They have not been checked by listening or in Unity. A listening pass is recommended before integration.
- Some music and ambience originals were MP3 or Ogg Vorbis. Converting them to WAV does not restore quality lost in the original encoding.
- Import binary audio through Git LFS.

## Per-file source, author, and license

| Final path | Source path | Author | License |
| --- | --- | --- | --- |
| `Combat/sfx_combat_start_01.wav` | `sfx/sfx_combat_start_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_turn_party_01.wav` | `sfx/sfx_combat_turn_party_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_turn_enemy_01.wav` | `sfx/sfx_combat_turn_enemy_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_telegraph_01.wav` | `sfx/sfx_combat_telegraph_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/ui_combat_select_01.wav` | `ui/sfx_combat_select_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/ui_combat_confirm_01.wav` | `ui/ui_combat_confirm_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/ui_combat_confirm_02.wav` | `ui/ui_combat_confirm_02.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_rejected_01.wav` | `sfx/sfx_combat_rejected_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_footstep_01.wav` | `sfx/sfx_combat_footstep_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_footstep_02.wav` | `sfx/sfx_combat_footstep_02.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_footstep_03.wav` | `sfx/sfx_combat_footstep_03.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_teleport_arrive_01.wav` | `sfx/sfx_combat_teleport_arrive_01.wav` | artisticdude | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_hit_01.wav` | `sfx/sfx_combat_hit_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_hit_02.wav` | `sfx/sfx_combat_hit_02.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_hit_03.wav` | `sfx/sfx_combat_hit_03.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_hit_heavy_01.wav` | `sfx/sfx_combat_hit_heavy_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_hit_heavy_02.wav` | `sfx/sfx_combat_hit_heavy_02.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_miss_01.wav` | `sfx/sfx_combat_miss_01.wav` | artisticdude | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_miss_02.wav` | `sfx/sfx_combat_miss_02.wav` | artisticdude | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_killed_01.wav` | `sfx/sfx_combat_killed_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_killed_02.wav` | `sfx/sfx_combat_killed_02.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_health_potion_01.wav` | `sfx/sfx_combat_health_potion_01.wav` | Kenney, OwlishMedia | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_mana_potion_01.wav` | `sfx/sfx_combat_mana_potion_01.wav` | Kenney, OwlishMedia, rubberduck | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_heal_number_01.wav` | `sfx/sfx_combat_heal_number_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_mana_number_01.wav` | `sfx/sfx_combat_mana_number_01.wav` | rubberduck | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_mana_number_02.wav` | `sfx/sfx_combat_mana_number_02.wav` | rubberduck | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_victory_01.wav` | `sfx/sfx_combat_victory_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/sfx_combat_defeat_01.wav` | `sfx/sfx_combat_defeat_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/ui_combat_pause_01.wav` | `ui/sfx_combat_pause_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/ui_combat_pause_02.wav` | `ui/sfx_combat_pause_02.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Reward/sfx_reward_show_01.wav` | `sfx/sfx_reward_show_01.wav` | artisticdude | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Adventure/ui_adventure_close_01.wav` | `ui/ui_adventure_close_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Adventure/ui_adventure_continue_01.wav` | `ui/ui_adventure_continue_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Doors/ui_doors_confirm_01.wav` | `ui/ui_doors_confirm_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Stash/ui_stash_take_01.wav` | `ui/ui_stash_take_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Stash/ui_stash_take_02.wav` | `ui/ui_stash_take_02.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Items/ui_item_move_01.wav` | `ui/ui_item_move_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Items/ui_item_move_02.wav` | `ui/ui_item_move_02.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Town/ui_town_recruit_confirm_01.wav` | `ui/ui_town_recruit_confirm_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Prepare/ui_prepare_embark_confirm_01.wav` | `ui/ui_prepare_embark_confirm_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Common/ui_common_cancel_01.wav` | `ui/ui_common_cancel_01.wav` | Kenney | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Town/mus_town_loop_01.wav` | `music/mus_town_loop_01.wav` | RandomMind | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Town/amb_town_loop_01.wav` | `ambience/amb_town_loop_01.wav` | isaiah658 | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Adventure/mus_adventure_loop_01.wav` | `music/mus_adventure_loop_01.wav` | TAD | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Adventure/amb_adventure_doors_01.wav` | `ambience/amb_adventure_doors_01.wav` | JaggedStone | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/mus_combat_loop_01.wav` | `music/mus_combat_loop_01.wav` | Wolfgang_ | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Combat/amb_combat_loop_01.wav` | `ambience/amb_combat_loop_01.wav` | Luke.RUSTLTD | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Campsite/mus_campsite_loop_01.wav` | `music/mus_campsite_loop_01.wav` | Écrivain | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
| `Campsite/amb_campsite_loop_01.wav` | `ambience/amb_campsite_loop_01.wav` | PagDev | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (no attribution required) |
