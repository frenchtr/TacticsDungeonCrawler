# Audio Cue Sheet

**Status:** Draft. Cue list, priorities, and variations are proposals, pending Travis approval.
**Companions:** [Audio Direction](audio-direction.md), [Audio Sourcing Options](audio-sourcing-options.md).
**Sources:** [GLOSSARY.md](../../GLOSSARY.md), [ADR 0012](../adr/0012-combat-encounter-stays-busy-until-presentation-settles.md), the design docs, and Jira TAC tickets named in the ticket column.

One row per cue. No clips are sourced yet, so every source and license is TBD. A clip is added only with a license log row, per [Audio Direction](audio-direction.md#source-and-license-recording).

## How to read this sheet

- **Cue id** follows the proposed naming convention, without the variation number.
- **Channel** is one of the four approved channels: Music, Ambience, SFX, UI.
- **Timing rule** uses the ADR 0012 settle point:
  - **With presentation:** starts with the motion or screen change it describes.
  - **After settle:** waits until the **Combat Encounter** finishes the walk or resolve and presentation settles.
  - **On input:** plays when the player acts, including a rejected action while busy.
  - **On screen enter / exit:** follows the screen, outside **Combat** settle.
- **Priority** uses the mix ranks in [Audio Direction](audio-direction.md#channels-and-mix-hierarchy): 1 highest, 7 lowest.
- **Variations** is the proposed number of clips, played without immediate repeats.
- Ticket links name the TAC ticket whose moment the cue supports. Audio goes in separate linked tickets and is not added to those tickets.

## Combat

| Cue id | Channel | Trigger (game moment) | Linked TAC ticket | Conveys | Timing rule | Priority | Variations | Loop or one-shot | Source/license |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `sfx_combat_start` | SFX | A **Combat Encounter** starts and the **Party** is in contact | TAC-82 | The **Combat Encounter** has begun | With presentation, when **Turns** start | 3 | 1 | One-shot | TBD |
| `sfx_combat_turn_party` | SFX | A **Party** **Character**'s **Turn** begins, after the previous walk or resolve settles | TAC-80 | The player can act | After settle | 3 | 1 | One-shot | TBD |
| `sfx_combat_turn_enemy` | SFX | An enemy **Turn** begins, after the previous walk or resolve settles | TAC-80 | An enemy is acting | After settle | 3 | 1 | One-shot | TBD |
| `sfx_combat_telegraph` | SFX | An enemy telegraph shows, with the red telegraph **Cells** on the **Grid** | TAC-82 | Danger on the marked **Cells** before it lands | With presentation, when the telegraph **Cells** appear | 1 | 1 | One-shot | TBD |
| `sfx_combat_select` | UI | The selected **Character** ring scales on selection or acting state change | TAC-81 | This **Character** is selected or acting | On input, or with presentation for acting state | 5 | 1 | One-shot | TBD |
| `ui_combat_confirm` | UI | The player confirms a legal move or **Ability** | TAC-83 | The action was accepted | On input | 5 | 1 | One-shot | TBD |
| `sfx_combat_rejected` | SFX | A **Combat** action is rejected, including Confirm, End Turn, or a second action while busy. The Flash shows and the invalid **Cell** or **Action Slot** is marked | TAC-93, TAC-74, TAC-94 | That action did not happen | On input, never waits for settle | 2 | 1 | One-shot | TBD |
| `sfx_combat_footstep` | SFX | A **Character** walks one **Cell** on its path | TAC-75 | Movement, one step per **Cell** | With presentation, on each **Cell** step | 4 | 3 | One-shot per step | TBD |
| `sfx_combat_teleport_arrive` | SFX | A teleport **Ability**, such as Blink, arrives on the destination **Cell** | TAC-79 | The **Character** moved to that **Cell** | With presentation, on arrival, before resolve settles | 3 | 1 | One-shot | TBD |
| `sfx_combat_hit` | SFX | A hit **Character** punches | TAC-99, TAC-76 | The attack hit | With presentation, at the start of the punch | 2 | 3 | One-shot | TBD |
| `sfx_combat_hit_heavy` | SFX | A heavy hit lands, with the short camera shake | TAC-81 | A stronger hit | With presentation, at the start of the punch and shake | 2 | 2 | One-shot | TBD |
| `sfx_combat_miss` | SFX | A miss shows on the board next to the target **Character** | TAC-99, TAC-76 | The attack missed | With presentation, when the miss shows | 2 | 2 | One-shot | TBD |
| `sfx_combat_killed` | SFX | A **Killed** **Character** shrinks, then leaves the **Grid** | TAC-99, TAC-76 | That **Character** is **Killed** | With presentation, at the start of the shrink. Replaces the hit sound on that **Character** | 1 | 2 | One-shot | TBD |
| `sfx_combat_health_potion` | SFX | A **Health Potion** is used from a **Character**'s **Combat** **Action Bar** | TAC-94 | A **Health** **Consumable** was used | With presentation, when the use resolves | 3 | 1 | One-shot | TBD |
| `sfx_combat_mana_potion` | SFX | A **Mana Potion** is used from a **Character**'s **Combat** **Action Bar** | TAC-94 | A **Mana** **Consumable** was used | With presentation, when the use resolves | 3 | 1 | One-shot | TBD |
| `sfx_combat_heal_number` | SFX | A healing floating number appears on a **Character** | TAC-78 | **Health** was restored | With presentation, when the number appears. Does not hold settle | 3 | 1 | One-shot | TBD |
| `sfx_combat_mana_number` | SFX | A **Mana** floating number appears on a **Character**, for **Mana** spend, **Turn** restore, or **Consumable** restore | TAC-78 | **Mana** changed | With presentation, when the number appears. Does not hold settle | 3 | 2 (spend, restore) | One-shot | TBD |
| `sfx_combat_victory` | SFX | A **Combat Encounter** ends in **Victory** | TAC-84 | The **Skirmish** is won | After settle, as **Combat** presentation leaves and **Reward** takes the screen | 1 | 1 | One-shot | TBD |
| `sfx_combat_defeat` | SFX | The **Adventure** ends in **Defeat** | TAC-95 | The **Adventure** is lost | After settle, as **Combat** presentation leaves and the **Defeat** **Summary** takes the screen | 1 | 1 | One-shot | TBD |
| `sfx_combat_pause` | UI | The player pauses or resumes **Combat** | TAC-77 | **Combat** is paused or running | On input. Combat SFX pause and resume with **Combat** | 5 | 2 (pause, resume) | One-shot | TBD |
| `sfx_combat_teardown` | SFX | The **Combat Encounter** tears down | TAC-77 | Nothing new. Stops Combat sound | With teardown. Stops Combat SFX and drops queued after-settle cues | n/a | 0 | Stop, no clip | n/a |

## Reward, doors, and Adventure screens

| Cue id | Channel | Trigger (game moment) | Linked TAC ticket | Conveys | Timing rule | Priority | Variations | Loop or one-shot | Source/license |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `sfx_reward_show` | SFX | **Reward** owns the screen after **Victory** | TAC-84 | The **Party** gained a **Reward** | After settle, after the **Victory** cue | 1 | 1 | One-shot | TBD |
| `ui_adventure_close` | UI | Close on **Party**, outfit **Party**, or **Prepare** returns to the beat that opened it | TAC-83, TAC-84, TAC-86 | The overlay closed and the player is back | On input | 5 | 1 | One-shot | TBD |
| `ui_adventure_continue` | UI | Continue advances the **Adventure**, such as **Campsite** Continue drawing the next doors | TAC-86 | The **Adventure** moves on | On input | 5 | 1 | One-shot | TBD |
| `ui_doors_confirm` | UI | The player chooses one of the two doors, which discards the other | TAC-96 | The door is chosen. There is no second confirmation step | On input | 5 | 1 | One-shot | TBD |

## Town and Prepare

| Cue id | Channel | Trigger (game moment) | Linked TAC ticket | Conveys | Timing rule | Priority | Variations | Loop or one-shot | Source/license |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `ui_stash_take` | UI | Left-click on a **Stash** **Item** takes it into the **Inventory** on **Prepare** | TAC-89 | The **Item** moved into the **Inventory** | On input, only when the take succeeds | 5 | 2 | One-shot | TBD |
| `ui_item_move` | UI | A drag moves an **Item** between **Containers**, such as **Stash** to **Inventory** | TAC-89 | The **Item** moved | On input, only when the drop succeeds. A rejected drop uses the rejected sound | 5 | 2 | One-shot | TBD |
| `ui_town_recruit_confirm` | UI | The player adds an offered **Character** to the **Party** at **Recruit** | TAC-88 | A **Character** joined the **Party** | On input, only when **Recruit** succeeds | 5 | 1 | One-shot | TBD |
| `ui_prepare_embark_confirm` | UI | The player chooses **Embark** on **Prepare** | TAC-98 | The **Adventure** begins | On input, only when **Embark** is allowed | 5 | 1 | One-shot | TBD |
| `ui_common_cancel` | UI | The player cancels targeting or closes a menu without acting | TAC-83 | Nothing was spent or changed | On input | 5 | 1 | One-shot | TBD |

## Music and ambience

| Cue id | Channel | Trigger (game moment) | Linked TAC ticket | Conveys | Timing rule | Priority | Variations | Loop or one-shot | Source/license |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `mus_town_loop` | Music | **Town** is shown, including return after an **Adventure** | TAC-88 | Safety and return | On screen enter. Crossfades from the previous bed | 6 | 1 | Loop | TBD |
| `amb_town_loop` | Ambience | **Town** is shown | TAC-88 | The place of **Town** | On screen enter | 7 | 1 | Loop | TBD |
| `mus_adventure_loop` | Music | An **Adventure** screen outside **Combat**: **Outset**, doors, **Reward** | TAC-96 | Travel between **Stops** | On screen enter. Proposed to continue under **Reward** after the **Victory** cue | 6 | 1 | Loop | TBD |
| `amb_adventure_doors` | Ambience | The door pair is shown at the **Outset** or after a resolved **Stop** | TAC-96 | A choice of **Stop** | On screen enter | 7 | 1 | Loop | TBD |
| `mus_combat_loop` | Music | A **Combat Encounter** is running | TAC-82 | Tension of **Combat** | With presentation, when the **Combat Encounter** starts. Stops on teardown | 6 | 1 | Loop | TBD |
| `amb_combat_loop` | Ambience | A **Combat Encounter** is running | TAC-82 | The arena | With presentation, when the **Combat Encounter** starts. Stops on teardown | 7 | 1 | Loop | TBD |
| `amb_combat_stone_ford` | Ambience | The Stone Ford **Skirmish** is running | TAC-97 | Stone Ford as its own arena | With presentation, when the **Combat Encounter** starts. Stops on teardown | 7 | 1 | Loop | TBD |
| `mus_combat_stone_ford` | Music | The Stone Ford **Skirmish** is running | TAC-97 | Stone Ford as its own **Combat Encounter** | With presentation, when the **Combat Encounter** starts. Stops on teardown | 6 | 1 | Loop | TBD |
| `mus_campsite_loop` | Music | The **Campsite** is shown | TAC-86 | Rest and recovery | On screen enter | 6 | 1 | Loop | TBD |
| `amb_campsite_loop` | Ambience | The **Campsite** is shown | TAC-86 | The **Campsite** | On screen enter | 7 | 1 | Loop | TBD |

## Notes and open questions

- **Heavy hit:** TAC-81 gives a heavy hit a short camera shake, but no rule says which hits count as heavy. Open for Design.
- **Telegraph:** telegraphed **Abilities** exist in code, and telegraph **Cells** draw in red on the **Grid**. All 40 authored **Ability** assets currently have telegraphing off, so the telegraph cue may have no trigger in the current build. Confirm with Engineering before sourcing it.
- **Stone Ford:** whether Stone Ford gets its own music and ambience, or shares the **Combat** beds, is open. Ridge Watch and Caster Hollow are the other two authored **Skirmishes** and are not given separate beds here.
- **Rejected Item drops:** a rejected drop outside **Combat** is proposed to reuse `sfx_combat_rejected` on the SFX channel, so rejection sounds the same everywhere. Open.
- **Damage numbers:** TAC-78 also shows damage floating numbers. No separate damage number cue is proposed, because the hit sound already marks the hit. Open if Design wants one.
- **Title and Summary music:** not requested in this sheet. Open.

## Open decisions

| # | Decision | Recommendation | Owner |
| --- | --- | --- | --- |
| C1 | What counts as a heavy hit | Design defines it before the heavy hit clip is sourced | Design, via Producer |
| C2 | Separate Stone Ford music and ambience | Share **Combat** beds for the first pass | Travis |
| C3 | One rejection sound across **Combat** and setup screens | Yes | Travis |
| C4 | Music under **Reward** | Continue the **Adventure** bed | Travis |
