# Combat feedback visuals

Status: approved for [TAC-93](https://frenchtr.atlassian.net/browse/TAC-93), [TAC-99](https://frenchtr.atlassian.net/browse/TAC-99), [TAC-78](https://frenchtr.atlassian.net/browse/TAC-78), [TAC-81](https://frenchtr.atlassian.net/browse/TAC-81), and [TAC-155](https://frenchtr.atlassian.net/browse/TAC-155). Based on `main` 744f327e. Approved with the design decisions recorded below. Timing and layout values not fixed by those decisions remain proposed defaults.

This spec is for the player in **Combat**: show what happened, why it happened, and what the player can do next, following [Experience and Craft](../../rules/experience-and-craft.md). Hidden outcomes, overlapping nameplates, and feedback that holds the next **Turn** would make this change feel broken. Use the smallest set of marks that makes each result readable. Terms follow [GLOSSARY.md](../../../GLOSSARY.md). Paint from the **Encounter snapshot** ([ADR 0011](../../adr/0011-combat-hud-paints-from-encounter-snapshot.md)).

Figma: [Spec – Combat Feedback (draft)](https://www.figma.com/design/GFxvaSsRTITaa8gbI8IuRd/Tactics-Dungeon-Crawler?node-id=30-2) · [1920×1080 Combat Grid view](https://www.figma.com/design/GFxvaSsRTITaa8gbI8IuRd/Tactics-Dungeon-Crawler?node-id=30-3) · [Legend and palette swatches](https://www.figma.com/design/GFxvaSsRTITaa8gbI8IuRd/Tactics-Dungeon-Crawler?node-id=30-4) · [Grid patterns and Hover — TAC-155 (split from TAC-81)](https://www.figma.com/design/GFxvaSsRTITaa8gbI8IuRd/Tactics-Dungeon-Crawler?node-id=33-113). The Grid view combines several representative states; in play, only one rejection is marked at a time.

## Feedback vocabulary

| State | Shape / symbol | Color | Motion | Duration | Layer / z-order | Ticket |
|---|---|---|---|---|---|---|
| Rejected Cell | Double dashed border around the Cell; octagon with a horizontal bar at the Cell's front edge | #FFF4D6 | Static | Immediate; no timeout; clear on the events below | Z3 border; Z5 octagon | TAC-93 |
| Rejected Action Slot | Double dashed border inside the Action Slot; same octagon in its top-right corner, clear of costs | #FFF4D6 | Static | Immediate; no timeout; clear on the events below | Z8 | TAC-93 |
| Attack with no Ability chosen | Same double dashed border around the whole Action Bar; one octagon at the bar's left end | #FFF4D6 | Static | Immediate; no timeout; clear on the events below | Z8 | TAC-93 |
| Hit | Single solid-border plaque with a filled diamond: **Hit** | #FFB86B | Rise, hold, fade; Character uses existing punch | 0.20 s rise, 0.70 s hold, 0.30 s fade (1.20 s) | Z7 | TAC-99 |
| Blocked hit | **Hit** plaque plus existing **Blocked** or **Blocked (2 absorbed)** number style | #FFB86B | Same as Hit | 0.20 s rise, 0.70 s hold, 0.30 s fade (1.20 s) | Z7 + Z6 | TAC-99, TAC-78 |
| Miss | Dashed rounded plaque, italic: **Miss**; no damage number | #D6D6D6 | Rise, hold, fade; no punch or shake | 0.20 s rise, 0.70 s hold, 0.30 s fade (1.20 s) | Z7 | TAC-99 |
| Killed | Double solid-border plaque: **Killed**; four separated arcs on its last Cell | #EDE0C4 | Plaque rises, holds, fades; Character uses existing shrink | 0.20 s rise, 1.10 s hold, 0.30 s fade (1.60 s) | Z7 plaque; Z1 arcs | TAC-99 |
| Damage | Filled downward triangle; **-6**; keep existing **(2 absorbed)** suffix | #FF5A5A Party; #FFFFFF enemy; #FF8A3D true damage | Rise, hold, fade | 0.20 s rise, 0.70 s hold, 0.30 s fade (1.20 s) | Z6 | TAC-78 |
| Healing | Filled upward triangle; **+6** | #7CFF9A | Rise, hold, fade | 0.20 s rise, 0.70 s hold, 0.30 s fade (1.20 s) | Z6 | TAC-78 |
| Mana | Open diamond; **-3 Mana** or **+2 Mana** | #6EB6FF | Rise, hold, fade | 0.20 s rise, 0.70 s hold, 0.30 s fade (1.20 s) | Z6 | TAC-78 |
| Action Points and Conditions | Keep existing **+1 AP** and Condition names | #FFD54A AP; authored Condition color | Rise, hold, fade | 0.20 s rise, 0.70 s hold, 0.30 s fade (1.20 s) | Z6 | TAC-78 |
| Reachable movement | Existing Cell fill | #3A8EAE fill | Fill fade-in/out | 0.15 s | Z0 | TAC-81 |
| Movement path | Existing Cell fill | #8BE7FF fill | Fill fade-in/out | 0.15 s | Z0 | TAC-81 |
| Ability range | Existing Cell fill | #8A6A3A fill | Fill fade-in/out | 0.15 s | Z0 | TAC-81 |
| Valid enemy target | Existing Cell fill; enemy Character keeps its existing ring | #D24A3A fill; #C84A3A ring | Fill fade-in/out | 0.15 s | Z0 | TAC-81 |
| Valid ally target | Existing Cell fill | #3EAE68 fill | Fill fade-in/out | 0.15 s | Z0 | TAC-81 |
| Ability Area | Existing Cell fill | #E0B04A fill | Fill fade-in/out | 0.15 s | Z0 | TAC-81 |
| Hover | Existing Cell fill | #B0AAA0 fill | Fill fade-in/out | 0.15 s | Z0 | TAC-81 |
| Active Cell | Existing active fill; Character ring identifies the Character | #D4B06A fill | Fill fade-in/out | 0.15 s | Z0 | TAC-81 |
| Telegraph | Existing Cell fill; existing overlap fill when an Area or path shares the Cell | #A8222A fill; #FF734D with Area or path | Enter immediately; fade out | 0 s enter; 0.15 s exit | Z0 | TAC-81 |
| Selected Character | Existing ring disc plus a continuous outer circle | #E0C070 | Scale between 0.9 and 1.2 | 0.12 s | Z4 | TAC-81 |
| Acting Character, not selected | Existing ring disc plus four short outward ticks at the corners | #E09040 | Scale between 0.9 and 1.2 | 0.12 s | Z4 | TAC-81 |
| Heavy hit camera shake | No added shape; Hit or Killed cue remains | Unchanged | Two decaying cycles; no rotation | 0.20 s maximum | Camera | TAC-81 |

Every new mark and floating text uses an opaque #100D0B backing or keyline. Each floating label is a plaque with 8 px horizontal and 3 px vertical padding at 1920×1080. The colors in the Grid rows are the existing Cell fills. Additional Grid patterns and Hover brackets belong only to TAC-155 and are described under [Grid patterns and Hover — TAC-155 (split from TAC-81)](#grid-patterns-and-hover--tac-155-split-from-tac-81). TAC-81 Grid highlights remain fades-only. Draw symbols as simple geometry rather than font glyphs that may be missing.

Keep existing **Grid** colors. Neutral **Cells** remain #6E6A62 and #68645C. The **Grid** consists of square **Cells**, each 2 Unity units wide. `Assets/Runtime/Content/Combat/Cell.prefab` still references `Assets/Runtime/Presentation/Combat/HexTileMesh.asset`; this is a note only, and this spec does not change that mesh.

## Layers and overlap

From lowest to highest:

| Layer | Content |
|---|---|
| Z0 | Neutral **Cells** and one highlight fill per **Cell** |
| Z1 | **Killed** ground arcs |
| Z2 | TAC-155 **Grid** patterns and Hover brackets; not implemented by TAC-81 |
| Z3 | Rejected **Cell** border |
| Z4 | **Characters**, rocks, and **Character** rings, using normal depth |
| Z5 | Rejected octagon on a **Cell**, camera-facing, drawn above **Characters** |
| Z6 | Floating numbers, Action Points, and **Conditions** |
| Z7 | Hit, Miss, and **Killed** outcome labels |
| Z8 | Existing UI Toolkit HUD, including nameplates, **Action Bar**, combat log, Flash, and pause |

1. **Grid fills.** Keep the current `GridView.Paint` precedence. In **Ability** targeting, later entries win in this order: range, valid ally or enemy target, Area. In movement, path wins over reachable movement, and Hover paints only a **Cell** that is not reachable. Active then wins, and telegraph wins last. A telegraph that also contains an Area or path keeps its existing #FF734D fill. A rejected mark never replaces the underlying fill.
2. **Placement of ground marks.** On a 2-unit **Cell**, the rejected border sits 0.10 units inside the edge, with a second line 0.10 units further in. The rejected octagon is camera-facing at the front-center edge, 24×24 px at 1920×1080. No ground mark covers the **Character**'s body.
3. **Floating stack.** Put one vertical stack beside each **Character**. The outcome label is the top row; numbers follow below it in event order. Align every row to the edge nearest the **Character**. Rows are at least 32 px high with 4 px between them. Maximum three rows per **Character**, including the outcome. Do not add random offsets.
4. **Candidate positions.** Try, in order: right of the **Character**; left of the **Character**; below the **Character** on screen; above the **Character**'s nameplate. Reserve the whole stack's swept area, including its full rise, at spawn. Keep an 8 px gap from every living nameplate, every **Character** body and head, rejected octagons, other floating stacks, fixed HUD panels, and the screen edge. All pixel values are at 1920×1080 and scale with screen height.
5. **Priority.** Nameplates and HUD never move for feedback. If stacks must move, priority from highest to lowest is: **Killed**, Hit or Miss, damage, healing, **Mana**, Action Points and **Conditions**. A mixed stack takes its highest priority. Equal priority keeps the older stack in place. The lower or newer stack tries the next candidate position. Keep a stack in its chosen position until it expires unless camera movement or **Character** movement makes it collide. If none of the four primary positions is free, try the right and left positions again, shifted 36 px upward, then 72 px upward.
6. **Overflow.** Do not merge or drop any cue. Additional numeric cues wait in priority order, then arrival order, for that **Character**. A waiting cue appears in the next free row and starts its own timer. If no candidate position is free, hold the cue for 0.30 s and recheck each frame; if a free position appears, use it. Before 0.30 s, no floating labels overlap. At 0.30 s, place the cue at the fallback position that covers the fewest Action Points or **Condition** rows. Only Action Points and **Condition** rows may be covered. **Killed**, Hit, Miss, damage, healing, and **Mana** rows are never covered by another floating label. The higher-priority label draws on top; if two Action Points or **Condition** rows overlap, move one of them instead of covering either. Even fallback positions avoid every nameplate, **Character** body and head, rejected octagon, HUD panel, and screen edge. This rule also applies when stacks move because of camera movement or **Character** movement. If no fallback position meets these limits, keep the cue in its queue and place it on the first frame that a valid position is free.
7. **New outcome on the same Character.** A **Killed** result replaces Hit for the same lethal hit and takes the top row; it shows that single result as **Killed**. A later separate outcome waits in the queue until the previous outcome expires or a row is free. Normal expiry removes each row when its own timer ends.
8. **Killed and nameplates.** Capture the **Killed** **Character**'s final **Cell** position when the result appears. Its plaque and lethal damage number stay anchored there and do not shrink with the **Character**. Remove its living nameplate when its view leaves the **Grid**, with no duplicate nameplate ([TAC-64](https://frenchtr.atlassian.net/browse/TAC-64)). The temporary **Killed** plaque is an outcome label, not a nameplate. After 1.60 s, an empty **Cell** shows no **Killed** plaque, arcs, or leftover nameplate. If another **Character** enters that **Cell**, keep the remaining **Killed** plaque beside it and leave the new **Character**'s nameplate clear.

No floating feedback or new mark intercepts pointer input.

## Wording and lifetimes

| Result | Show | Do not show |
|---|---|---|
| Attack lands and target survives | **Hit**, with the existing damage number | No extra word for a critical hit; the combat log keeps "(critical)" |
| Attack lands but Health does not drop | **Hit**, with existing **Blocked**, optionally followed by the existing **(N absorbed)** suffix | **Miss** |
| **Combat** rules report a miss | **Miss** only on the target; the attacker still shows any **Mana** spend | Damage number, punch, camera shake |
| Target reaches 0 Health | **Killed**, with the lethal damage number | A separate **Hit** for the same lethal hit |
| Healing, **Mana** change, Action Point gain, or **Condition** | The corresponding numeric or **Condition** float | **Hit** or **Miss** |
| Rejected action | Rejected mark and the existing Flash text | **Miss** |

Use these exact player-facing words: **Hit**, **Miss**, **Killed**. Show the same outcome for either **Side**. Preserve existing damage colors to keep the current distinction between Party damage, enemy damage, and true damage. Preserve existing zero-value healing and **Mana** floats as **+0** and **+0 Mana**; show the actual applied amount. Party and enemy identity continues to come from the existing **Character** rings and nameplates.

**Miss dependency.** Miss is a confirmed **Combat** result. [TAC-154](https://frenchtr.atlassian.net/browse/TAC-154), Hit chance: attacks can miss based on **Accuracy** and **Evasion**, blocks TAC-99 and supplies the miss result and its combat log entry. Hit % = clamp(85 + 2 × (attacker **Accuracy** − target **Evasion**), 60, 95). Keep the **Miss** plaque. TAC-99 cannot complete its Miss criterion until that Feature lands. Do not infer **Hit** from every entry in the existing `AbilityResult.hits` list, which also contains **Characters** affected by other **Abilities**, and do not infer **Miss** from zero damage or from an Area that affects no **Character**.

### Rejected actions

- Trigger the rejected mark from the rejection Flash, in the same frame, together with the rejected **Cell** or **Action Slot**. Do not trigger it from the command result: a Confirm that selects another **Party** **Character** currently reports a rejected command result.
- Keep the existing 2 s Flash with its existing wording, including **Out of reach (AP or move range)** and **Choose an attack first (1-N)**. The Flash is a HUD message. The rejected mark remains after the Flash disappears and has no timeout.
- Show only one rejected mark at a time. A new rejection replaces the previous mark immediately; repeating the same rejection does not duplicate it.
- A rejected **Action Bar** shortcut marks the shortcut that was used. If the rejected **Ability** was chosen by keyboard or from the **Ability Library**, mark its first matching **Action Bar** **Action Slot**, or the whole **Action Bar** if it has no shortcut.
- A rejection Flash that identifies neither a **Cell** nor an **Action Slot**, such as waiting while busy, keeps only its existing Flash.
- Clear the mark on the first frame of the next accepted player move, **Ability**, or **Consumable** use, an accepted End Turn, a change of Selected **Character** (Tab, the Party strip, or clicking another **Party** **Character**), or the end of the **Combat Encounter** in **Victory** or **Defeat**. Teardown also clears it.
- Selecting the already Selected **Character** does not change the Selected **Character** and does not clear the mark. An enemy action does not clear it unless the **Combat Encounter** ends or the Selected **Character** changes.
- As specified in TAC-93, successfully choosing an **Ability** also clears only the whole-**Action Bar** mark caused by choosing no **Ability**. Choosing an **Ability** does not clear a rejected **Cell** or **Action Slot** mark.
- Hovering, moving the camera, and canceling targeting do not clear the mark. Another rejected attempt replaces it with the latest mark.
- A rejection spends no **Resources** and leaves the player able to choose another action. TAC-93 adds one combat log entry for each rejection, with the rejection reason; current `main` does not log rejections.

### Final Killed cue and leaving Combat

- When **Victory** or **Defeat** follows a final **Killed** result, keep **Combat** presentation on screen until that **Killed** cue completes its full 1.60 s, measured from the moment the cue appears. Both the plaque and the four arcs remain through the cue's fade. Leave **Combat** only after it has faded out, then show **Reward** for **Victory** or **Summary** for **Defeat**.
- Show the final **Killed** cue immediately, ahead of queued lower-priority cues. If one action **Kills** several **Characters** and ends the **Combat Encounter**, wait for the latest of those **Killed** cues.
- Pause freezes the final cue and the wait. Resume continues both from where they stopped.
- Return to Title, or otherwise leaving **Combat** explicitly, tears down immediately during this wait and removes all feedback and queued cues.
- When **Reward** or **Summary** appears, teardown removes all **Combat** nameplates, the **Grid**, and floating feedback ([TAC-84](https://frenchtr.atlassian.net/browse/TAC-84), TAC-64). TAC-77 teardown must allow the normal exit to wait for the final cue.
- This wait delays only leaving **Combat** after **Victory** or **Defeat**. It does not change the **Encounter** busy state for normal resolve.

## Timing

| Element | Start | Timeline | Encounter busy? |
|---|---|---|---|
| Floating numbers, Hit, Miss | First frame the result is shown, at full opacity | 0–0.20 s: rise 0.35 Unity units in camera-up direction, ease-out. 0.20–0.90 s: hold. 0.90–1.20 s: fade 100% to 0%, stationary. Remove at 1.20 s | No |
| **Killed** plaque and arcs | First frame **Killed** is shown | 0–0.20 s: plaque rises. 0.20–1.30 s: hold. 1.30–1.60 s: plaque and arcs fade. Arcs do not move. Remove at 1.60 s | No |
| Hit punch and **Killed** shrink | With the resolved result | Keep [TAC-76](https://frenchtr.atlassian.net/browse/TAC-76) behavior: current punch 0.20 s to 1.18 scale; current shrink 0.35 s plus 0.05 s before hiding. TAC-76 keeps these tunable | Yes, per TAC-76 |
| Rejected mark | First frame of the rejection Flash | Full opacity until a clearing event; no timeout; clears immediately | No |
| Flash | Rejection | Existing 2 s | No |
| **Grid** highlight | First frame the **Encounter snapshot** changes | 0.15 s ease-out fill transition; telegraph fill enters immediately | No |
| **Character** ring | Selection or acting state changes | 0.12 s ease-out scale | No |
| Camera shake | With a heavy hit | 0.20 s maximum, decaying to zero | No additional time |

Use scaled game time. Pause freezes every timer and resumes it without jumping. Text faces the camera on every frame by copying the camera rotation. Tweening uses the installed PrimeTween 1.3.3 in Presentation; Domain and Application stay free of PrimeTween. Floating feedback never extends the busy state in [ADR 0012](../../adr/0012-combat-encounter-stays-busy-until-presentation-settles.md). Teardown stops all of these tweens and removes all feedback, including queued feedback.

## Highlights, rings, and camera shake — TAC-81

- **Fill transition.** Interpolate each opaque **Cell** from its currently displayed color to the exact target color. Do not make the **Cell** transparent. At 0.15 s, assign the exact target color.
- **Telegraph transition.** Telegraphs are warnings: their existing fill appears immediately when they begin. A telegraph that ends uses the normal 0.15 s transition to the next fill. TAC-81 uses the existing **Grid** fills only.
- **Interruption.** If the state changes mid-transition, start a new 0.15 s transition from the current displayed color. Repainting the same state, including the existing per-frame `GridView.Paint`, must not restart the transition.
- **Rings.** Keep existing local X/Z scales: 0.9 normal, 1.2 selected or acting. Keep Y at 0.02. Selected takes color and shape priority when the same **Character** is both selected and acting. Change ring color and outer shape on the first frame; tween only scale, with no overshoot. Interrupt from the current scale. Outer marks stay within the 2-unit **Cell**. Hide the ring when the **Character** becomes **Killed**.
- **Heavy hit.** One landed hit removes Health equal to at least **Heavy Hit Health Percent** of the target **Character**'s maximum Health. Expose **Heavy Hit Health Percent** as an Inspector tuning knob on the TAC-81 camera shake component in Presentation, default **25**. Changing it changes the threshold. Exactly the threshold counts as heavy. Apply the same rule to Party and enemy **Characters**.
  - Health removed is Health before the hit minus Health after the hit. A **Killed** **Character** has 0 Health, so overkill counts only the Health it had left.
  - Exclude **Blocked** hits, hits that remove 0 Health (including hits fully reduced by Armor or absorption), and **Condition** ticks such as Burn or Bleed, even if a tick removes 25% or more. Also no shake for Miss, rejection, healing, or **Mana**.
  - Retaliation is a landed hit: it counts as heavy if it meets the threshold, and still shares the single shake for that action.
  - When [TAC-126](https://frenchtr.atlassian.net/browse/TAC-126) is in, play `sfx_combat_hit_heavy` with a heavy hit; a non-heavy hit plays the normal hit sound. If a reduced or disabled camera shake setting exists later ([TAC-153](https://frenchtr.atlassian.net/browse/TAC-153)), classification and the heavy-hit sound remain unchanged. This spec does not add that setting.
- **Shake limits.** Duration 0.20 s. Maximum displacement is 4 px at 1920×1080, proportional to screen height, measured as the combined length of horizontal and vertical offsets. Use two decaying cycles that end at zero. No camera rotation or zoom change.
- **Repeated heavy hits.** Shake once per action containing one or more heavy hits, including an Area **Ability** with several targets and Retaliation during that action. Do not add amplitudes or extend duration within an action. A separate action with a heavy hit gets its own shake; if a previous shake is still active, replace its offset and start the new shake from zero without adding the two offsets.
- **Camera integration.** Add shake as a separate offset to the camera's local position. Do not write it into the smoothed pan, rotate, or zoom state. Pan, rotate, and zoom input continue to smooth as before. Determine pointed-at **Cells** from the unshaken camera so the shake cannot change the target. If the **Encounter** settles before the shake ends, let the remaining part of the 0.20 s shake finish without keeping the **Encounter** busy. Clear it on teardown as well.
- Leave UI Toolkit unchanged for TAC-78 and TAC-81. TAC-93 changes only the rejected-mark rendering on the **Action Bar**. Doors remain out of scope.

## Palette check

Calculated from authored sRGB values before scene lighting. ΔE is CIE76 distance in CIELAB D65. Protanopia and deuteranopia use Machado et al. (2009) at full severity in linear RGB. Contrast is the WCAG ratio.

The rejected ivory stays near-white under protanopia and deuteranopia. Enemy red #D24A3A and telegraph red #A8222A shift toward darker olive and brown. The smallest ΔE between the rejected mark and either basic red is 50.0 under deuteranopia and 54.0 under protanopia.

| Existing background / state | Color | ΔE normal | ΔE protanopia | ΔE deuteranopia | #FFF4D6 contrast | #100D0B contrast |
|---|---|---|---|---|---|---|
| Enemy target | #D24A3A | 74.1 | 54.0 | 50.0 | 4.01:1 | 4.41:1 |
| Enemy ring | #C84A3A | 72.1 | 54.8 | 50.3 | 4.26:1 | 4.15:1 |
| Telegraph | #A8222A | 81.6 | 66.4 | 58.7 | 6.55:1 | 2.70:1 |
| Telegraph overlap | #FF734D | 68.0 | 43.6 | 44.4 | 2.45:1 | 7.20:1 |
| Checker A | #6E6A62 | 52.5 | 52.1 | 52.8 | 4.91:1 | 3.60:1 |
| Checker B | #68645C | 54.9 | 54.5 | 55.2 | 5.37:1 | 3.29:1 |
| Reach | #3A8EAE | 59.0 | 52.6 | 61.1 | 3.39:1 | 5.22:1 |
| Path | #8BE7FF | 42.3 | 32.0 | 40.9 | 1.28:1 | 13.81:1 |
| Range | #8A6A3A | 52.4 | 52.8 | 51.2 | 4.56:1 | 3.88:1 |
| Ally target | #3EAE68 | 57.9 | 34.8 | 35.6 | 2.57:1 | 6.88:1 |
| Area | #E0B04A | 47.5 | 49.2 | 45.9 | 1.83:1 | 9.66:1 |
| Active | #D4B06A | 34.0 | 34.7 | 33.2 | 1.88:1 | 9.42:1 |
| Hover | #B0AAA0 | 28.3 | 28.0 | 28.5 | 2.11:1 | 8.39:1 |

Ivory alone is weak on light **Cells**, especially the path (#8BE7FF, 1.28:1). The dark backing fixes this: on every existing **Grid** color above, at least one of the ivory and dark backing has at least 4.15:1 contrast. Check rendered lighting again in captures.

| Foreground | Normal | Protanopia | Deuteranopia | Contrast on #100D0B |
|---|---|---|---|---|
| Rejected | #FFF4D6 | #FBF3D4 | #FEF6D7 | 17.67:1 |
| Hit | #FFB86B | #CFBD64 | #E0CD6C | 11.36:1 |
| Miss | #D6D6D6 | #D6D6D6 | #D6D6D6 | 13.32:1 |
| Killed | #EDE0C4 | #E7DFC2 | #EAE3C5 | 14.81:1 |
| Damage to Party | #FF5A5A | #867D59 | #B0A055 | 6.33:1 |
| Damage to enemy | #FFFFFF | #FFFFFF | #FFFFFF | 19.36:1 |
| True damage | #FF8A3D | #AC9933 | #C8B33B | 8.26:1 |
| Healing | #7CFF9A | #FFEC93 | #EFE0A0 | 15.33:1 |
| Mana | #6EB6FF | #97B9FF | #84ABFE | 9.04:1 |
| Action Points | #FFD54A | #ECD235 | #F6DE51 | 13.71:1 |

Existing damage red #FF5A5A and healing green #7CFF9A come closer under deuteranopia (ΔE 24.4, compared with 123.4 normally), and both become yellowish. Under tritanopia, healing green and **Mana** blue #6EB6FF are also closer (ΔE 23.6). Hit, Miss, and **Killed** differ in words and border shapes, even where their light colors are similar. Therefore every cue also uses a distinct shape, sign, or word. Existing **Grid** fills are unchanged. The TAC-155 **Grid** patterns provide an additional non-color distinction. Before TAC-155 is implemented, **Grid** highlights remain distinguishable only by their existing fill colors.

## Existing assets

Reuse only these existing project assets. No new imported, generated, or third-party asset is required.

| Asset | Use |
|---|---|
| `Assets/Runtime/Content/Combat/Cell.prefab` | Existing **Cell**; attach presentation marks without changing its mesh |
| `Assets/Runtime/Presentation/Combat/Cell.mat` | Existing **Cell** material and runtime tinting for **Grid** marks |
| `Assets/Runtime/Content/Combat/Character.prefab` | Existing **Character**; reuse its Ring child and add outer ring marks |
| `Assets/Runtime/Presentation/Combat/CharacterLit.mat` | Existing **Character** and ring material |
| `Assets/Runtime/Presentation/Combat/CharacterBase.mat` | Existing base; runtime-tinted instances can draw dark backings |
| `Assets/Runtime/Content/Combat/FloatingText.prefab` | Outcome labels and all floating numbers; add backing and simple symbol children |
| `Assets/Runtime/Content/Camera/CameraRig.prefab` | Existing camera rig; add the separate shake offset |
| `Assets/Runtime/Content/Combat/Rock.prefab`, `Assets/Runtime/Presentation/Combat/Rock.mat` | Existing blocked **Cells**, unchanged |
| `Assets/Runtime/Content/Hud/HudArtCatalog.asset` | Existing **Action Bar** icons and portraits, unchanged |
| `Assets/Runtime/Presentation/Shell/CombatHud.uss`, `Assets/Runtime/Presentation/Shell/CombatHud.uxml` | Existing **Action Bar**; TAC-93 adds the rejected mark here |

The listed **Cell** and **Character** materials are opaque. Engineering must verify that dark backings and fading ground marks can fade correctly; if the existing materials cannot do so, raise the smallest material change to Producer before adding assets. Do not use `Assets/Runtime/Presentation/Shell/Icons/` or `Assets/ThirdParty/` for these new cues: the Shell icons (including `skull.svg`, `shield.svg`, and `crosshair.svg`) and some third-party packs have unresolved source or license records.

## Acceptance criteria and captures

Verify each criterion with TAC-103-style captures: a composited **Game View still**, including the HUD, paired with the **Encounter snapshot** from the same **Named Combat beat**. Capture at 1920×1080 unless stated otherwise. `t = 0` is the first frame of the named feedback event. Use a series of stills for timing checks; timing tolerance is one frame at 60 fps. A grayscale conversion of a captured still is sufficient to check non-color distinctions. TAC-103 currently names only **Combat** start, targeting, and settled Attack beats, so the additional timed beats need capture support.

### TAC-93 — Rejected actions

- [ ] **93-1.** Confirm an out-of-reach move. The still at 0 s shows the double dashed ivory border and octagon on that **Cell**, the Flash **Out of reach (AP or move range)**, unchanged Action Points, and a new combat log entry for the rejection. The mark and the rejection Flash appear on the same first frame.
- [ ] **93-2.** Use an unavailable **Ability** from a known **Action Slot**. The still shows the same border and octagon only on that **Action Slot**; its icon and cost remain readable.
- [ ] **93-3.** Click an enemy **Character** with no **Ability** chosen. The still shows one border and octagon around the whole **Action Bar** and the existing **Choose an attack first** Flash.
- [ ] **93-4.** Capture at 2.5 s, at 10 s, then after hovering another **Cell**, moving the camera, canceling targeting, and trying another rejected action. The Flash has expired; the mark remains through the wait, hover, camera movement, and cancel; the second rejection leaves exactly one mark, on the latest target.
- [ ] **93-5.** Perform a legal move. The first capture after acceptance shows no rejected mark. Repeat separately with a legal **Ability**, a legal **Consumable**, and End Turn. In separate runs, choose a legal **Ability** after 93-3 and confirm the whole-**Action Bar** mark clears; choose a legal **Ability** after 93-1 and after 93-2 and confirm those marks remain.
- [ ] **93-6.** Capture a rejected enemy target and a rejected telegraph **Cell**. In color and grayscale, the octagon and double dashed border remain visible, and the underlying **Cell** fill remains visible.
- [ ] **93-7.** Clear a rejected mark by changing the Selected **Character**, in separate runs using Tab, the Party strip, and clicking another **Party** **Character** on the **Grid**. The first capture after each change shows no rejected mark and no new rejection mark on the newly Selected **Character**.
- [ ] **93-8.** In a test fixture, capture the **Combat Encounter** at the end of a **Victory** and, separately, a **Defeat**, with a rejected mark seeded immediately before the **Encounter** ends. The first capture after the **Encounter** ends shows no rejected mark, even though the final **Killed** cue may still be visible. Also capture the first frame after teardown: no mark remains.

### TAC-99 — Hit, Miss, and Killed

- [ ] **99-1.** Capture at 0.40 s after a nonlethal hit. Exactly one solid-border diamond plaque **Hit** appears beside the target **Character**, with its damage number. The snapshot shows the same Health loss, and the combat log records that hit.
- [ ] **99-2.** Once [TAC-154](https://frenchtr.atlassian.net/browse/TAC-154) is available, capture at 0.40 s after a miss. A dashed rounded **Miss** plaque appears beside the target, with no damage number or punch. The snapshot shows unchanged target Health, and the combat log records the miss.
- [ ] **99-3.** Capture a fully blocked hit at 0.40 s. It shows **Hit** and **Blocked** with any existing absorbed suffix; it does not show **Miss**.
- [ ] **99-4.** Capture a lethal hit at 0.10 s, 0.40 s, 1.20 s, and 1.65 s. The first three show one double-border **Killed** plaque at the original **Cell**, with the lethal damage number while that number lasts; there is no **Hit** plaque for that hit. By 0.40 s the **Character** view and its nameplate are gone. At 1.65 s all **Killed** feedback is gone.
- [ ] **99-5.** Capture healing and **Mana** restoration at 0.40 s. Neither shows **Hit**, **Miss**, or **Killed**.
- [ ] **99-6.** **Kill** the last enemy **Character** and, in a separate run, the last **Party** **Character**. Capture at 0.40 s, 1.50 s, and 1.65 s. At 0.40 s and 1.50 s, **Combat** still shows the **Killed** plaque and arcs. At 1.65 s, after the cue has faded out, capture **Reward** or the **Defeat** **Summary**; no **Combat** nameplates, **Grid**, or floating feedback remain.
- [ ] **99-7.** Pause at 0.40 s during the final **Killed** cue. Capture after 2 s of pause: the cue is unchanged and **Combat** remains. Resume and capture 1.0 s and 1.25 s later: **Combat** is still visible before 1.60 s of unpaused time and leaves after it.
- [ ] **99-8.** During the final **Killed** cue, use Return to Title. The first capture afterward shows the Title and no **Combat** feedback or queued cues.

### TAC-78 — Floating numbers

- [ ] **78-1.** Capture Party damage, enemy damage, true damage, healing, **Mana** spend, and **Mana** restore at 0.40 s. Each matches the vocabulary table for color, symbol, sign, and the word **Mana**. Show +0 healing and +0 **Mana** in a separate capture at full **Resources**.
- [ ] **78-2.** Capture one number at 0, 0.20, 0.90, 1.05, and 1.20 s. Compare its position relative to its **Character** with the camera fixed: it has risen 0.35 Unity units by 0.20 s, stays there through 0.90 s at full opacity, is about half opacity at 1.05 s, and is absent at 1.20 s.
- [ ] **78-3.** Capture the same stack at two camera yaws 90° apart and at minimum and maximum zoom. Text remains parallel to the camera and readable, and the stack does not cover nameplates or HUD.
- [ ] **78-4.** Capture three adjacent **Characters** receiving simultaneous results, including a **Killed** result, near a screen edge and near the **Action Bar**. At 0.40 s, each **Character** has at most three rows; stacks have at least 8 px clearance from nameplates, **Characters**, HUD, and screen edges.
- [ ] **78-5.** Emit four numeric cues for one **Character** in one frame, with no outcome. At 0.40 s three are visible. In a capture just after the first rows expire, the fourth appears. Each value is shown exactly once across the series.
- [ ] **78-6.** After resolve settles, capture while a number is still visible. The snapshot is not busy. Pause for 1 s between two captures: text position and opacity are unchanged. Tear down while text and queued cues exist: the first subsequent capture contains no feedback.
- [ ] **78-7.** Show an existing Action Point gain and a **Condition**. Their existing wording and colors appear at 0.40 s and follow the same stack rules.
- [ ] **78-8.** On a crowded **Grid** with an Area **Ability** damaging several adjacent **Characters**, fill all free candidate positions around another **Character** and emit a damage cue. Capture at 0.15 s and 0.30 s: before 0.30 s there is no overlap; at 0.30 s the damage cue appears over an Action Points or **Condition** row only. It draws on top, and every visible **Killed**, Hit, Miss, damage, healing, and **Mana** row remains fully uncovered by other floating labels.
- [ ] **78-9.** Repeat 78-8 with every candidate position covering a protected row or a nameplate, **Character**, or HUD. At 0.30 s the cue remains queued and nothing is covered. Free a position and capture the next frame: the queued cue appears. Across the series, no cue is merged or dropped before teardown.

### TAC-81 — Highlights, rings, and shake

- [ ] **81-1.** Capture each **Grid** state in the main vocabulary at 0 s, 0.075 s, and 0.15 s after it starts, including Hover, range, and path changes. At 0.075 s a fading fill is between its previous and target colors. At 0.15 s the fill is the exact target color, allowing for the scene lighting established by a settled reference capture. With only TAC-81 implemented, no TAC-155 **Grid** pattern or Hover brackets appear.
- [ ] **81-2.** Move Hover between two **Cells** and change Hover again at 0.075 s. Captures at 0.075 s and 0.225 s show a continuous transition to the latest state, then the exact settled color. Keep Hover unchanged for 0.30 s: the fill remains settled.
- [ ] **81-3.** Capture a telegraph beginning at 0 s: its fill is fully visible immediately. Capture a telegraph overlapping a path and one overlapping an Area: the existing #FF734D overlap fill appears.
- [ ] **81-4.** Capture selection changes at 0, 0.06, and 0.12 s. The new ring shape and color are present immediately. Scale moves between 0.9 and 1.2 without overshoot and reaches its target at 0.12 s. A separate acting, unselected **Character** shows the four-tick ring.
- [ ] **81-5.** Capture a heavy hit at 0, 0.05, 0.10, 0.15, and 0.20 s, with a fixed camera reference. Compare each still with an unshaken reference capture: displacement never exceeds 4 px, and the 0.20 s capture has zero shake offset. Capture a normal hit and a miss: neither displaces the camera.
- [ ] **81-6.** Trigger an Area **Ability** with three heavy hits, then capture at the same intervals. The camera shakes exactly once. Displacement still never exceeds 4 px and shake ends within 0.20 s of the first shake.
- [ ] **81-7.** Pan, rotate, and zoom during a heavy hit. Captures during and after it show continuous camera movement and the same final camera pose as the equivalent unshaken input. Captures at the same pointer position before and during shake show the same hovered **Cell**.
- [ ] **81-8.** Tear down during a highlight transition and during a shake. The first capture afterward shows no leftover mark and the restored camera pose.
- [ ] **81-9.** For both a Party **Character** and an enemy **Character** with 40 maximum Health, capture hits removing 9, 10, and 11 Health at 0.05 s. Only 10 and 11 shake.
- [ ] **81-10.** Capture a lethal hit against 9 remaining Health out of 40, and one against 10 remaining Health out of 40, with overkill damage. Only the second shakes.
- [ ] **81-11.** Capture a **Blocked** hit, a hit reduced to 0 Health loss by Armor, a hit fully absorbed by a **Condition**, a **Condition** tick removing at least 25% of maximum Health, a rejection, healing, and a **Mana** change. None shakes.
- [ ] **81-12.** Capture a normal hit against a **Character** whose Retaliation removes at least 25% of the attacker's maximum Health: the camera shakes once. Repeat with both the initial hit and Retaliation being heavy: still one shake. Repeat with Retaliation below the threshold: no shake.
- [ ] **81-13.** Set **Heavy Hit Health Percent** to 50 in the Inspector. Capture a 10-Health hit and a 20-Health hit against 40 maximum Health: only the 20-Health hit shakes.
- [ ] **81-14.** With TAC-126 present, pair 81-9 and 81-13 captures with the audio event record: each heavy hit plays `sfx_combat_hit_heavy` once with the shake, and a normal hit plays the normal hit sound. If a later setting reduces or disables shake, the heavy-hit sound still plays.

## Grid patterns and Hover — TAC-155 (split from TAC-81)

> **Grid patterns and Hover — TAC-155 (split from TAC-81).** These **Grid** patterns and Hover brackets belong to [TAC-155](https://frenchtr.atlassian.net/browse/TAC-155). TAC-81 **Grid** highlights remain fades-only: TAC-81 does not implement these patterns, and TAC-81 acceptance does not include any check in this section. TAC-155 uses TAC-81's fill transitions and does not change state colors, fade timing, rings, camera shake, or gameplay rules.

| State | Shape / symbol | Color | Motion | Duration | Layer / z-order | Ticket |
|---|---|---|---|---|---|---|
| Reachable movement | Single filled dot at the front-center inset of the Cell | #3A8EAE fill | Pattern fade-in/out with fill | 0.15 s | Z2.1 | TAC-155 |
| Movement path | Three connected dots across the Cell along the path | #8BE7FF fill | Pattern fade-in/out with fill | 0.15 s | Z2.3 | TAC-155 |
| Ability range | Two short horizontal bars, one at the left edge and one at the right edge | #8A6A3A fill | Pattern fade-in/out with fill | 0.15 s | Z2.2 | TAC-155 |
| Valid enemy target | Downward triangle on the Cell; enemy Character keeps its existing ring | #D24A3A fill; #C84A3A ring | Pattern fade-in/out with fill | 0.15 s | Z2.3 | TAC-155 |
| Valid ally target | Upward triangle on the Cell with a horizontal bar beneath it | #3EAE68 fill | Pattern fade-in/out with fill | 0.15 s | Z2.3 | TAC-155 |
| Ability Area | Single solid inner border | #E0B04A fill | Pattern fade-in/out with fill | 0.15 s | Z2.4 | TAC-155 |
| Telegraph | Three parallel diagonal hatch lines; with any other state, show both patterns | #A8222A fill; #FF734D with Area or path | Enter immediately with telegraph fill; fade out | 0 s enter; 0.15 s exit | Z2.5 | TAC-155 |
| Hover | Four L-shaped corner brackets | #B0AAA0 fill | Pattern fade-in/out with fill | 0.15 s | Z2.6 | TAC-155 |
| Hover over another highlighted Cell | Add the four L-shaped corner brackets over any other hovered Cell, as well as every other active pattern on that Cell | #FFF4D6 brackets | Bracket fade-in/out | 0.15 s | Z2.6 | TAC-155 |
| Active Cell | Existing fill; the Character ring identifies the Character. Add no grid pattern | #D4B06A fill | Existing fill fade-in/out | 0.15 s | Z0 fill; Z4 ring | Reference only |

This extends Hover brackets beyond the current Hover fill, which paints only a **Cell** that is not reachable during movement, so the pointed-at **Cell** is always identifiable. Hover brackets do not change the underlying fill.

- **Appearance.** Draw TAC-155 patterns as #FFF4D6 lines or shapes with a #100D0B keyline around them, on both sides of every line.
- **Minimum size at 1080p: 12 px.** At 1920×1080, every patterned state, including Hover brackets, is at least **12 px** in its longest screen dimension, excluding its dark keyline, and meets the individual minimums below. This applies at every gameplay-camera zoom and rotation, including the fully zoomed-out camera, which shows the smallest **Cells**. Scale these pixel values by screen height / 1080 at other resolutions.
  - The reachable dot is at least 12 px wide and 8 px high. Each target triangle is at least 12 px wide and 10 px high; the ally triangle's underline is at least 12 px long.
  - The movement path is at least 24 px long, with each of its three dots at least 4 × 4 px. Each **Ability** range bar and each telegraph hatch line is at least 12 px long. Each Hover bracket arm is at least 8 px long.
  - Every ivory line is at least **2 px** thick, with a dark keyline at least **1 px** wide around it. Leave at least **2 px** between the keylines of separate patterns.
  - Enforce these minimums after camera projection. Enlarge patterns within their **Cell** when the camera zooms out; do not shrink a pattern during a fade. For reference, at the default camera angle a fully zoomed-out 2-unit **Cell** is about 116 × 66 px on a 16 × 16 arena and about 93 × 53 px on the 20 × 20 prototype arena.
- **Readability without color.** In grayscale, every patterned state is identifiable from its shape alone. Active **Cell** is identified by its existing **Character** ring. The ivory pattern and its dark keyline differ by ΔE 93.1 under protanopia and 94.0 under deuteranopia, with the authored colors before scene lighting, so distinction does not depend on the fill color. Enemy target and **Ability** range fills, for example, differ by only ΔE 4.2 under protanopia; telegraph and **Ability** range fills differ by only ΔE 7.6 under deuteranopia.
- **Placement.** **Front** means the side of the **Cell** nearest the camera. Keep all Z2 marks inside the rejected **Cell** borders. Place Hover brackets in the four outer corners of the pattern area. Place the continuous Area border inside those corners, leaving a gap between its keyline and the brackets. Place the two range bars at the left and right edges inside the Area border. Place telegraph hatch toward the back-center, and the reachable dot toward the front-left. Place the path or target triangle toward the front-right. If only one small interior symbol is active, it may use its default position shown in Figma; move the symbols into separate positions when they overlap. Keep triangles pointing down or up on screen when the camera rotates. No pattern covers a **Character**'s body.
- **Overlaps.** Keep the existing fill precedence in `GridView.Paint`; only one fill paints a **Cell**. Draw the pattern of **every** active state on that **Cell**, not only the state that won the fill. For example, a telegraph on a valid enemy target shows both the downward triangle and the three hatch lines. Draw Z2 patterns from lowest to highest in this order: reachable movement (Z2.1), **Ability** range (Z2.2), movement path or valid target (Z2.3), **Ability** Area (Z2.4), telegraph (Z2.5), Hover brackets (Z2.6). Draw each pattern's keyline directly below its own ivory mark. Separate positions keep a higher pattern from hiding a lower one. Hover shows on every hovered **Cell**, including Active **Cells**, and its corner brackets leave the other patterns visible. An Active **Cell** keeps its **Character** ring and any other patterns. A rejected mark stays above Z2 and does not remove the underlying patterns. Keep the existing telegraph overlap tint: it applies when an Area or path shares the telegraph **Cell**.
- **Fades.** Use the same start frame and 0.15 s ease-out curve as TAC-81's fill transition. When a state starts, fade its pattern and keyline from 0% to 100%. When it ends, fade both to 0% and remove them at 0.15 s. When one state replaces another, crossfade their patterns; a pattern that both states share stays as it is, or continues toward full opacity from its current opacity. Hover brackets fade in and out over 0.15 s even when the hovered **Cell**'s fill does not change. A telegraph's hatch appears immediately at full opacity, together with its fill, and fades out in 0.15 s.
- **Settlement and cleanup.** If a state changes mid-fade, reverse from the pattern's current opacity without popping. Repainting the same state must not restart a fade. At 0.15 s, every current pattern is fully opaque and every ended pattern is removed. Pause freezes these fades. Teardown stops them and removes all patterns immediately.
- **Assets.** Build the patterns from simple geometry and reuse `Assets/Runtime/Presentation/Combat/Cell.mat` and `Assets/Runtime/Presentation/Combat/CharacterBase.mat`. These materials are opaque: fade by blending the ivory and dark colors toward the displayed **Cell** color, or verify another supported fade with these materials. No new art asset is required. If any new art asset is introduced, record its source and license in `Docs/art/third-party-assets.md` before use, and route unclear licenses to Producer. Leave UI Toolkit unchanged and use the installed PrimeTween 1.3.3.

### TAC-155 acceptance checks

Attach every capture, paired with its **Encounter snapshot**, to [TAC-155](https://frenchtr.atlassian.net/browse/TAC-155), following TAC-103.

- [ ] **155-1.** In one settled 1920×1080 Game View capture of a seeded **Combat Encounter**, show each state on a separate **Cell**: reachable movement, movement path, **Ability** range, valid enemy target, valid ally target, **Ability** Area, telegraph, Hover, and Active **Cell**. Use a seeded capture fixture to display movement and **Ability** states together, because normal painting shows one of those modes at a time. In a grayscale version, with labels hidden, each state is identifiable from its pattern alone; Active **Cell** is identified by its **Character** ring.
- [ ] **155-2.** Run the same capture through full-severity protanopia and deuteranopia simulations (Machado et al. 2009). In both, every pair of states remains distinguishable.
- [ ] **155-3.** Capture the largest arena, fully zoomed out, at camera yaws 0°, 45°, 90°, and 135°, and repeat at the closest zoom. Measure every pattern at 1920×1080. Each is at least 12 px in its longest screen dimension and meets the individual size, stroke, keyline, and gap minimums above. Repeat with overlapping states.
- [ ] **155-4.** Hover each state in 155-1 in turn. Each settled capture shows four corner brackets and leaves the other pattern, or the Active **Cell**'s **Character** ring, completely visible.
- [ ] **155-5.** Capture a telegraph overlapping a valid enemy target, a valid ally target, a path, and an **Ability** Area. Also capture an **Ability** range with a valid target and an Area, and a reachable **Cell** on the movement path, each with and without Hover. Every active pattern remains visible in the Z2 order, in color, grayscale, protanopia, and deuteranopia.
- [ ] **155-6.** Start with a clean **Cell** and capture it as the before image. Add each pattern, including Hover, and capture at 0 s, 0.075 s, and 0.15 s. The pattern is at 0% at the start, partially visible at 0.075 s, and fully opaque at 0.15 s; telegraph hatch is fully visible immediately. Clear the highlight and capture at 0.075 s, 0.15 s, and 0.45 s. At 0.15 s and later, the after image matches the before image. Interrupt a fade and confirm the transition continues from its current opacity without flicker.
- [ ] **155-7.** Capture a rejected enemy target and a rejected telegraph **Cell**. The rejection mark remains visible along with the underlying triangle or hatch. Tear down during a pattern fade: the first capture afterward shows no pattern.
- [ ] **155-8.** Review the changed assets. Patterns reuse existing materials or textures, and any new art asset has its source and license recorded in `Docs/art/third-party-assets.md`.

## Code needed — route through Producer

1. **TAC-93.** Trigger the rejected mark from the rejection Flash; record the rejected **Cell** or **Action Slot** in the **Encounter snapshot**; draw both rejected marks; implement replacement and all clearing events; retain Flash. Add the rejection entry to the combat log, which does not exist on current `main`. Limit UI Toolkit changes to this mark.
2. **TAC-99.** Expose explicit per-**Character** outcome data (hit, miss, **Killed**) from the resolved result and **Encounter snapshot**. Add outcome plaques and temporary **Killed** ground arcs anchored to the final **Cell**. Depends on [TAC-154](https://frenchtr.atlassian.net/browse/TAC-154), which blocks TAC-99. Keep **Victory** and **Defeat** in **Combat** until the final **Killed** cue completes 1.60 s, and allow pause during that wait: `CombatFight.Pause` currently refuses to pause once the **Encounter** is over. Preserve immediate teardown for Return to Title.
3. **TAC-78.** Add a kind to `FloatCue`, which currently carries only **Character** id, text, and color, so presentation does not parse text. Replace continuous rising and random offsets with the specified timing, styles, billboards, stacking, queues, and teardown cleanup. Read existing nameplate and HUD bounds without changing UI Toolkit.
4. **TAC-81.** Separate target highlight state from interpolated fill color in `GridView.Paint`; tween ring scale in `CharacterView`; add capped camera shake in `TacticsCamera` with unshaken pointer targeting. Add the **Heavy Hit Health Percent** Inspector knob, default 25, and pass actual Health removed, hit type, and action identity to Presentation. Exclude **Blocked** hits, 0-damage hits, and **Condition** ticks; include qualifying Retaliation. Share the classification with TAC-126 audio when available.
5. **Coordination.** Coordinate **Killed** anchors with TAC-64 and TAC-76, end-of-**Combat** cleanup with TAC-84, and tween cleanup with TAC-77. Expose colors and timing as Inspector-tunable values.
6. **Captures.** Extend TAC-103 captures with the named timed beats and test fixtures above, if they are not already available when implementation starts.

7. **TAC-155, after TAC-81.** Retain every active highlight state per **Cell** in `GridView.Paint`, separate from the single winning fill. Add and fade the Z2 patterns and Hover brackets, enforce their minimum screen size at every camera zoom, and remove them on clearing and teardown. TAC-81 remains separate and does not depend on this work.
